using UnityEngine;
using UnityEngine.AI;

namespace Westline
{
    public sealed partial class MallPrototype
    {
        private Vector3 playerEntryPosition;
        private Vector3? lastSafeFloor;
        private float nextSafeFloorUpdate;
        private float recoveryMessageEnds;

        internal bool RecentlyRecoveredPlayer => Time.unscaledTime < recoveryMessageEnds;

        private void MaintainPlayerFloor()
        {
            Vector3 position = PlayerPosition;
            if (position.y < layout.Geometry.position.y - 6f)
            {
                float yaw = player.transform.eulerAngles.y;
                float pitch = player.LookPitch;
                bool recovered = lastSafeFloor.HasValue && RestoreSafeFloor(lastSafeFloor.Value, yaw, pitch) ||
                    RestoreSafeFloor(playerEntryPosition, yaw, pitch);
                if (recovered)
                {
                    SetScooterEquipped(false);
                    connectedAnchor = null;
                    if (cable != null)
                        cable.enabled = false;
                    recoveryMessageEnds = Time.unscaledTime + 2.6f;
                }
                return;
            }

            if (!player.IsGrounded || Time.unscaledTime < nextSafeFloorUpdate)
                return;
            nextSafeFloorUpdate = Time.unscaledTime + 0.3f;
            if (layout.IsInsideSection(position) && NavMesh.SamplePosition(position, out var floor, 0.4f, NavMesh.AllAreas))
                lastSafeFloor = floor.position;
        }

        private bool RestoreSafeFloor(Vector3 position, float yaw, float pitch) =>
            NavMesh.SamplePosition(position, out var floor, 0.5f, NavMesh.AllAreas) &&
            player.RestoreCheckpointPose(floor.position, yaw, pitch);
    }
}
