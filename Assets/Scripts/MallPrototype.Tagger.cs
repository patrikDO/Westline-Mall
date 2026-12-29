using UnityEngine;

namespace Westline
{
    [System.Serializable]
    internal sealed class StickerShot
    {
        internal enum Step { Ready, Aim, Incoming, Return }
        public Step State;
        public Vector3 From, To;
        public float Progress, Cooldown;
        internal Vector3 Position => Vector3.Lerp(From, To, Progress);

        internal bool Valid => State is >= Step.Ready and <= Step.Return &&
            Progress is >= 0 and <= 1 && Cooldown is >= 0 and <= 2.5f &&
            (State == Step.Ready ? Progress == 0 :
                Cooldown == 0 && From.sqrMagnitude < 1e8f && To.sqrMagnitude < 1e8f &&
                (From - To).sqrMagnitude < 35*35);
    }

    internal sealed partial class MallEnemy
    {
        internal StickerShot Sticker { get; private set; }
        private Transform printer;

        internal void IssuePriceGun(MallArt art, StickerShot state)
        {
            Sticker = state;
            printer = MallPriceGun.Outfit(visual, art);
        }

        private bool TickTagger(MallPrototype mall)
        {
            visual.Walk(agent.velocity.magnitude, Time.deltaTime);
            var target = mall.PlayerPosition + Vector3.up;
            var offset = Vector3.ProjectOnPlane(target - transform.position, Vector3.up);
            if (offset.sqrMagnitude > .001f)
                transform.rotation = Quaternion.LookRotation(offset);
            var muzzle = printer.TransformPoint(new(0, 0, .49f));
            bool relocate = offset.sqrMagnitude > 18 * 18 ||
                Physics.Linecast(muzzle, target, 1, QueryTriggerInteraction.Ignore);
            if (Sticker.State == StickerShot.Step.Ready && relocate)
            {
                if (Time.time >= stagger && Time.time >= nextPlan)
                {
                    nextPlan = Time.time + .28f;
                    walk.TryAssign(mall.PlayerPosition, out _);
                }
            }
            else if (agent.hasPath) agent.ResetPath();
            mall.TickSticker(muzzle, !relocate && Time.time >= stagger);
            if (Sticker.State == StickerShot.Step.Aim)
                visual.AimPrinter(Sticker.Progress);
            return true;
        }
    }

    public sealed partial class MallPersonVisual
    {
        internal void AimPrinter(float t)
        {
            float weight = Mathf.SmoothStep(0,1,t*4);
            torso.localRotation = Quaternion.Euler(8*weight, -7*weight, 0);
            leftArm.localRotation = Quaternion.Euler(-65*weight, 0, -15*weight);
            rightArm.localRotation = Quaternion.Euler(-46*weight, -35*weight, 9*weight);
            elbows[0].localRotation = Quaternion.Euler(-33*weight,0,0);
            elbows[1].localRotation = Quaternion.Euler(-59*weight,0,0);
        }
    }

    public sealed partial class MallPrototype
    {
        private MallEnemy tagger;
        private MallPriceGun stickerArt;
        private int returnedWaves;
        private float tagNoticeUntil;
        private bool returnScored;
        private StickerShot Tag => tagger != null && tagger.Dangerous ? tagger.Sticker : null;
        internal bool TaggersEnabled => ModelWins >= 5;
        private bool FastTags => ModelWins >= 8;
        internal int TagBonus => 35 * ((returnedWaves & 1) + ((returnedWaves >> 1) & 1) + ((returnedWaves >> 2) & 1));
        private bool CanReturnTag => Tag is { State: StickerShot.Step.Incoming } shot &&
            EquippedGadget == PrototypeRecipe.JetFists && !player.JetDiving &&
            (shot.Position - PlayerPosition - Vector3.up).sqrMagnitude <= 100 &&
            !Physics.Linecast(shot.Position, PlayerPosition + Vector3.up, 1, QueryTriggerInteraction.Ignore);

        internal string TagCue
        {
            get
            {
                if (!ModelsFighting) return null;
                if (Time.time < tagNoticeUntil) return returnScored ? "Return   +$35" : "Returned!";
                if (Tag == null) return null;
                if (CanReturnTag) return "Right click to return!";
                if (Tag.State == StickerShot.Step.Aim) return "Tagger   ·   Sidestep";
                return Tag.State == StickerShot.Step.Incoming ? "Dodge the tag!" : null;
            }
        }

        private void ArmTagger(MallEnemy enemy, StickerShot state)
        {
            tagger = enemy;
            enemy.IssuePriceGun(art, state);
            stickerArt ??= new MallPriceGun(transform, art);
            stickerArt.Draw(state);
        }

        private void StopTagger(bool resetRun)
        {
            tagger = null;
            stickerArt?.Hide();
            if (!resetRun) return;
            returnedWaves = 0;
            tagNoticeUntil = 0;
        }

        private Vector3 TaggerSpawn()
        {
            // Stay in the open passing lane beside a kiosk and outside a stationary blast.
            var view = PlayerHeading;
            var forward = Mathf.Abs(view.z) >= Mathf.Abs(view.x) ?
                (view.z >= 0 ? Vector3.forward : Vector3.back) :
                (view.x >= 0 ? Vector3.right : Vector3.left);
            return ModelCenter + forward * 15.6f + Vector3.Cross(Vector3.up, forward) * (ModelRound == 2 ? -4.5f : 4.5f);
        }

        // Aim at a fixed point. A well-timed step, jump or counter all work.
        internal void TickSticker(Vector3 muzzle, bool canAim)
        {
            var shot = Tag;
            if (shot == null) return;
            if (shot.State == StickerShot.Step.Ready)
            {
                shot.Cooldown = Mathf.Max(0, shot.Cooldown - Time.deltaTime);
                // Leave the first jump cue clear before asking for a return.
                if (!canAim || shot.Cooldown > 0 || sweepAxis != 0 && sweepResult == 0) return;
                shot.From = muzzle;
                shot.To = PlayerPosition + Vector3.up;
                shot.State = StickerShot.Step.Aim;
            }
            else if (shot.State == StickerShot.Step.Aim)
            {
                shot.Progress += Time.deltaTime / (FastTags ? .83f : 1.1f);
                if (shot.Progress >= 1)
                {
                    shot.State = StickerShot.Step.Incoming;
                    shot.Progress = 0;
                }
            }
            else
            {
                var from = shot.Position;
                bool returning = shot.State == StickerShot.Step.Return;
                float speed = returning ? 32f : FastTags ? 19f : 14f;
                float travel = Mathf.Max(returning ? .16f : .64f, Vector3.Distance(shot.From,shot.To) / speed);
                shot.Progress = Mathf.Clamp01(shot.Progress + Time.deltaTime / travel);
                Vector3 to = shot.Position;
                if (Physics.Linecast(from, to, 1, QueryTriggerInteraction.Ignore)) { ResetShot(); return; }
                Vector3 segment = to - from;
                Vector3 body = PlayerPosition + Vector3.up;
                float t = Mathf.Clamp01(Vector3.Dot(body-from,segment) / Mathf.Max(.00001f,segment.sqrMagnitude));
                Vector3 contact = from + segment * t;
                if (!returning && (body - contact).sqrMagnitude <= .88f * .88f &&
                    !Physics.Linecast(contact,body,1,QueryTriggerInteraction.Ignore))
                {
                    ResetShot();
                    HurtPlayer(22);
                    return;
                }
                if (shot.Progress >= 1)
                {
                    ResetShot();
                    if (returning)
                    {
                        var push = Vector3.ProjectOnPlane(shot.To - shot.From, Vector3.up).normalized;
                        HitPerson(tagger.GetComponent<MallPersonVisual>(), push * 8 + Vector3.up * 4, false, 100);
                    }
                    return;
                }
            }
            stickerArt.Draw(shot);

            void ResetShot()
            {
                shot.State = StickerShot.Step.Ready;
                shot.Progress = 0;
                shot.Cooldown = 2.4f;
                stickerArt.Hide();
            }
        }

        // A return redirects the tag instead of blasting shoppers. It works during recharge.
        private bool TryReturnTag()
        {
            if (IsPaused || !CanReturnTag) return false;
            var shot = Tag;
            shot.From = shot.Position;
            shot.To = tagger.transform.position + Vector3.up * 1.25f;
            shot.Progress = 0;
            shot.State = StickerShot.Step.Return;
            int mask = 1 << (ModelRound - 1);
            returnScored = (returnedWaves & mask) == 0;
            returnedWaves |= mask;
            tagNoticeUntil = Time.time + 1.2f;
            nextBlast = contactTime = firedAt = Time.time;
            hotBlast = false;
            var view = player.View.transform;
            wave.SetPositionAndRotation(view.position, view.rotation);
            wave.gameObject.SetActive(true);
            stickerArt.Draw(shot);
            return true;
        }
    }
}
