using UnityEngine;

namespace Westline
{
    internal sealed class MallGrappleAnchor : MonoBehaviour
    {
        // Physically solid roof surfaces are excluded from the floor-only navigation bake (layer 0).
        internal const int CeilingLayer = 8;
        internal const float Headroom = 1.94f;
    }
}
