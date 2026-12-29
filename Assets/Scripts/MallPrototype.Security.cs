using System.Collections.Generic;
using UnityEngine;

namespace Westline
{
    public sealed partial class MallPrototype
    {
        private const int DefaultReputation = 80;
        private readonly List<MallTenant> securityReports = new();
        private int highPriceRefusalsToday;
        private bool reportedTheftToday;
        private bool mainDoorsOnlyToday;
        private float nextChiefDispatchAt;
        private MallGuard guard;
        private MallGuard reliefGuard;
        private GameObject radio;

        internal int Reputation { get; private set; } = DefaultReputation;
        internal MallTenant NextSecurityReport => securityReports.Count == 0 ? null : securityReports[0];
        internal MallTenant GuardAssignment => guard?.Assignment ?? reliefGuard?.Assignment ?? RadioReportAssignment;
        internal int GuardsResponding => (guard?.Assignment != null ? 1 : 0) + (reliefGuard?.Assignment != null ? 1 : 0) +
            (RadioReportAssignment != null ? 1 : 0);
        internal int OpenSecurityReports => securityReports.Count;
        internal bool GuardAvailable => guard?.Available == true || reliefGuard?.Available == true;
        internal bool GuardRespondingTo(MallTenant tenant) => tenant != null &&
            (guard?.Assignment == tenant || reliefGuard?.Assignment == tenant || RadioReportAssignment == tenant);
        internal bool HasSecurityPractice => leases.Exists(lease => lease.Shop.Kind == ShopKind.Security);
        internal bool AutomaticGuardDispatch { get; private set; }
        internal bool MainDoorsOnly { get; private set; }
        internal bool RadioEquipped => radio != null && radio.activeSelf;
        private MallTenant NextUnassignedReport => securityReports.Find(tenant => !GuardRespondingTo(tenant));

        private void UpdatePrototypeControls()
        {
            if (Input.GetKeyDown(KeyCode.M)) TogglePinnedMap();
            float wheel = Input.mouseScrollDelta.y;
            if (wheel != 0f)
                CycleGadget(wheel < 0 ? 1 : -1);
            for (int i = 0; i < Mathf.Min(10,GadgetCount); ++i)
            {
                if (!Input.GetKeyDown(i == 9 ? KeyCode.Alpha0 : KeyCode.Alpha1 + i)) continue;
                var item = (PrototypeRecipe)i;
                if (item == PrototypeRecipe.Minimap)
                {
                    TogglePinnedMap();
                }
                else if (item == PrototypeRecipe.Scooter)
                {
                    if (ScooterEquipped) HolsterGadget();
                    else if (player.CanMountScooter && EquipGadget(item)) SetScooterEquipped(true);
                }
                else if (EquippedGadget == item) HolsterGadget();
                else EquipGadget(item);
            }
            if (Input.GetKeyDown(KeyCode.F)) watch.ToggleBeam();
            SyncScooterModel();
            if (GrappleEquipped)
                UpdateGrapple();
            else if (MesmerizerEquipped)
                UpdateMesmerizer();
            else if (Input.GetKeyDown(KeyCode.G))
                TryRadioDispatch();
            else if (Input.GetKeyDown(KeyCode.H))
                TryDispatchBeacon();
        }

        private void HolsterOtherPrototypes(PrototypeRecipe keep)
        {
            if (keep!=PrototypeRecipe.Pulse && blaster!=null) blaster.Hide();
            if (keep!=PrototypeRecipe.Whistle && whistle!=null) whistle.gameObject.SetActive(false);
            if (keep!=PrototypeRecipe.BeatBox && boombox!=null) PutAwayBeatBox();
            if (keep!=PrototypeRecipe.ReturnStamp && stampDevice!=null) stampDevice.gameObject.SetActive(false);
            if (keep != PrototypeRecipe.StarLauncher && launcher != null) launcher.gameObject.SetActive(false);
            if (keep != PrototypeRecipe.QuackPack && duckHand != null) duckHand.gameObject.SetActive(false);
            if (keep != PrototypeRecipe.Stim && stimDevice != null) stimDevice.gameObject.SetActive(false);
            if (keep != PrototypeRecipe.Teleporter && remote != null) remote.SetActive(false);
            if (keep != PrototypeRecipe.JetFists && gauntlets != null)
            {
                player.CancelJetDive();
                gauntlets.SetActive(false);
            }
            if (keep != utilitySelection) utilitySelection = null;
            if (keep != PrototypeRecipe.FlashlightWatch && watch.Equipped)
                watch.ToggleEquip();
            if (keep != PrototypeRecipe.GuardRadio && RadioEquipped)
                radio.SetActive(false);
            if (keep != PrototypeRecipe.Grapple && GrappleEquipped)
                SetGrappleEquipped(false);
            if (keep != PrototypeRecipe.Mesmerizer && MesmerizerEquipped)
                SetMesmerizerEquipped(false);
            if (keep != PrototypeRecipe.Scooter && ScooterEquipped)
                SetScooterEquipped(false);
        }

        internal void ToggleRadio()
        {
            if (!progression.GuardRadioBuilt)
                return;
            if (RadioEquipped)
            {
                radio.SetActive(false);
                return;
            }
            HolsterOtherPrototypes(PrototypeRecipe.GuardRadio);
            if (radio == null)
                radio = BuildGuardRadio();
            radio.SetActive(true);
        }

        internal int TryDispatchBeacon()
        {
            if (!DispatchBeaconUnlocked || !RadioEquipped)
                return 0;

            int sent = 0;
            foreach (var report in securityReports)
            {
                if (!GuardAvailable)
                    break;
                if (DispatchGuard(report))
                    sent++;
            }
            return sent;
        }

        private GameObject BuildGuardRadio()
        {
            var handset = MallArt.Group(player.View.transform, "Equipped guard radio", new(.235f,-.16f,.48f), -15f);
            handset.localRotation *= Quaternion.Euler(13f,0,-11f);
            MallDevices.Grip(handset, art);
            MallDevices.Radio(handset, art);
            return handset.gameObject;
        }

        internal bool TryHireGuard()
        {
            if (Phase is DayPhase.Foreclosed or DayPhase.Unavailable || progression.GuardHired ||
                !HasSecurityPractice || CashCents < MallProgression.GuardPriceCents ||
                !StartGuard())
                return false;

            CashCents -= MallProgression.GuardPriceCents;
            progression.HireGuard();
            RefreshProgression();
            RefreshLedger();
            SavePlanningCheckpoint();
            return true;
        }

        private bool StartGuard()
        {
            guard ??= new MallGuard(layout, art, layout.Geometry.position);
            return guard.Enlist(layout.Geometry.position);
        }

        private bool StartReliefGuard()
        {
            Vector2Int wing = Vector2Int.zero;
            foreach (var section in expansions)
                if (section.sqrMagnitude > wing.sqrMagnitude)
                    wing = section;

            var center = layout.Geometry.TransformPoint(new Vector3(wing.x, 0, wing.y) * MallLayout.SectionSize);
            reliefGuard ??= new MallGuard(layout, art, center, relief: true);
            return reliefGuard.Enlist(center + Vector3.back * 2f) || reliefGuard.Enlist(layout.Geometry.position);
        }

        internal bool TryHireReliefGuard()
        {
            if (Phase != DayPhase.Ready || !progression.SecurityChiefHired || progression.ReliefGuardHired ||
                !HasSecurityPractice || CashCents < MallProgression.ReliefGuardPriceCents || !StartReliefGuard())
                return false;

            CashCents -= MallProgression.ReliefGuardPriceCents;
            progression.HireReliefGuard();
            RefreshProgression();
            RefreshLedger();
            SavePlanningCheckpoint();
            return true;
        }

        // The log, nameplates and keyboard shortcut share the same hiring rules.
        internal string ChiefHireBlocker =>
            progression.SecurityChiefHired ? "Chief on staff" :
            Phase is DayPhase.Foreclosed or DayPhase.Unavailable ? "Office unavailable" :
            progression.Tier < 4 ? "Reach Tier 4" :
            !progression.GuardHired ? "Hire a guard first" :
            !HasSecurityPractice ? "Lease North Gate Security" :
            CashCents < MallProgression.SecurityChiefPriceCents ?
                $"Need {Money(MallProgression.SecurityChiefPriceCents - CashCents)} more" : null;

        internal bool TryHireSecurityChief()
        {
            if (ChiefHireBlocker != null)
                return false;

            CashCents -= MallProgression.SecurityChiefPriceCents;
            progression.HireSecurityChief();
            RefreshProgression();
            RefreshLedger();
            SavePlanningCheckpoint();
            return true;
        }

        internal void ToggleGuardAutomation()
        {
            if (!progression.SecurityChiefHired || Phase is DayPhase.Foreclosed or DayPhase.Unavailable)
                return;
            AutomaticGuardDispatch = !AutomaticGuardDispatch;
            nextChiefDispatchAt = Time.time + 2f;
            RefreshProgression();
            SavePlanningCheckpoint();
        }

        internal bool SetMainDoorsOnly(bool mainOnly)
        {
            if (!progression.SecurityChiefHired || Phase != DayPhase.Ready || MainDoorsOnly == mainOnly)
                return false;
            MainDoorsOnly = mainOnly;
            SavePlanningCheckpoint();
            return true;
        }

        // At most one attempt per day, with the first on day two. Repeated
        // price refusals and crowded concourses can bring an attempt forward.
        private MallThief thief;
        private float attemptAt, theftNoticeUntil, nextAlarm;
        private string theftNotice;
        internal MallThief ActiveThief => thief?.Active == true ? thief : null;
        internal Vector3? PatrolPosition => guard?.OnDuty == true ? guard.Position : null;
        internal Vector3? ReliefPosition => reliefGuard?.OnDuty == true ? reliefGuard.Position : null;
        internal Vector3? ResponderPosition => radioGuard?.OnDuty == true ? radioGuard.Position : null;
        internal string TheftNotice => CoinCue ?? (Time.time < theftNoticeUntil ? theftNotice : VaultCue ?? SafeCue);

        private void ScheduleTheft()
        {
            float chance = Mathf.Clamp01(.40f + .10f * progression.Tier - (mainDoorsOnlyToday ? .18f : 0f));
            attemptAt = Day > 1 && (Day == 2 || Random.value < chance)
                ? Time.time + (Day == 2 ? 32f : Random.Range(.18f, .57f) * TradingDuration)
                : float.PositiveInfinity;
        }

        private void CheckTheftRisk(MallTenant tenant, bool priceRefusal)
        {
            if (Phase != DayPhase.Trading || Day < 2 || reportedTheftToday || SecondsRemaining < 42) return;
            bool cameras = layout.HasCameraCoverage(tenant.Bay.ShopOrigin.position);
            if (priceRefusal)
            {
                int limit = (progression.GuardHired ? 5 : 3) + (mainDoorsOnlyToday ? 1 : 0) + (cameras ? 2 : 0);
                if (tenant.AgreedShare < 35 || ++highPriceRefusalsToday < limit) return;
            }
            else if (dailyArrivals < 18 || occupiedRetailCells.Count < 3 || visitors.Count < 8 ||
                Random.value > (cameras || mainDoorsOnlyToday ? .018f : .055f)) return;
            attemptAt = Mathf.Min(attemptAt, Time.time + 3f);
        }

        private bool StartTheft()
        {
            MallTenant target = null;
            int count = 0;
            foreach (var tenant in leases)
            {
                if (tenant.Bay.KioskOnly || tenant.Shop.OnStrike || securityReports.Contains(tenant) ||
                    !tenant.Shop.isActiveAndEnabled) continue;
                if (Random.Range(0, ++count) == 0) target = tenant;
            }
            if (target == null) return false;
            var entry = layout.VisitorEntry(target.Bay.Frontage.position);
            thief = new MallThief(layout, art, target, entry.position);
            if (!thief.Active) { RemoveThief(); return false; }
            reportedTheftToday = true;
            ShowIncident("Suspect", target);
            return true;
        }

        private void ShowIncident(string message, MallTenant tenant)
        {
            theftNotice = $"{message}  ·  {tenant.Shop.ShopName}";
            theftNoticeUntil = Time.time + 3.8f;
        }

        private void EndChase()
        {
            if (guard?.Pursuing == true) guard.EndPursuit();
            if (reliefGuard?.Pursuing == true) reliefGuard.EndPursuit();
            if (radioGuard?.Pursuing == true) radioGuard.EndPursuit();
        }

        private void RemoveThief()
        {
            EndChase();
            thief?.Remove();
            thief = null;
        }

        private void StopThief(bool byGuard)
        {
            EndChase();
            if (!thief.Enemy.Out) thief.Enemy.Knockout();
            if (byGuard) RecordBeaconResponse();
            ShowIncident(byGuard ? "Guard intercepted" : "Theft stopped", thief.Target);
            DropSafe(byGuard);
            RefreshProgression();
        }

        private void UpdateTheft()
        {
            if (Phase != DayPhase.Trading)
            {
                if (thief != null) RemoveThief();
                return;
            }
            if (thief == null)
            {
                if (!reportedTheftToday && Time.time >= attemptAt && SecondsRemaining >= 38 && !StartTheft())
                    attemptAt = Time.time + 5f;
                return;
            }
            var tenant = thief.Target;
            if (tenant == null || tenant.Shop == null || !tenant.Shop.isActiveAndEnabled || tenant.Shop.OnStrike)
            {
                RemoveThief();
                return;
            }
            if (thief.Active && thief.Visual.Down)
            {
                thief.Stop(Vector3.zero);
                StopThief(false);
            }
            if (thief.Active)
            {
                // Any guard can intercept a thief within sight. A remote alarm diverts
                // just one patrol so the rest of the mall keeps its coverage.
                if (guard?.Intercept(thief) == true || reliefGuard?.Intercept(thief) == true ||
                    radioGuard?.Pursuing == true && radioGuard.Intercept(thief))
                    StopThief(true);
                else if (thief.Alarm && GuardAvailable && Time.time >= nextAlarm)
                {
                    nextAlarm = Time.time + .4f;
                    bool Nearby(MallGuard officer) => officer?.Available == true &&
                        (officer.Position - thief.Position).sqrMagnitude < 32f * 32f;
                    if (AutomaticGuardDispatch || layout.HasCameraCoverage(tenant.Bay.ShopOrigin.position) ||
                        Nearby(guard) || Nearby(reliefGuard))
                        SendPatrol(layout.CellAt(thief.Position));
                }
            }
            var before = thief.State;
            thief.Tick(this);
            if (before == thief.State && thief.State != MallThief.Stage.Gone) return;
            switch (thief.State)
            {
                case MallThief.Stage.Grabbing:
                    ShowIncident("Theft in progress", tenant);
                    break;
                case MallThief.Stage.Fleeing:
                    ShowIncident("Thief fleeing", tenant);
                    break;
                case MallThief.Stage.Escaped:
                    ShowIncident("Thief escaped", tenant);
                    if (!securityReports.Contains(tenant)) OpenShopliftingReport(tenant);
                    RemoveThief();
                    break;
                case MallThief.Stage.Gone:
                    RemoveThief();
                    break;
            }
        }

        private bool OpenShopliftingReport(MallTenant tenant)
        {
            reportedTheftToday = true;
            securityReports.Add(tenant);
            tenant.Shop.ShowUnpaidItem();
            RefreshProgression();
            return true;
        }

        internal bool HasSecurityReport(MallTenant tenant) => securityReports.Contains(tenant);

        internal bool ResolveSecurityReport(MallTenant tenant) => ClearSecurityReport(tenant, byGuard: false);

        private bool ClearSecurityReport(MallTenant tenant, bool byGuard)
        {
            if (!securityReports.Remove(tenant))
                return false;
            CancelGuardDispatch(tenant);
            if (byGuard)
                RecordBeaconResponse();
            RefreshProgression();
            SavePlanningCheckpoint();
            return true;
        }

        internal bool DispatchGuard(MallTenant tenant)
        {
            if (!GuardAvailable || !HasSecurityReport(tenant) || GuardRespondingTo(tenant))
                return false;

            var first = guard;
            var second = reliefGuard;
            if (reliefGuard?.Available == true && (guard?.Available != true ||
                (reliefGuard.Position - tenant.Bay.ShopOrigin.position).sqrMagnitude <
                (guard.Position - tenant.Bay.ShopOrigin.position).sqrMagnitude))
                (first, second) = (second, first);

            if (first?.Dispatch(tenant) != true && second?.Dispatch(tenant) != true)
                return false;
            RefreshProgression();
            return true;
        }

        private void CancelGuardDispatch(MallTenant tenant)
        {
            guard?.Cancel(tenant);
            reliefGuard?.Cancel(tenant);
            if (RadioReportAssignment == tenant) radioGuard?.Cancel(tenant);
        }

        private void UpdateSecurity()
        {
            UpdateTheft();
            UpdateSafe();
            UpdatePatrols();
            UpdateRadioCall();
            TickGuard(guard);
            TickGuard(reliefGuard);
            if (AutomaticGuardDispatch && GuardAvailable && (Phase is DayPhase.Trading or DayPhase.Ready) &&
                Time.time >= nextChiefDispatchAt && NextUnassignedReport is { } report)
            {
                nextChiefDispatchAt = Time.time + 4f;
                DispatchGuard(report);
            }
        }

        private void TickGuard(MallGuard officer)
        {
            if (officer == null)
                return;
            var previous = officer.Assignment;
            var finished = officer.Tick();
            if (finished != null)
                ClearSecurityReport(finished, byGuard: true);
            else if (previous != officer.Assignment)
                RefreshProgression();
        }

        private void FinishSecurityDay()
        {
            int change = securityReports.Count == 0 ? 2 : -3 * securityReports.Count;
            if (NextRoboticsIssue != null)
                change -= 3;
            Reputation = Mathf.Clamp(Reputation + change, 0, 100);
        }
    }
}
