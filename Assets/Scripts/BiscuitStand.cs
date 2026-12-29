using UnityEngine;

namespace Westline
{
    // Bound to the display in a pet shop. The real dog travels independently.
    internal sealed class BiscuitStand : MonoBehaviour
    {
        [SerializeField] internal Transform Model;
        [SerializeField] internal Transform ChewToy;
        [SerializeField] internal TextMesh Plate;

        internal void SetAdopted(bool adopted)
        {
            if (Model.gameObject.activeSelf!=adopted) return;
            Model.gameObject.SetActive(!adopted);
            ChewToy.gameObject.SetActive(adopted);
            Plate.text=adopted ? "ADOPTED" : "BISCUIT";
            MallOffice.Fit(Plate,.97f,.151f);
        }
    }
}
