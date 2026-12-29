using System;
using UnityEngine;

namespace Westline
{
    internal enum TillMove { Intro, Wind, Pitch, Return, Stunned, Mark, Slam, Scan, Miss, Finish, FollowUp }

    [Serializable]
    internal sealed class TillRun
    {
        public TillMove Move;
        public int Hits;
        public float Clock, Lane;
        public bool Crossed, Repeated;
        public Vector3 From;
    }

    public sealed partial class MallPrototype
    {
        internal const int TillGoal=6;
        internal const float TillLimit=85;
        internal const int TillPay=32000;
        internal bool TillActive => till!=null;
        internal bool Magnet { get; private set; }
        internal bool GoldMagnet { get; private set; }
        internal int TillHits => till?.Hits ?? 0;
        internal TillMove BossMove => till.Move;
        internal float BossTime => till.Clock;
        internal float BossProgress => Mathf.Clamp01(till.Clock/MoveLength);
        internal bool BossReady => resumeTill<=Time.time;
        internal float WindowStart => 1-(.89f-.09f*Heat)/MoveLength;
        internal bool CanReturn => TillActive && BossReady && BossMove==TillMove.Pitch &&
            MoveLength-till.Clock<=.89f-.09f*Heat;
        internal bool FacingTill => Vector3.Dot(player.View.transform.forward,
            (arena.transform.TransformPoint(CheckOut)-player.View.transform.position).normalized)>.62f;
        internal bool InBag => Mathf.Abs(FightPos.x-till.Lane)<BagHalfWidth;
        internal float BagHalfWidth => 1.62f+.12f*Heat;
        internal float BarZ => Mathf.Lerp(5,-3.2f,(till.Clock-.58f)/1.47f);
        internal float ScanLead => .58f+(5-FightPos.z)*1.47f/8.2f-till.Clock;
        internal float TillDirection => Vector3.SignedAngle(Vector3.ProjectOnPlane(PlayerHeading,Vector3.up),
            Vector3.ProjectOnPlane(arena.transform.TransformPoint(CheckOut)-PlayerPosition,Vector3.up),Vector3.up);
        private Vector3 FightPos => arena.transform.InverseTransformPoint(PlayerPosition);
        // In rematches, the third and fifth refunds trigger a two-for-one special.
        private bool DoubleDeal => Magnet && TillHits is 3 or 5;
        private TillMove Special => Day%2==0 ? TillMove.Mark : TillMove.Scan;
        internal string TillSpecial => Special==TillMove.Mark ? "Double bags" : "Double scans";
        private int Heat => Mathf.Min(2,TillHits/2);
        private Vector3 CheckOut => new(BossX,2.18f,7.05f);
        private float BossX => Mathf.Sin((TillHits+1)*2.1f)*1.33f;
        private TillRun till;
        private TillStage tillArt;
        private float resumeTill,earlyBlast;
        private bool selectTill;
        private float MoveLength => BossMove switch {
            TillMove.Intro=>2.35f, TillMove.Wind=>1.32f-.13f*Heat, TillMove.Pitch=>2.16f-.32f*Heat,
            TillMove.Return=>.48f, TillMove.Stunned=>.89f, TillMove.Mark=>1.8f-.19f*Heat,
            TillMove.Slam=>.62f, TillMove.Scan=>2.07f, TillMove.FollowUp=>.71f, TillMove.Finish=>1.64f, _=>1.19f
        };
        private string DodgeKey
        {
            get
            {
                Vector3 escape=arena.transform.right*(till.Lane>0?-1:1);
                var local=player.transform.InverseTransformDirection(escape);
                if(Mathf.Abs(local.z)>Mathf.Abs(local.x))
                    return local.z>0 ? "Move forward!   W" : "Back up!   S";
                return local.x>0 ? "Move right!   D" : "Move left!   A";
            }
        }

        internal string TillHint => !BossReady ? "Get ready…" : BossMove switch
        {
            TillMove.Intro => Magnet ? "Special   /   "+TillSpecial : "Blast six coins back",
            TillMove.FollowUp => Special==TillMove.Mark ? "Another bag!" : "Another scan!",
            TillMove.Mark when InBag => DodgeKey,
            TillMove.Mark => "Clear of the bag",
            TillMove.Slam => "Unexpected item!",
            TillMove.Scan when till.Crossed => "Scan complete",
            TillMove.Scan when ScanLead<=.51f => "Jump now!   Space",
            TillMove.Scan => "Get ready to jump",
            TillMove.Miss => "Keep the change!",
            TillMove.Return => "Sent back!",
            TillMove.Stunned => TillHits%2==0 ? "Price increase!" : "Refund approved",
            TillMove.Finish => "Out of order!",
            _ when !FacingTill => "Face the till",
            _ when Time.time<earlyBlast => "Wait for green",
            _ when CanReturn && !JetReady => "Recharging…",
            _ when CanReturn => "Right-click NOW",
            TillMove.Pitch => "Wait for green",
            _ => "Here comes a coin"
        };

        internal bool StartTill(MallExpoHall hall)
        {
            if (!ArcWatch || !StartNight(hall)) return false;
            var center=hall.transform.TransformPoint(new Vector3(0,0,-1.12f));
            if (!player.RestoreCheckpointPose(center,hall.transform.eulerAngles.y,-5))
            {
                EndNight(false);
                return false;
            }
            BeginTill(new TillRun(),TillLimit,false);
            return true;
        }

        private void BeginTill(TillRun state,float remaining,bool resume)
        {
            till=state;
            round=0;
            roundAt=0;
            selectTill=true;
            resumeTill=resume ? Time.time+1.25f : 0;
            earlyBlast=0;
            nightEndsAt=(resume ? resumeTill : Time.time)+remaining;
            if (tillArt==null) tillArt=new TillStage(transform,art);
            tillArt.Open(arena.transform,BossX);
            PaintTill();
        }

        private void RestoreTill(MallCheckpoint save,MallExpoHall hall)
        {
            var s=save.Till;
            if (!ArcWatch || !progression.JetFistsBuilt || s==null || save.NightEnemies.Length!=0 ||
                save.NightTime>TillLimit+.03f || save.DuckHealth!=0 || save.SodaActive || save.BlackoutActive ||
                !Enum.IsDefined(typeof(TillMove),s.Move) || s.Hits<0 || s.Hits>TillGoal ||
                (s.Move==TillMove.Finish)!=(s.Hits==TillGoal) ||
                !float.IsFinite(s.Clock) || s.Clock<0 || s.Clock>2.4f ||
                !float.IsFinite(s.Lane) || Mathf.Abs(s.Lane)>6 || !float.IsFinite(s.From.sqrMagnitude) ||
                s.From.sqrMagnitude>260) return;
            var where=hall.transform.InverseTransformPoint(PlayerPosition);
            if ((Mathf.Abs(where.x)>5.39f || Mathf.Abs(where.z)>2.3f) &&
                !player.RestoreCheckpointPose(hall.transform.position,hall.transform.eulerAngles.y,-5)) return;
            arena=hall;
            EquipGadget(PrototypeRecipe.JetFists);
            // The checkpoint restores a floor pose. Leave enough runway for a fresh jump.
            if (s.Move==TillMove.Scan && !s.Crossed)
            {
                float hitAt=.58f+(5-FightPos.z)*1.47f/8.2f;
                float rewind=Mathf.Max(0,s.Clock-hitAt+.71f);
                s.Clock-=rewind;
                BeginTill(s,Mathf.Min(TillLimit,save.NightTime+rewind),true);
                return;
            }
            BeginTill(s,save.NightTime,true);
        }

        private void BeginMove(TillMove step)
        {
            till.Move=step;
            till.Clock=0;
            till.Crossed=false;
            if (step==TillMove.Stunned) till.Repeated=false;
            if (step==TillMove.Mark) till.Lane=FightPos.x;
            if (step==TillMove.Finish) nightEndsAt=Mathf.Max(nightEndsAt,Time.time+2);
            if (step==TillMove.Wind) nextBlast=Time.time;
            tillArt.Cue(step);
        }

        private Vector3 Incoming => Vector3.Lerp(CheckOut,FightPos+Vector3.up*1.39f,BossProgress)+
            Vector3.up*(.47f*Mathf.Sin(BossProgress*Mathf.PI));

        private bool RepelCoin()
        {
            if (!CanReturn || !FacingTill)
            {
                earlyBlast=Time.time+.47f;
                return false;
            }
            if (TillHits==TillGoal-1) nightEndsAt=Mathf.Max(nightEndsAt,Time.time+2.5f);
            till.From=Incoming;
            BeginMove(TillMove.Return);
            return true;
        }

        private void PaintTill()
        {
            var coin=BossMove switch
            {
                TillMove.Pitch=>Incoming,
                TillMove.Return=>Vector3.Lerp(till.From,CheckOut,BossProgress),
                _=>CheckOut
            };
            tillArt.Animate(till,BossX,coin,CanReturn,BossProgress,BarZ,BagHalfWidth);
        }

        private void UpdateTill()
        {
            if (!BossReady) return;
            if (Phase!=DayPhase.Ready || Mathf.Abs(FightPos.x)>5.8f || Mathf.Abs(FightPos.z)>2.85f)
            {
                ReturnToExpo("Left the ring");
                return;
            }
            if (Time.time>=nightEndsAt && BossMove is not (TillMove.Finish or TillMove.Return))
            {
                ReturnToExpo("Time's up!");
                return;
            }
            float dt=Time.deltaTime;
            till.Clock+=dt;
            if (BossMove==TillMove.Scan && !till.Crossed && BarZ<=FightPos.z+.14f)
            {
                till.Crossed=true;
                if (FightPos.y<.39f) HurtPlayer(32);
                if (!TillActive || overtimeHit) return;
            }
            if (till.Clock>=MoveLength)
            {
                switch(BossMove)
                {
                    case TillMove.Wind:
                        BeginMove(TillMove.Pitch);
                        break;
                    case TillMove.Pitch:
                        HurtPlayer(36);
                        if(!TillActive || overtimeHit) return;
                        BeginMove(TillMove.Miss);
                        break;
                    case TillMove.Return:
                        till.Hits++;
                        BeginMove(TillHits==TillGoal ? TillMove.Finish : TillMove.Stunned);
                        break;
                    case TillMove.Stunned:
                        BeginMove(DoubleDeal ? Special : TillHits==2 ? TillMove.Scan : TillMove.Mark);
                        break;
                    case TillMove.Mark:
                        if (InBag) HurtPlayer(34);
                        if(!TillActive || overtimeHit) return;
                        BeginMove(TillMove.Slam);
                        break;
                    case TillMove.Slam or TillMove.Scan when DoubleDeal && !till.Repeated:
                        BeginMove(TillMove.FollowUp);
                        break;
                    case TillMove.FollowUp:
                        till.Repeated=true;
                        BeginMove(Special);
                        break;
                    case TillMove.Slam when Heat==2 && !DoubleDeal:
                        BeginMove(TillMove.Scan);
                        break;
                    case TillMove.Finish:
                        EndNight(true);
                        return;
                    default: BeginMove(TillMove.Wind); break;
                }
            }
            PaintTill();
        }
    }
}
