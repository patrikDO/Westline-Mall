using System.Collections.Generic;
using UnityEngine;
using static Westline.MallArt;

namespace Westline
{
    public sealed partial class MallPrototype
    {
        private const float BlastRange = 14f;
        private float blastDuration = 3f;
        private float BlastCooldown => TillActive ? 1.05f : (ArcRank >= 2 ? 1.55f : NightWins > 0 ? 2f : 3f) * (ActiveLunch == Lunch.Gelato ? .5f : 1f);
        private static readonly Color HotPink = new(1f, .22f, .68f);
        private readonly LineRenderer[,] hotLights = new LineRenderer[2, MaxHotCells];
        private readonly LineRenderer[,] spareLights = new LineRenderer[2, MaxHotCells];
        private bool hotBlast, hotSlam;

        // A whole crowd costs one cell. Bare walls, bystanders and special minigame targets cost none.
        private bool HitWithJets(MallPersonVisual person, Vector3 impulse, int damage, ref bool boosted)
        {
            bool live = Boosts > 0 && person.TryGetComponent<MallEnemy>(out var enemy) && enemy.Dangerous;
            if (!HitPerson(person, impulse, true, damage + (live ? 70 : 0))) return false;
            boosted |= live;
            return true;
        }

        private void FinishJetAttack(bool boosted, bool counter = false)
        {
            if (boosted)
            {
                if (HotCells > 0) HotCells--;
                else SpareCells--;
                DrainCell();
                displayedCharge = -1;
            }
            blastDuration = boosted || counter ? .45f : BlastCooldown;
            nextBlast = Time.time + blastDuration;
        }

        private GameObject gauntlets;
        private readonly Transform[] jetHands = new Transform[2], forearms = new Transform[2];
        private readonly LineRenderer[,] pressure = new LineRenderer[2, 5];
        private readonly LineRenderer[] shock = new LineRenderer[12];
        private Transform wave;
        private AudioSource blastAudio;
        private float nextBlast, firedAt = -10f;
        private int displayedCharge = -1;

        private void EquipJetFists()
        {
            if (fist != null) fist.gameObject.SetActive(false);
            if (sleeve != null) sleeve.gameObject.SetActive(false);
            if (gauntlets == null)
            {
                gauntlets = Group(player.View.transform, "Jet Fists", Vector3.zero).gameObject;
                for (int i = 0; i < 2; i++)
                {
                    jetHands[i] = BuildGauntlet(i);
                    forearms[i] = art.Beveled(gauntlets.transform, "Suit sleeve", Vector3.zero, Vector3.one, art.Navy, true).transform;
                }
                wave = Group(transform, "Compression wave", Vector3.zero);
                for (int i = 0; i < shock.Length; i++)
                {
                    var arc = shock[i] = MallDevices.LightBar(wave, art, Vector3.zero, Vector3.zero, .038f, Color.white);
                    arc.positionCount = 17;
                    arc.numCapVertices = 2;
                }
                wave.gameObject.SetActive(false);
                blastAudio = wave.gameObject.AddComponent<AudioSource>();
                blastAudio.playOnAwake = false;
                blastAudio.volume = .66f;
                blastAudio.clip = JetSound();
            }
            displayedCharge = -1;
            gauntlets.SetActive(true);
            UpdateJetFists();
        }

        internal bool TryJetBlast()
        {
            if (IsPaused || player.JetDiving || TillActive && !BossReady || EquippedGadget != PrototypeRecipe.JetFists || gauntlets == null || Time.time < nextBlast)
                return false;

            var sight = player.View.transform;
            var origin = sight.position;
            var forward = sight.forward;
            firedAt = Time.time;
            hotBlast = false;
            wave.SetPositionAndRotation(origin, sight.rotation);
            wave.gameObject.SetActive(true);
            blastAudio.Play();
            if (TillActive)
            {
                FinishJetAttack(false);
                if (RepelCoin()) contactTime=Time.time;
                return true;
            }
            int hits = 0;
            MallEnemy conductor = null;
            var seen = new HashSet<Component>();
            foreach (var c in Physics.OverlapSphere(origin, BlastRange, ~0, QueryTriggerInteraction.Collide))
            {
                var person = c.GetComponentInParent<MallPersonVisual>();
                var robot = person == null ? c.GetComponentInParent<MallServiceRobot>() : null;
                var body = c.attachedRigidbody;
                if (person == null && robot == null && (body == null || body.isKinematic || c.gameObject.layer == 2)) continue;
                Component target = person != null ? person : robot != null ? robot : body;
                if (seen.Contains(target)) continue;
                var point = person != null ? person.transform.position + Vector3.up * 1.23f :
                    robot != null ? robot.transform.position + Vector3.up * .55f : body.worldCenterOfMass;
                var offset = point - origin;
                float depth = Vector3.Dot(offset, forward);
                float radius = .62f + depth * .69f;
                if (depth <= 0f || offset.sqrMagnitude > BlastRange * BlastRange ||
                    offset.sqrMagnitude - depth * depth > radius * radius) continue;
                // Thin fixtures and walls shield targets. People don't shield the crowd behind them.
                if (Physics.Linecast(origin, point, 1 << 0, QueryTriggerInteraction.Ignore)) continue;
                // Only direct hits are ineligible for a second hit from the coils.
                seen.Add(target);
                float power = Mathf.Lerp(1f, .58f, offset.magnitude / BlastRange);
                var outwards = Vector3.ProjectOnPlane(offset.normalized + forward * .95f, Vector3.up).normalized;
                var impulse = (outwards * 11.8f + Vector3.up * (4.55f + forward.y * 1.4f)) * power;
                if (person != null)
                {
                    if (!HitWithJets(person, impulse, 80, ref hotBlast)) continue;
                    if (ArcRank > 0 && conductor == null && person.TryGetComponent<MallEnemy>(out var enemy))
                        conductor = enemy;
                }
                else if (robot != null)
                {
                    if (!robot.KnockBack(impulse)) continue;
                }
                else body.AddForce(impulse, ForceMode.VelocityChange);
                hits++;
            }
            FinishJetAttack(hotBlast);
            if (conductor != null) ChainBlast(conductor, seen);
            if (InCanCone(origin, forward) && HitCan()) hits++;
            if (hits > 0) contactTime = Time.time;
            return true;
        }

        private void UpdateJetFists()
        {
            if (gauntlets == null || IsPaused) return;
            AnimateCoils();
            AnimateJetSlam();
            float age = Time.time - firedAt;
            if (wave.gameObject.activeSelf)
            {
                if (age > .72f) wave.gameObject.SetActive(false);
                else if (age <= .42f) AnimateShock(age);
                else if (shock[shock.Length - 1].enabled) foreach (var arc in shock) arc.enabled = false;
            }
            if (!gauntlets.activeSelf) return;
            // The left hand holds the tray until the first blast or the end of the bite.
            bool leftFree = heldMeal == null;
            if (jetHands[0].gameObject.activeSelf != leftFree)
            {
                jetHands[0].gameObject.SetActive(leftFree);
                forearms[0].gameObject.SetActive(leftFree);
            }
            float jab = Mathf.SmoothStep(0, 1, age / .105f) * (1f - Mathf.SmoothStep(0, 1, (age - .11f) / .26f));
            float kick = age < .64f ? Mathf.Sin(age * 18f) * Mathf.Exp(-age * 6f) : 0;
            float charge = Mathf.Clamp01(1f - (nextBlast - Time.time) / blastDuration);
            int bars = Mathf.FloorToInt(5 * charge);
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1f : 1f;
                float idle = .005f * Mathf.Sin(Time.time * 2.4f + side * .48f);
                jetHands[i].localPosition = new Vector3(side * ((TillActive ? .305f : .255f) - .095f * jab), (TillActive ? -.245f : -.203f) + idle + jab * .115f,
                    .41f + .2f * jab - kick * .055f);
                jetHands[i].localRotation = Quaternion.Euler(-14 + 14 * jab - kick * 16, side * (-16 + jab * 7), side * (16 - jab * 32));
                if (player.JetDiving || Time.time-slamAt < .33f)
                {
                    float brace = player.JetDiving ? 1f : 1f-Mathf.SmoothStep(0,1,(Time.time-slamAt)/.33f);
                    jetHands[i].localPosition += new Vector3(-side*.073f,.081f,.07f)*brace;
                    jetHands[i].localRotation *= Quaternion.Euler(42f*brace,0,side*31f*brace);
                }
                var elbow = new Vector3(side * .31f, -.36f, .09f);
                var wrist = jetHands[i].localPosition - jetHands[i].localRotation * Vector3.forward * .106f;
                var axis = wrist - elbow;
                forearms[i].localPosition = (wrist + elbow) * .5f;
                forearms[i].localRotation = Quaternion.LookRotation(axis);
                forearms[i].localScale = new(.146f, .14f, axis.magnitude + .025f);
                if (displayedCharge == bars) continue;
                for (int j = 0; j < MaxHotCells; j++)
                {
                    hotLights[i,j].enabled = j < HotCells && !TillActive;
                    spareLights[i,j].enabled = j < SpareCells && !TillActive;
                }
                for (int j = 0; j < 5; j++)
                {
                    var cell = pressure[i,j];
                    cell.startColor = cell.endColor = j >= bars ? new Color(.15f,.22f,.27f) :
                        bars == 5 ? (ArcRank == 3 ? MallDevices.Amber : MallDevices.Aqua) : MallDevices.Amber;
                }
            }
            displayedCharge = bars;
        }

        private void AnimateShock(float age)
        {
            for (int i = 0; i < shock.Length; i++)
            {
                int ring = i / 4;
                float t = Mathf.Clamp01((age - .044f * ring) / .32f);
                var arc = shock[i];
                arc.enabled = t < 1f;
                if (!arc.enabled) continue;
                float z = .74f + BlastRange * t;
                float radius = .18f + z * (.43f - .05f * ring);
                Color tint = ring == 1 ? Color.white : hotBlast ? HotPink :
                    ring == 0 ? MallDevices.Aqua : MallDevices.Amber;
                tint.a = .91f * (1f - t);
                arc.startColor = new Color(tint.r, tint.g, tint.b, 0);
                arc.endColor = tint;
                arc.widthMultiplier = (.019f + .017f * z) * (1f - t);
                for (int j = 0; j < 17; j++)
                {
                    float a = i * 1.5708f + t * (ring == 1 ? -1.3f : 1.1f) + j * .088f + ring * .45f;
                    arc.SetPosition(j, new Vector3(radius * Mathf.Cos(a), .72f * radius * Mathf.Sin(a) - .15f, z));
                }
            }
        }

        private Transform BuildGauntlet(int hand)
        {
            int side = hand == 0 ? -1 : 1;
            var root = Group(gauntlets.transform, side < 0 ? "Left thruster" : "Right thruster", Vector3.zero);
            BuildCoils(root, hand);
            void Plate(string label, Vector3 point, Vector3 size, Material material, float pitch = 0)
            {
                var part = art.Beveled(root, label, point, size, material);
                part.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
            }
            MallDevices.Dial(root, new(0,0,-.105f), .18f, .125f, art.Ink);
            for (int i = 0; i < 3; i++)
                MallDevices.Dial(root, new(0,0,-.145f + i*.047f), .187f, .012f, i == 1 ? art.Mustard : art.Bronze);
            Plate("Drive casing", new(0,.011f,.014f), new(.193f,.153f,.197f), art.Coral);
            Plate("Rubber palm", new(0,-.034f,.064f), new(.187f,.098f,.166f), art.Ink);
            Plate("Thumb", new(-side*.098f,-.013f,.071f), new(.064f,.092f,.115f), art.Bronze, -18);
            for (int i = 0; i < 4; i++)
            {
                float x = (i - 1.5f) * .045f;
                float d = Mathf.Abs(x) * .24f;
                Plate("Knuckle", new(x,.034f,.128f-d), new(.043f,.106f,.087f), art.Navy, -12);
                Plate("Impact plate", new(x,.068f,.129f-d), new(.038f,.041f,.063f), art.Mustard, -12);
                Plate("Finger", new(x,-.035f,.142f-d), new(.042f,.066f,.061f), art.Stone);
            }
            for (int edge = -1; edge <= 1; edge += 2)
            {
                var pod = Group(root, "Air compressor", new(edge*.085f,.052f,-.018f));
                MallDevices.Dial(pod, Vector3.zero, .062f, .18f, art.Ink);
                MallDevices.Dial(pod, new(0,0,-.089f), .064f,.033f, art.Bronze);
                MallDevices.Dial(pod, new(0,0,-.107f), .048f,.01f, art.Navy);
                MallDevices.Dial(pod, new(0,0,-.114f), .026f,.008f, art.Mint);
                for (int k = 0; k < 4; k++)
                    MallDevices.Dial(pod, new(0,0,-.05f+.03f*k), .064f,.009f, art.Stone);
            }
            Plate("Pressure gauge", new(0,.088f,-.042f), new(.128f,.038f,.091f), art.Ink, -23);
            for (int i = 0; i < 5; i++)
            {
                float x = (i-2)*.021f;
                pressure[hand,i] = MallDevices.LightBar(root,art,new(x,.10f,-.072f),new(x,.117f,-.033f),.011f,MallDevices.Aqua);
            }
            Plate("Stripe", new(0,.089f,.031f),new(.11f,.008f,.023f),art.Cream);
            Plate("Cell rail", new(0,.095f,-.109f), new(.124f,.038f,.032f), art.Navy, -23);
            for (int i = 0; i < MaxHotCells; i++)
            {
                float x = (i - 1) * .037f;
                var cell = hotLights[hand,i] = MallDevices.LightBar(root, art,
                    new(x-.01f,.112f,-.126f), new(x+.01f,.112f,-.126f), .009f, HotPink);
                cell.numCapVertices = 3;
                cell.enabled = false;
                var spare = spareLights[hand,i] = MallDevices.LightBar(root, art,
                    new(x-.01f,.099f,-.133f), new(x+.01f,.099f,-.133f), .009f, MallDevices.Aqua);
                spare.enabled = false;
            }
            art.BatchFixtures(root);
            return root;
        }

        private static AudioClip JetSound()
        {
            const int rate = 24000;
            var data = new float[rate * 7 / 10];
            var noise = new System.Random(48);
            float air = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float t = (float)i / rate;
                air = Mathf.Lerp(air, (float)noise.NextDouble() * 2 - 1, .22f);
                float piston = Mathf.Sin(6.283f * (46 * t + 3.2f * (1 - Mathf.Exp(-38 * t))));
                data[i] = Mathf.Clamp((.8f * piston * Mathf.Exp(-9*t) + 1.25f * air * Mathf.Exp(-6*t)) *
                    Mathf.Min(t*360, 1), -1, 1);
            }
            var clip = AudioClip.Create("Pressure discharge", data.Length, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
