using System.Collections.Generic;
using UnityEngine;

namespace Westline
{
    public sealed partial class MallPrototype
    {
        private readonly List<MapDestination> ownerReports = new(4);
        private int ownerReportIndex;

        internal bool TargetOwnerReports { get; private set; }
        internal int OwnerReportCount => ownerReports.Count;
        internal MapDestination OwnerReport => ownerReports.Count == 0 ? MapDestination.None : ownerReports[ownerReportIndex];
        internal bool CanTrackOwnerReport => progression.MinimapBuilt &&
            OwnerReport is MapDestination.Payout or MapDestination.Security or MapDestination.Robotics;

        private void RefreshOwnerReports()
        {
            var selected = OwnerReport;
            ownerReports.Clear();
            if (ArrearsCents > 0)
                ownerReports.Add(MapDestination.Office);
            if (NextDispute != null || NextTradingStrike != null)
                ownerReports.Add(MapDestination.Payout);
            if (NextSecurityReport != null)
                ownerReports.Add(MapDestination.Security);
            if (NextRoboticsIssue != null)
                ownerReports.Add(MapDestination.Robotics);
            ownerReportIndex = Mathf.Max(0, ownerReports.IndexOf(selected));
            office.WriteOwnerReports(ownerReports.Count);
        }

        internal void BrowseOwnerReports(int direction)
        {
            int count = OwnerReportCount;
            if (count > 1)
                ownerReportIndex = (ownerReportIndex + direction % count + count) % count;
        }

        internal bool TrackOwnerReport()
        {
            if (!CanTrackOwnerReport)
                return false;

            var previous = tracking;
            tracking = OwnerReport;
            if (!TryGetMapDestination(out _, out _))
            {
                tracking = previous;
                return false;
            }
            MapVisible = true;
            return true;
        }
    }
}
