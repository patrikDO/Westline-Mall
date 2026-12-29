using UnityEngine;

namespace Westline
{
    internal sealed class MallFixtureBatch : MonoBehaviour
    {
        private Mesh mesh;

        internal void Own(Mesh ownedMesh) => mesh = ownedMesh;

        private void OnDestroy()
        {
            if (mesh != null)
                Destroy(mesh);
        }
    }
}
