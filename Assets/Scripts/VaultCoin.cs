using UnityEngine;
using static Westline.MallArt;
using static Westline.MallDevices;

namespace Westline
{
    public sealed partial class MallPrototype
    {
        private const float CoinInterval = 2.1f, CoinFuse = 1.32f, CoinRadius = 3.65f;
        private VaultCoin coinTrap;
        private Vector3 trapSpot;
        private float trapClock, trapFlash;
        private bool trapArmed, coinLeaped;

        private string CoinCue => !VaultActive || !vault.FastVault ? null :
            coinLeaped && trapFlash > 0 ? "Clean jump   ·   Jet Fists ready" :
            trapArmed && (PlayerPosition-trapSpot).sqrMagnitude < 81 ?
                trapClock < .53f ? "HOT COIN   ·   JUMP!" : "Hot coin   ·   Watch the ring" : null;

        private void ResetCoinTrap()
        {
            trapClock = CoinInterval;
            trapFlash = 0;
            trapArmed = coinLeaped = false;
            coinTrap?.Hide();
        }

        // Flight and combat use the same scaled clock. The coin stays where it
        // dropped, so catching the safe or taking a different aisle is safe.
        private void TickCoinTrap()
        {
            if (!vault.FastVault) return;
            coinTrap ??= new VaultCoin(transform,art);
            trapClock -= Time.deltaTime;
            if (trapClock <= 0 && !trapArmed)
            {
                trapSpot = VaultPoint;
                trapArmed = true;
                trapClock = CoinFuse;
            }
            if (trapArmed && trapClock <= 0)
            {
                trapArmed = coinLeaped = false;
                trapClock = CoinInterval;
                trapFlash = .7f;
                var delta = PlayerPosition - trapSpot;
                if (delta.y <= 2.25f && Vector3.ProjectOnPlane(delta,Vector3.up).sqrMagnitude <= CoinRadius*CoinRadius &&
                    !Physics.Linecast(trapSpot+Vector3.up*.5f,PlayerPosition+Vector3.up*.5f,1,QueryTriggerInteraction.Ignore))
                {
                    if (delta.y < .45f) HurtPlayer(18);
                    else
                    {
                        coinLeaped = true;
                        nextBlast = Time.time;
                    }
                }
            }
            if (trapArmed)
            {
                coinTrap.Arm(trapSpot,CoinRadius,trapClock/CoinFuse);
            }
            else if (trapFlash > 0)
            {
                trapFlash = Mathf.Max(0,trapFlash-Time.deltaTime);
                if (trapFlash <= 0) coinTrap.Hide();
                else coinTrap.Pop(trapSpot,CoinRadius,trapFlash/.7f,coinLeaped);
            }
        }

        private static bool ValidTrap(MallCheckpoint save)
        {
            if (!save.FastVault) return !save.CoinArmed && save.CoinTimer == 0;
            if (!save.CoinArmed) return save.CoinTimer is >= 0 and <= CoinInterval;
            return save.CoinTimer is > 0 and <= CoinFuse &&
                save.CoinSpot.sqrMagnitude < 1e8f;
        }
    }

    internal sealed class VaultCoin
    {
        private static readonly Color Warning = new(1,.17f,.055f);
        private readonly Transform root, token;
        private readonly LineRenderer rim, fuse;
        private readonly Transform[] sparks = new Transform[10];

        internal VaultCoin(Transform scene,MallArt art)
        {
            root = Group(scene,"Hot coin",Vector3.zero);
            token = Group(root,"Live token",Vector3.zero);
            Dial(token,Vector3.zero,1.04f,.15f,art.Mustard);
            for (int i=0;i<2;i++)
            {
                var face=Group(token,"Warning",Vector3.zero,i*180);
                Dial(face,new(0,0,-.08f),.88f,.03f,art.Coral);
                var ring=LightRing(face,art,.446f,.05f,Amber);
                ring.transform.localPosition = new(0,0,-.1f);
                ring.transform.localRotation = Quaternion.Euler(90,0,0);
                LightBar(face,art,new(0,.26f,-.117f),new(0,-.038f,-.117f),.125f,Color.white);
                Dial(face,new(0,-.239f,-.112f),.15f,.037f,art.Cream);
            }
            rim = LightRing(root,art,1,.085f,Warning);
            fuse = LightRing(root,art,1,.12f,Amber);
            for(int i=0;i<sparks.Length;i++)
                sparks[i]=LightBar(root,art,Vector3.zero,Vector3.forward*.54f,.07f,Amber).transform;
            Hide();
        }

        internal void Hide() => root.gameObject.SetActive(false);

        internal void Arm(Vector3 at,float radius,float fraction)
        {
            root.position = at+Vector3.up*.076f;
            root.gameObject.SetActive(true);
            token.gameObject.SetActive(true);
            token.localRotation = Quaternion.Euler(0,Time.time*200,9);
            token.localPosition = Vector3.up*(.83f+.09f*Mathf.Sin(Time.time*11));
            rim.startColor = rim.endColor = fraction<.4f && Mathf.Sin(Time.time*23)>0 ? Color.white : Warning;
            rim.transform.localScale = Vector3.one*radius;
            fuse.transform.localScale = Vector3.one*(.2f+fraction*radius);
            fuse.startColor = fuse.endColor = Amber;
            foreach(var spark in sparks) spark.gameObject.SetActive(false);
        }

        internal void Pop(Vector3 at,float radius,float left,bool jumped)
        {
            root.position = at + Vector3.up*.09f;
            token.gameObject.SetActive(false);
            rim.startColor = rim.endColor = jumped ? Aqua : Warning;
            fuse.startColor = fuse.endColor = jumped ? Aqua : Amber;
            var scale = Mathf.Min(1,(1-left)*3.3f);
            rim.transform.localScale = Vector3.one*scale*radius;
            fuse.transform.localScale = Vector3.one*scale*radius*.8f;
            for(int i=0;i<sparks.Length;i++)
            {
                var spark=sparks[i];
                spark.gameObject.SetActive(true);
                spark.localRotation = Quaternion.Euler(0,i*36,0);
                spark.localPosition = spark.forward*scale*radius + Vector3.up*(2*left*(1-left));
                spark.localScale = Vector3.one*left;
            }
        }
    }
}
