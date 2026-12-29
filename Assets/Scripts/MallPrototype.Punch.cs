using UnityEngine;

namespace Westline
{
    public sealed partial class MallPrototype
    {
        private Transform fist, sleeve;
        private AudioSource swingAudio;
        private AudioClip impactSound;
        private float swingStart = -10f, contactTime = -10f;
        private bool checkedContact;
        internal bool PunchContact => Time.time - contactTime < 0.12f;

        internal bool TryPunch()
        {
            if (TryReturnTag() || TryWire() || TryFreight() || TryBowl()) return true;
            if (EquippedGadget == PrototypeRecipe.JetFists)
                return AimingJetSlam ? player.BeginJetDive(LandJetSlam) : TryJetBlast();
            if (IsPaused || Time.time - swingStart < 0.44f) return false;
            if (fist == null) BuildPunch();
            swingStart = Time.time;
            checkedContact = false;
            fist.gameObject.SetActive(true);
            sleeve.gameObject.SetActive(true);
            swingAudio.Play();
            return true;
        }

        private void BuildPunch()
        {
            var view = player.View.transform;
            fist = MallArt.Group(view, "Left fist", Vector3.zero);
            var skin = art.Skin[0];
            art.Beveled(fist, "Palm", Vector3.zero, new(0.112f, 0.092f, 0.117f), skin);
            for (int i = 0; i < 4; i++)
                art.Beveled(fist, "Knuckle", new((i - 1.5f) * 0.026f, 0.009f, 0.051f - Mathf.Abs(i-2)*0.005f),
                    new(0.025f, 0.078f, 0.046f), skin);
            art.Beveled(fist, "Thumb", new(0.047f, -0.016f, 0.009f), new(0.039f, 0.054f, 0.078f), skin);
            MallArt.Block(fist, "Cuff", new(0,0,-0.068f), new(0.115f,0.105f,0.054f), art.Ink);
            sleeve = MallArt.Group(view, "Left forearm", Vector3.zero);
            art.Beveled(sleeve, "Jacket", Vector3.zero, new(0.099f, 0.093f, 1f), art.Teal, true);
            swingAudio = fist.gameObject.AddComponent<AudioSource>();
            swingAudio.playOnAwake = false;
            swingAudio.volume = 0.42f;
            swingAudio.clip = PunchSound(false);
            impactSound = PunchSound(true);
        }

        private static AudioClip PunchSound(bool contact)
        {
            const int hz = 24000;
            var samples = new float[contact ? 3600 : 3000];
            var noise = new System.Random(73);
            float filtered = 0f;
            for (int i = 0; i < samples.Length; i++)
            {
                float t = (float)i / hz;
                filtered = Mathf.Lerp(filtered, (float)noise.NextDouble() * 2 - 1, 0.2f);
                samples[i] = contact ? (0.65f * Mathf.Sin(6.283f * t * (135f - t * 480f)) + filtered) * Mathf.Exp(-36f * t) :
                    0.45f * filtered * Mathf.Sin(Mathf.PI * i / samples.Length);
            }
            var sound = AudioClip.Create(contact ? "Contact" : "Swing", samples.Length, 1, hz, false);
            sound.SetData(samples, 0);
            return sound;
        }

        private void LateUpdate()
        {
            if (!IsPaused) UpdateLunchTray();
            UpdateJetFists();
            if (GrappleEquipped && !IsPaused) UpdateWire();
            if (fist == null || !fist.gameObject.activeSelf || IsPaused) return;
            float elapsed = Time.time - swingStart;
            if (elapsed >= 0.39f)
            {
                fist.gameObject.SetActive(false);
                sleeve.gameObject.SetActive(false);
                return;
            }
            float reach = Mathf.SmoothStep(0, 1, elapsed / 0.135f) *
                (1f - Mathf.SmoothStep(0, 1, (elapsed - 0.15f) / 0.24f));
            var view = player.View.transform;
            bool hit = Physics.SphereCast(view.position, 0.075f, view.forward, out var contact, 1.16f,
                ~0, QueryTriggerInteraction.Ignore);
            if (!checkedContact && elapsed >= 0.125f)
            {
                checkedContact = true;
                if (hit)
                {
                    contactTime = Time.time;
                    swingAudio.PlayOneShot(impactSound);
                    // Use the physical contact, never the highlighted offer or a conversation trigger.
                    if (SodaActive && contact.collider == can.Shell) HitCan();
                    var hitPerson = contact.collider.GetComponentInParent<MallPersonVisual>();
                    if (contact.collider.GetComponentInParent<MallTenant>() is { } visitor)
                        DeclineOffer(visitor);
                    if (hitPerson != null)
                    {
                        Vector3 direction = Vector3.ProjectOnPlane(view.forward, Vector3.up).normalized;
                        HitPerson(hitPerson, direction * (StimRemaining > 0 ? 8f : 4.5f) + Vector3.up * 2.55f, false);
                    }
                }
            }
            float extension = hit ? Mathf.Clamp(contact.distance, 0.21f, 0.66f) : 0.66f;
            fist.localPosition = Vector3.Lerp(new(-0.33f, -0.47f, 0.19f), new(-0.053f, -0.048f, extension), reach);
            fist.localRotation = Quaternion.Euler(-20f * (1f - reach), 16f, -52f * reach);
            Vector3 elbow = new(-0.27f, -0.36f, 0.08f);
            Vector3 wrist = fist.localPosition - fist.localRotation * Vector3.forward * 0.09f;
            sleeve.localPosition = (wrist + elbow) * 0.5f;
            sleeve.localRotation = Quaternion.LookRotation(wrist - elbow);
            sleeve.localScale = new Vector3(1,1, Vector3.Distance(elbow, wrist));
        }

        private void DisposePunchAudio()
        {
            if (blastAudio != null) Destroy(blastAudio.clip);
            if (swingAudio != null) Destroy(swingAudio.clip);
            if (impactSound != null) Destroy(impactSound);
        }
    }

    public sealed partial class MallHud
    {
        private void DrawPunchContact(float width, float height)
        {
            if (!mall.PunchContact) return;
            var center = new Vector2(width, height) * 0.5f;
            var matrix = GUI.matrix;
            GUI.matrix = RotateHud(matrix, center, 45f);
            foreach (int side in new[] { -1, 1 })
            {
                Paint(new Rect(center.x + side * 13 - 4, center.y - 1, 8, 2), Brass);
                Paint(new Rect(center.x - 1, center.y + side * 13 - 4, 2, 8), Brass);
            }
            GUI.matrix = matrix;
        }
    }
}
