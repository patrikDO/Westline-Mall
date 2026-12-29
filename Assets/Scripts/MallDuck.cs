using UnityEngine;
using static Westline.MallArt;

namespace Westline
{
    public sealed partial class MallPrototype
    {
        private const float DuckRecharge = 30;
        private float nextQuack, duckNoticeUntil, squeakedAt = -10, duckHitAt = -10;
        private string duckNotice;
        private Transform duckHand, pocketDuck, exhibitDuck, duckPad;
        private Renderer duckLamp, padLamp;
        private readonly Transform[] lanes = new Transform[NightRounds];
        private AudioSource squeaker;

        private string DuckHint => Time.time < duckNoticeUntil ? duckNotice : BowlHint ??
            (
            Phase != DayPhase.Trading ? "Use during trading" :
            SecondsRemaining < 22 ? "Last call is over" :
            Time.time < nextQuack ? $"Recharging  ·  {Mathf.CeilToInt(nextQuack - Time.time)}s" :
            "Click near shoppers");

        // Both models face local -Z. The small one sits on the player's palm.
        private Transform CrownedDuck(Transform parent, float scale)
        {
            var bird = Group(parent, "Sir Quacks", Vector3.zero);
            void Oval(string name, Vector3 position, Vector3 size, Material paint, float pitch = 0)
            {
                var part = Shape(PrimitiveType.Sphere, bird, name, position, size, paint);
                part.transform.localRotation = Quaternion.Euler(pitch,0,0);
            }
            Oval("Body", new(0,.36f,.055f), new(.91f,.69f,1.02f), art.Mustard);
            Oval("Puff", new(0,.46f,.49f), new(.37f,.27f,.44f), art.Mustard, -30);
            Oval("Collar", new(0,.59f,-.185f), new(.64f,.14f,.56f), art.Teal);
            Oval("Head", new(0,.83f,-.19f), new(.73f,.67f,.69f), art.Mustard);
            Oval("Bill", new(0,.748f,-.528f), new(.43f,.148f,.34f), art.Coral, 9);
            Oval("Chin", new(0,.692f,-.51f), new(.348f,.09f,.28f), art.Coral);
            for (int side=-1; side<=1; side+=2)
            {
                Oval("Wing", new(side*.406f,.36f,.08f), new(.21f,.34f,.675f), art.BannerGold, -16);
                Oval("Eye", new(side*.206f,.877f,-.463f), new(.092f,.115f,.084f), art.Ink);
                Oval("Glint", new(side*.206f,.902f,-.501f), Vector3.one*.028f, art.Cream);
                Oval("Blush", new(side*.265f,.768f,-.411f), new(.117f,.054f,.06f), art.Coral);
            }
            Shape(PrimitiveType.Cylinder, bird, "Crown", new(0,1.152f,-.17f), new(.41f,.059f,.41f), art.Bronze);
            for (int i=0; i<6; i++)
            {
                float a = i * Mathf.PI / 3;
                var p = new Vector3(Mathf.Sin(a)*.164f,1.213f,-.17f-Mathf.Cos(a)*.164f);
                var tip = Block(bird,"Diadem",p,new(.109f,.109f,.056f),art.Bronze);
                tip.transform.localRotation = Quaternion.Euler(0,-a*Mathf.Rad2Deg,45);
                Oval("Jewel", p+Vector3.up*.066f, Vector3.one*.058f, art.Mint);
            }
            art.BatchFixtures(bird);
            bird.localScale = Vector3.one * scale;
            return bird;
        }

        private void EquipDuck()
        {
            if (duckHand == null)
            {
                duckHand = Group(player.View.transform, "Quack Pack", new(.222f,-.239f,.51f), 29);
                art.Beveled(duckHand, "Sleeve", new(.073f,-.104f,-.089f), new(.12f,.127f,.23f), art.Navy);
                art.Beveled(duckHand, "Palm", new(.008f,-.058f,-.025f), new(.136f,.1f,.15f), art.Skin[0]);
                Shape(PrimitiveType.Cylinder, duckHand, "Sounder", new(0,-.017f,0), new(.175f,.025f,.175f), art.Ink);
                duckLamp = Shape(PrimitiveType.Cylinder, duckHand, "Charge", new(0,-.011f,0),
                    new(.182f,.009f,.182f), art.Mint).GetComponent<Renderer>();
                pocketDuck = CrownedDuck(duckHand,.154f);
            }
            duckHand.gameObject.SetActive(true);
        }

        internal int Quack()
        {
            if (IsPaused || EquippedGadget != PrototypeRecipe.QuackPack || Phase != DayPhase.Trading ||
                SecondsRemaining < 22 || Time.time < nextQuack || Time.time < duckNoticeUntil) return 0;
            int stops = 0;
            int limit = WornCharm == PocketPal.Puddle ? 6 : 4;
            var here = MapCellAt(PlayerPosition);
            foreach (var v in visitors)
            {
                if (v == null || !v.CanSample || (v.transform.position - PlayerPosition).sqrMagnitude > 14 * 14 ||
                    MapCellAt(v.transform.position) != here) continue;
                // Favor local stores. Never repeat a stop or replace the customer's current order.
                int first = Random.Range(0, leases.Count);
                bool booked = false;
                for (int pass = 0; pass < 2 && !booked; pass++)
                for (int i = 0; i < leases.Count; i++)
                {
                    var owner = leases[(first+i) % leases.Count];
                    if ((MapCellAt(owner.Bay.ShopOrigin.position) == here) != (pass == 0)) continue;
                    if (!v.ExtraStop(owner.Shop)) continue;
                    booked = true;
                    break;
                }
                if (booked && ++stops == limit) break;
            }
            if (stops > 0) nextQuack = Time.time + DuckRecharge;
            duckNotice = stops == 0 ? "No takers nearby" : stops == 1 ? "+1 extra stop" : $"+{stops} extra stops";
            duckNoticeUntil = Time.time + (stops > 0 ? 2 : 1);
            squeakedAt = Time.time;
            Squeak(stops == 0 ? .81f : 1.1f);
            return stops;
        }

        private void ShowDuck(int health)
        {
            DuckHealth = health;
            duckHitAt = -10;
            if (duckPad == null)
            {
                duckPad = Group(transform, "Duck projection", Vector3.zero);
                Shape(PrimitiveType.Cylinder,duckPad,"Plinth",new(0,.024f,0),new(3.1f,.02f,3.1f),art.Navy);
                padLamp = Shape(PrimitiveType.Cylinder,duckPad,"Shield",new(0,.048f,0),
                    new(2.86f,.012f,2.86f),art.Mint).GetComponent<Renderer>();
                Shape(PrimitiveType.Cylinder,duckPad,"Projector",new(0,.069f,0),new(2.57f,.015f,2.57f),art.Teal);
                for (int i=0; i<12; i++)
                {
                    var mark = Group(duckPad, "Marker", Vector3.zero, 30*i);
                    Block(mark, "Tick", new(0,.09f,1.13f), new(.12f,.02f,.20f), art.Cream);
                }
                exhibitDuck = CrownedDuck(duckPad,1.47f);
                for (int i=0; i<lanes.Length; i++)
                {
                    var lane = lanes[i] = Group(duckPad, "Runner warning", Vector3.zero);
                    for (int step=0; step<3; step++)
                    for (int side=-1; side<=1; side+=2)
                    {
                        var arrow = Block(lane, "Runner lane", new(side*.32f,.035f,step*1.26f),
                            new(.865f,.022f,.24f), art.Mustard);
                        arrow.transform.localRotation = Quaternion.Euler(0,side*-40,0);
                    }
                }
            }
            duckPad.position = arena.transform.position;
            duckPad.gameObject.SetActive(true);
            AnimateDucks();
        }

        internal int DuckHealth { get; private set; }
        internal bool DefendingDuck => duckPad != null && duckPad.gameObject.activeSelf;
        internal Vector3 DuckPosition => duckPad.position;
        internal void PeckDuck()
        {
            if (!DefendingDuck || DuckHealth == 0) return;
            DuckHealth -= 10;
            if (Time.time > duckHitAt + .3f) Squeak(.68f);
            duckHitAt = Time.time;
        }

        private void AnimateDucks()
        {
            if (duckHand != null && duckHand.gameObject.activeSelf)
            {
                float t = Mathf.Clamp01((Time.time - squeakedAt) * 3.6f);
                float squash = Mathf.Sin(t * Mathf.PI);
                pocketDuck.localScale = .154f * new Vector3(1+.17f*squash,1-.4f*squash,1+.13f*squash);
                pocketDuck.localPosition = Vector3.up * (.004f + .004f*Mathf.Sin(Time.time * 3));
                duckLamp.sharedMaterial = Time.time >= nextQuack ? art.Mint : art.Coral;
            }
            if (!DefendingDuck) return;
            float hit = Mathf.Clamp01(1 - (Time.time - duckHitAt) * 2.5f);
            padLamp.sharedMaterial = hit > 0 || DuckHealth <= 30 ? art.Coral : art.Mint;
            // Lift the projection out of the way when the player steps onto the pad.
            float lift = Mathf.SmoothStep(1,0,(Vector3.Distance(DuckPosition,PlayerPosition)-1f)/2.2f);
            exhibitDuck.localPosition = Vector3.up * (.39f + 2f*lift + .105f*Mathf.Sin(Time.time * 3) + .21f*hit);
            for (int i=0; i<lanes.Length; i++)
            {
                var lane = lanes[i];
                bool warning = i < IncomingRunners;
                if (lane.gameObject.activeSelf != warning) lane.gameObject.SetActive(warning);
                if (!warning) continue;
                var direction = (RunnerWarning(i) - DuckPosition).normalized;
                lane.rotation = Quaternion.LookRotation(direction);
                lane.position = DuckPosition + direction * (4.25f - Mathf.Repeat(Time.time*2,1.26f));
            }
            exhibitDuck.localRotation = Quaternion.Euler(0,Mathf.Sin(Time.time*1.34f)*25 + 37,hit*19);
        }

        private void Squeak(float pitch)
        {
            if (squeaker == null)
            {
                squeaker = gameObject.AddComponent<AudioSource>();
                squeaker.playOnAwake = false;
                squeaker.volume = .32f;
                const int rate = 24000;
                var data = new float[rate / 3];
                float angle = 0;
                for (int i=0; i<data.Length; i++)
                {
                    float u = i / (float)data.Length;
                    angle += 2*Mathf.PI * (380 + 330*Mathf.Sin(Mathf.Pow(u,.45f)*Mathf.PI)) / rate;
                    data[i] = Mathf.Sin(u*Mathf.PI) * (.61f*Mathf.Sin(angle) + .28f*Mathf.Sin(angle*2) + .1f*Mathf.Sin(angle*3));
                }
                squeaker.clip = AudioClip.Create("Royal squeak", data.Length, 1, rate, false);
                squeaker.clip.SetData(data,0);
            }
            squeaker.pitch = pitch;
            squeaker.Play();
        }
    }
}
