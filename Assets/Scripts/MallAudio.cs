using UnityEngine;

namespace Westline
{
    internal sealed class MallAudio
    {
        private const float VisitorFootstepRange = 7.5f;
        private readonly AudioClip checkout;
        private readonly AudioClip closing;
        private readonly AudioClip footstep;
        private readonly AudioClip shuttleArrival;
        private readonly AudioSource closingSource;
        private readonly AudioSource switchSource;
        private readonly AudioSource repairSource;
        private readonly AudioSource roomTone;
        private readonly AudioSource[] visitorSteps;
        private float nextVisitorStep;
        private int footstepIndex;

        public MallAudio(Transform geometry)
        {
            checkout = Resources.Load<AudioClip>("Westline/Checkout");
            closing = Resources.Load<AudioClip>("Westline/Closing");
            footstep = Resources.Load<AudioClip>("Westline/Footstep");
            shuttleArrival = Resources.Load<AudioClip>("Westline/ShuttleArrival");
            switchSource = MakeCue(geometry, "Office light switch sound", "LightSwitch", 8f);
            repairSource = MakeCue(geometry, "Demonstrator repair sound", "DemoRepair", 11f);
            var ambience = Resources.Load<AudioClip>("Westline/ConcourseAmbience");
            if (ambience != null)
            {
                roomTone = MallArt.Group(geometry, "Concourse room tone", Vector3.zero).gameObject.AddComponent<AudioSource>();
                roomTone.playOnAwake = false;
                roomTone.loop = true;
                roomTone.spatialBlend = 0f;
                roomTone.clip = ambience;
                roomTone.volume = 0f;
                roomTone.Play();
            }
            if (closing != null)
                closingSource = MakeSource(geometry, "Closing sound", geometry.position, 25f);
            if (footstep != null)
            {
                visitorSteps = new AudioSource[3];
                for (int i = 0; i < visitorSteps.Length; i++)
                    visitorSteps[i] = MakeSource(geometry, "Nearby customer footstep", geometry.position, VisitorFootstepRange);
            }
        }

        internal void UpdateAmbience(bool trading, bool inOffice)
        {
            if (roomTone == null)
                return;
            float target = (trading ? 0.14f : 0.045f) * (inOffice ? 0.65f : 1f);
            roomTone.volume = Mathf.MoveTowards(roomTone.volume, target, Time.unscaledDeltaTime * 0.14f);
        }

        public void ConnectRegister(MallShop shop)
        {
            if (checkout == null)
                return;
            var source = MakeSource(shop.transform, "Checkout sound", shop.CashierPosition, 12f);
            shop.SetCheckoutSound(source, checkout);
        }

        public void PlayClosing(Vector3 position)
        {
            if (closingSource == null)
                return;
            closingSource.transform.position = position;
            closingSource.PlayOneShot(closing, 0.55f);
        }

        internal void ConnectShuttle(MallTransitLobby lobby)
        {
            if (shuttleArrival == null)
                return;
            var source = MakeSource(lobby.transform, "Shuttle arrival sound", lobby.ArrivalPoint.position, 13f);
            source.clip = shuttleArrival;
            source.volume = 0.36f;
            lobby.SetArrivalSound(source);
        }

        internal void PlayLightSwitch(Vector3 position) => PlayCue(switchSource, position, 0.46f);

        internal void PlayDemoRepair(Vector3 position) => PlayCue(repairSource, position, 0.38f);

        internal void PlayVisitorFootstep(Vector3 position, Vector3 listener)
        {
            if (visitorSteps == null || Time.unscaledTime < nextVisitorStep ||
                (position - listener).sqrMagnitude > VisitorFootstepRange * VisitorFootstepRange)
                return;

            foreach (var source in visitorSteps)
            {
                if (source.isPlaying)
                    continue;
                Vector3 sound = position + Vector3.up * 0.1f;
                bool muffled = Physics.Linecast(listener, position + Vector3.up * 0.78f, 1, QueryTriggerInteraction.Ignore);
                source.transform.position = sound;
                source.pitch = 0.91f + (footstepIndex++ % 4) * 0.07f;
                source.PlayOneShot(footstep, muffled ? 0.06f : 0.17f);
                nextVisitorStep = Time.unscaledTime + 0.12f;
                break;
            }
        }

        private static AudioSource MakeSource(Transform parent, string name, Vector3 position, float range)
        {
            var source = MallArt.Group(parent, name, parent.InverseTransformPoint(position)).gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 1.25f;
            source.maxDistance = range;
            source.dopplerLevel = 0f;
            return source;
        }

        private static AudioSource MakeCue(Transform parent, string name, string asset, float range)
        {
            var clip = Resources.Load<AudioClip>($"Westline/{asset}");
            if (clip == null)
                return null;
            var source = MakeSource(parent, name, parent.position, range);
            source.clip = clip;
            return source;
        }

        private static void PlayCue(AudioSource source, Vector3 position, float volume)
        {
            if (source == null)
                return;
            source.transform.position = position;
            source.PlayOneShot(source.clip, volume);
        }
    }
}
