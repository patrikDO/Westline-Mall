using UnityEngine;

namespace Westline
{
    public sealed partial class MallPrototype
    {
        internal const int GadgetCount = (int)PrototypeRecipe.Pulse + 1;
        // The map can stay pinned while another tool is in hand. The scooter
        // can be selected without mounting it (for example while jumping).
        private PrototypeRecipe? utilitySelection;
        internal PrototypeRecipe? EquippedGadget =>
            watch.Equipped ? PrototypeRecipe.FlashlightWatch :
            RadioEquipped ? PrototypeRecipe.GuardRadio :
            GrappleEquipped ? PrototypeRecipe.Grapple :
            MesmerizerEquipped ? PrototypeRecipe.Mesmerizer :
            ScooterEquipped ? PrototypeRecipe.Scooter : utilitySelection;

        private GameObject remote;
        private float nextTeleport;
        internal float TravelPulse => Mathf.Max(ReturnPulse,Mathf.Clamp01((nextTeleport - Time.time - 5.67f) / 0.33f));

        private GameObject BuildTravelRemote()
        {
            var unit = MallArt.Group(player.View.transform, "Block teleporter", new(.195f, -.173f, .53f), -13f);
            unit.localRotation *= Quaternion.Euler(17, 0, -10);
            art.Beveled(unit, "Sleeve", new(0.024f,-0.08f,-0.12f), new(0.106f,0.11f,0.205f), art.Teal);
            art.Beveled(unit, "Hand", new(0.018f,-0.05f,-0.053f), new(0.105f,0.095f,0.11f),art.Skin[0]);
            art.Beveled(unit, "Shell", Vector3.zero, new(0.143f, 0.15f, 0.074f), art.Ink);
            MallArt.Block(unit, "Face", new(0,0,-0.039f), new(0.116f,0.118f,0.008f), art.Teal);
            for (int i = 0; i < 3; i++)
            {
                var ring = MallArt.Shape(PrimitiveType.Cylinder, unit, "Target", new(0,0.006f,-0.047f-i*0.004f),
                    new(0.09f-i*0.03f,0.0025f,0.09f-i*0.03f), i==0 ? art.Mint : i==1 ? art.Ink : art.Mustard);
                ring.transform.localRotation = Quaternion.Euler(90,0,0);
            }
            MallArt.Block(unit, "Transmit", new(0,0.077f,0), new(0.071f,0.017f,0.037f), art.Mustard);
            for (int side=-1;side<=1;side+=2)
            {
                art.Beveled(unit,"Fork",new(.064f*side,.044f,0),new(.022f,.125f,.052f),art.Bronze);
                MallDevices.Dial(unit,new(.064f*side,.11f,0),.02f,.043f,art.BannerIce,0);
                MallDevices.LightBar(unit,art,new(.064f*side,.004f,-.029f),new(.064f*side,.088f,-.029f),.006f,MallDevices.Aqua);
            }
            for (int i=0;i<3;i++)
                MallDevices.LightBar(unit,art,new(-.024f+i*.024f,-.048f,-.046f),new(-.018f+i*.024f,-.048f,-.046f),.004f,MallDevices.Amber);
            art.BatchFixtures(unit);
            return unit.gameObject;
        }

        private float blockedUntil;
        internal Vector2Int TeleportCell { get; private set; } = MallLayout.OfficeGrid;

        internal bool SetTeleportDestination(Vector2Int cell)
        {
            if (!progression.TeleporterBuilt || !layout.HasSection(cell)) return false;
            TeleportCell = cell;
            return EquipGadget(PrototypeRecipe.Teleporter);
        }

        private void Teleport()
        {
            if (Time.time < nextTeleport || !layout.TryGetSectionCenter(TeleportCell, out var center)) return;
            if (TeleportCell == MallLayout.OfficeGrid) center = office.SwitchApproach;
            // Check a few nearby landing positions if a shopper occupies the center.
            for (int i = 0; i <= 12; i++)
            {
                float angle = i * 2.4f;
                var point = center + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * (i * 0.35f);
                if (!UnityEngine.AI.NavMesh.SamplePosition(point, out var hit, 1.2f, UnityEngine.AI.NavMesh.AllAreas) ||
                    MapCellAt(hit.position) != TeleportCell || !player.RestoreCheckpointPose(hit.position, player.transform.eulerAngles.y, 0))
                    continue;
                lastCourierPosition=PlayerPosition;
                nextTeleport = Time.time + 6f;
                return;
            }
            blockedUntil = Time.time + 2f;
        }

        internal string GadgetHint => EquippedGadget switch
        {
            PrototypeRecipe.FlashlightWatch => WatchHint,
            PrototypeRecipe.GuardRadio => RadioStatus,
            PrototypeRecipe.Grapple => GrappleStatus,
            PrototypeRecipe.Mesmerizer => MesmerizerStatus,
            PrototypeRecipe.JetFists when TillActive => "Return the gold coins",
            PrototypeRecipe.JetFists => JetHint,
            PrototypeRecipe.QuackPack => DuckHint,
            PrototypeRecipe.StarLauncher => LauncherHint,
            PrototypeRecipe.ReturnStamp => StampHint,
            PrototypeRecipe.BeatBox => BeatHint,
            PrototypeRecipe.Whistle => DogHint,
            PrototypeRecipe.Pulse => PulseHint,
            PrototypeRecipe.Stim => StimRemaining > 0 ? $"Boosted   ·   {StimRemaining:0}s" :
                nextStim > Time.time ? $"Recharging   ·   {nextStim - Time.time:0}s" :
                ShockDose ? $"Click   ·   Heal + shock {DoseRange} m" : "Click  ·  Heal and boost",
            PrototypeRecipe.Teleporter when FreightHint is { } freightTip => freightTip,
            PrototypeRecipe.Teleporter => blockedUntil > Time.time ? "Landing blocked" :
                nextTeleport > Time.time ? $"Recharging   ·   {nextTeleport - Time.time:0.0}s" :
                $"Click to travel   ·   {BlockId(TeleportCell)}",
            PrototypeRecipe.Scooter => ScooterHint,
            _ => ""
        };

        internal void HolsterGadget()
        {
            if (TillActive || Invaded) return;
            HolsterOtherPrototypes(PrototypeRecipe.Minimap);
            utilitySelection = null;
        }

        internal bool EquipGadget(PrototypeRecipe item)
        {
            if (TillActive && item!=PrototypeRecipe.JetFists || Invaded && item!=PrototypeRecipe.Pulse) return false;
            // The pinned minimap has its own toggle and never takes up a hand.
            if ((uint)item >= GadgetCount || item == PrototypeRecipe.Minimap || !progression.HasPrototype(item) && !(Invaded && item==PrototypeRecipe.Pulse)) return false;
            if (EquippedGadget == item) return true;
            HolsterOtherPrototypes(item);
            switch (item)
            {
                case PrototypeRecipe.FlashlightWatch:
                    watch.ToggleEquip();
                    if (BlackoutActive && !watch.Lit) watch.ToggleBeam();
                    break;
                case PrototypeRecipe.GuardRadio: ToggleRadio(); break;
                case PrototypeRecipe.Grapple: SetGrappleEquipped(true); break;
                case PrototypeRecipe.Mesmerizer: SetMesmerizerEquipped(true); break;
                case PrototypeRecipe.JetFists:
                    utilitySelection = item;
                    EquipJetFists();
                    break;
                case PrototypeRecipe.Pulse:
                    utilitySelection=item;
                    EquipPulse();
                    break;
                case PrototypeRecipe.Whistle:
                    utilitySelection=item;
                    EquipWhistle();
                    break;
                case PrototypeRecipe.BeatBox:
                    utilitySelection=item;
                    EquipBeatBox();
                    break;
                case PrototypeRecipe.ReturnStamp:
                    utilitySelection=item;
                    EquipStamp();
                    break;
                case PrototypeRecipe.StarLauncher:
                    utilitySelection = item;
                    EquipLauncher();
                    break;
                case PrototypeRecipe.QuackPack:
                    utilitySelection = item;
                    EquipDuck();
                    break;
                case PrototypeRecipe.Stim:
                    utilitySelection = item;
                    EquipStim();
                    break;
                case PrototypeRecipe.Teleporter:
                    utilitySelection = item;
                    if (remote == null) remote = BuildTravelRemote();
                    remote.SetActive(true);
                    break;
                default: utilitySelection = item; break;
            }
            return true;
        }

        internal bool CycleGadget(int step)
        {
            if (step == 0 || IsPaused || TillActive || Invaded) return false;
            int index = EquippedGadget is { } selected ? (int)selected : step > 0 ? -1 : 0;
            for (int i = 0; i < GadgetCount; i++)
            {
                index = (index + (step > 0 ? 1 : -1) + GadgetCount) % GadgetCount;
                if (EquipGadget((PrototypeRecipe)index)) return true;
            }
            return false;
        }

        internal bool HandlePrimaryClick()
        {
            if (IsPaused) return false;
            if (GrapplePulling) return false;
            if (BeatPlaying)
            {
                TapBeat();
                return false;
            }
            if (TargetOrbit != null)
            {
                ThrowOrbitBall();
                return false;
            }
            if (TargetTierChecklist || WaitingForPayout) return false;
            if (MesmerizerEquipped && TargetRoboticsDemo is { Faulted: true } &&
                (!IsServiceTarget(TargetRoboticsDemo) || Time.time >= nextPulse))
            {
                TryRecalibratingPulse();
                return false;
            }
            if (IsServiceTarget(TargetRoboticsDemo)) return ServiceDemo(TargetRoboticsDemo);
            if (ActionPrompt != null) return OpenActions();
            switch (EquippedGadget)
            {
                case PrototypeRecipe.FlashlightWatch: watch.ToggleBeam(); break;
                case PrototypeRecipe.GuardRadio: TryRadioDispatch(); break;
                case PrototypeRecipe.Grapple: UseGrapple(); break;
                case PrototypeRecipe.Mesmerizer: TryRecalibratingPulse(); break;
                case PrototypeRecipe.JetFists: TryJetBlast(); break;
                case PrototypeRecipe.Teleporter: Teleport(); break;
                case PrototypeRecipe.Stim: UseStim(); break;
                case PrototypeRecipe.QuackPack: Quack(); break;
                case PrototypeRecipe.StarLauncher: FireFoam(); break;
                case PrototypeRecipe.ReturnStamp: UseReturnStamp(); break;
                case PrototypeRecipe.BeatBox: StartSet(); break;
                case PrototypeRecipe.Whistle: BlowWhistle(); break;
                case PrototypeRecipe.Pulse: FirePulse(); break;
                case PrototypeRecipe.Scooter:
                    if (ScooterEquipped || SetScooterEquipped(true)) player.AccelerateScooter();
                    break;
            }
            // Continue updating cable, pulse, movement and automatic settlement.
            return false;
        }

        internal int TabletSession { get; private set; }
        internal bool TabletOpen { get; private set; }
        internal bool CharmsRequested { get; private set; }
        internal bool LunchRequested { get; private set; }
        internal bool ReviewRequested { get; private set; }
        internal bool OpenTablet(bool patrol = false, bool charms = false, bool lunch = false, bool post = false, bool reviews = false)
        {
            if (IsPaused || reloadingScene || TitleOpen) return false;
            PatrolRequested = patrol;
            CharmsRequested = charms;
            LunchRequested = lunch;
            ReviewRequested = reviews;
            DeliveryRequested = post;
            TabletSession++;
            TabletOpen = true;
            SetPaused(true);
            return true;
        }

        internal void CloseTablet()
        {
            if (!TabletOpen) return;
            TabletOpen = false;
            SetPaused(false);
        }

        internal void TogglePinnedMap()
        {
            if (progression.MinimapBuilt) MapVisible = !MapVisible;
        }
    }
}
