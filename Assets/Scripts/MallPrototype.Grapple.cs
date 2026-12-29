using UnityEngine;

namespace Westline
{
    public sealed partial class MallPrototype
    {
        private GameObject grapple;
        private Transform grappleSpool;
        private LineRenderer cable;
        private RaycastHit? grappleTarget;
        private Vector3? connectedAnchor;
        private float nextQuantumBlink;

        internal bool GrappleEquipped => grapple != null && grapple.activeSelf;
        internal bool GrappleAnchorInSight => GrappleEquipped && grappleTarget != null;
        internal bool GrapplePulling => GrappleEquipped && player.Pulling;
        internal string GrappleStatus => WireHint ?? (player.Pulling ? "Release to let go" :
            grappleTarget is { } target ?
                $"Hold · Pull {target.distance:0} m" +
                (QuantumGrappleUnlocked ? "   H · Blink" : "") :
                "Hold click on a wall or ceiling");

        internal void SetGrappleEquipped(bool equipped)
        {
            if (equipped && !progression.GrappleBuilt)
                return;
            if (equipped)
            {
                HolsterOtherPrototypes(PrototypeRecipe.Grapple);
                if (grapple == null)
                    BuildGrapple();
            }
            else
            {
                wireTargets.Clear();
                wireRig?.Hide();
                player.ReleaseGrapple();
                connectedAnchor = null;
                grappleTarget = null;
                if (grapple == null)
                    return;
                cable.enabled = false;
            }
            grapple.SetActive(equipped);
        }

        private void UpdateGrapple()
        {
            if (!GrappleEquipped)
                return;
            grappleTarget = player.Pulling ? null : FindGrappleAnchor();
            if (Input.GetKeyDown(KeyCode.G) && UseGrapple()) player.HoldGrappleWithKey(true);
            if (Input.GetKeyDown(KeyCode.H))
                TryQuantumGrapple();
            if (!player.Pulling) connectedAnchor = null;
            cable.enabled = player.Pulling && connectedAnchor != null;
            if (cable.enabled)
            {
                cable.SetPosition(0, grappleSpool.position);
                cable.SetPosition(1, connectedAnchor.Value);
            }
        }

        internal bool UseGrapple()
        {
            if (!GrappleEquipped || IsPaused)
                return false;
            if (player.Pulling) return false;
            if (FindGrappleAnchor() is not { } anchor || !player.StartGrapple(player.GrappleLanding(anchor)))
                return false;
            player.HoldGrappleWithKey(false);
            connectedAnchor = anchor.point;
            return true;
        }

        internal bool TryQuantumGrapple()
        {
            if (!GrappleEquipped || IsPaused || !QuantumGrappleUnlocked || Time.time < nextQuantumBlink)
                return false;
            if (FindGrappleAnchor() is not { } anchor || !player.BlinkToGrapple(player.GrappleLanding(anchor)))
                return false;

            nextQuantumBlink = Time.time + 1.4f;
            return true;
        }

        private RaycastHit? FindGrappleAnchor()
        {
            var view = player.View.transform;
            if (!Physics.Raycast(view.position, view.forward, out var hit,
                Mathf.Infinity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return null;

            // Only the first solid surface counts. Exclude floors, people and moving objects.
            bool ceiling = hit.normal.y < -0.95f && hit.collider.TryGetComponent<MallGrappleAnchor>(out _);
            bool wall = Mathf.Abs(hit.normal.y) < 0.05f && hit.collider is BoxCollider && hit.rigidbody == null;
            return ceiling || wall ? hit : null;
        }

        private void BuildGrapple()
        {
            var handle = MallArt.Group(player.View.transform, "Equipped mall grapple", new(.14f,-.201f,.525f), -10f);
            handle.localScale = Vector3.one * .86f;
            handle.localRotation *= Quaternion.Euler(-5f,0,-6f);
            MallDevices.Grip(handle, art);
            grappleSpool = MallDevices.Grapple(handle, art);
            cable = handle.gameObject.AddComponent<LineRenderer>();
            cable.useWorldSpace = true;
            cable.positionCount = 2;
            cable.widthMultiplier = 0.018f;
            cable.sharedMaterial = art.Ink;
            cable.enabled = false;
            grapple = handle.gameObject;
        }
    }
}
