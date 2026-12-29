using System.Collections.Generic;
using UnityEngine;
using static Westline.MallArt;

namespace Westline
{
    public sealed partial class MallPrototype
    {
        private readonly GameObject[] coils = new GameObject[2];
        private readonly LineRenderer[] links = new LineRenderer[4];
        private readonly LineRenderer[] filament = new LineRenderer[2];
        private int coilLevel = -1;
        private int liveLinks;

        private void BuildCoils(Transform hand, int index)
        {
            var unit = Group(hand, "Arc coil", new Vector3(index==0 ? .075f : -.075f,.106f,-.032f));
            coils[index] = unit.gameObject;
            MallDevices.Dial(unit,Vector3.zero,.058f,.128f,art.Navy);
            for (int i=-2; i<=2; ++i)
                MallDevices.Dial(unit,new Vector3(0,0,i*.023f),.073f,.009f,art.BannerGold);
            MallDevices.Dial(unit,new Vector3(0,0,-.065f),.045f,.018f,art.Ink);
            var light = filament[index] = MallDevices.LightBar(unit,art,Vector3.zero,Vector3.zero,.009f,MallDevices.Aqua);
            light.loop = true;
            light.positionCount = 24;
            for (int i=0;i<24;i++)
                light.SetPosition(i,new Vector3(Mathf.Cos(i*Mathf.PI/12)*.021f,Mathf.Sin(i*Mathf.PI/12)*.021f,-.076f));
            coils[index].SetActive(false);
        }

        private void AnimateCoils()
        {
            if (coilLevel != ArcRank)
            {
                coilLevel = ArcRank;
                foreach (var part in coils) part.SetActive(coilLevel > 0);
                displayedCharge = -1;
            }
            if (ArcRank == 0) return;
            var color = ArcRank == 3 ? MallDevices.Amber : new Color(.36f,.88f,1);
            foreach (var light in filament)
                light.startColor = light.endColor = Time.time >= nextBlast ? color : new Color(.38f,.51f,.56f);
            if (liveLinks == 0) return;
            float fade = Mathf.Clamp01(1-(Time.time-firedAt)/.38f);
            for (int i=0;i<liveLinks;i++)
            {
                var line = links[i];
                line.enabled = fade > 0;
                line.widthMultiplier = .078f * fade;
                line.startColor = Color.white;
                line.endColor = color;
            }
            if (fade == 0) liveLinks = 0;
        }

        // The shockwave still moves the crowd. Only actual enemies can conduct electricity.
        private void ChainBlast(MallEnemy source, HashSet<Component> hit)
        {
            Vector3 point = source.transform.position + Vector3.up;
            for (int hop=0; hop < ArcRank+1; hop++)
            {
                float maxRange = ArcRank == 3 ? 11 : 8;
                float best = maxRange*maxRange;
                MallEnemy next = null;
                void Consider(MallEnemy candidate)
                {
                    if (candidate == null || !candidate.Dangerous) return;
                    var visual = candidate.GetComponent<MallPersonVisual>();
                    if (visual.Down || hit.Contains(visual)) return;
                    var there = candidate.transform.position + Vector3.up;
                    float d = (there-point).sqrMagnitude;
                    if (d >= best || Physics.Linecast(point,there,1<<0,QueryTriggerInteraction.Ignore)) return;
                    next = candidate;
                    best = d;
                }
                foreach (var enemy in hostiles) Consider(enemy);
                Consider(ThiefBody);
                if (next == null) return;
                var to = next.transform.position + Vector3.up;
                var visual = next.GetComponent<MallPersonVisual>();
                var impulse = (to-point).normalized*3.4f + Vector3.up*1.9f;
                if (!HitPerson(visual, impulse, false, ArcRank == 3 ? 110 : 75)) return;
                hit.Add(visual);

                var line = links[hop];
                if (line == null)
                {
                    line = links[hop] = MallDevices.LightBar(wave, art, Vector3.zero, Vector3.zero,.065f,MallDevices.Aqua);
                    line.useWorldSpace = true;
                    line.positionCount = 21;
                }
                line.enabled = true;
                liveLinks = hop+1;
                var side = Vector3.Cross(Vector3.up,(to-point).normalized);
                for (int i=0;i<=20;i++)
                {
                    float t = i/20f;
                    var jitter = (side*Mathf.Sin(i*7.35f+hop) + Vector3.up*Mathf.Sin(i*8.9f))*Mathf.Sin(Mathf.PI*t);
                    line.SetPosition(i, Vector3.Lerp(point,to,t)+jitter*.31f);
                }
                point = to;
            }
        }
    }
}
