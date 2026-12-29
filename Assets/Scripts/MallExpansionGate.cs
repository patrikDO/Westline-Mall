using UnityEngine;

namespace Westline
{
    internal sealed class MallExpansionGate : MonoBehaviour
    {
        private GameObject closedDoor;
        private GameObject endWall;
        private Transform passageCeiling;
        private MallExpansionGate farEnd;
        private float clearance;
        private MallArchitecture.RetailRoof roof;
        private float Height => roof?.Raised == true ? MallArchitecture.RaisedCeilingHeight - 0.18f : clearance;
        private bool OpenAisle => IsLinked && Section != MallLayout.OfficeGrid && Destination != MallLayout.OfficeGrid;
        private TextMesh sign;
        private GameObject officePlaque;
        private GameObject eventPlaque;
        private TextMesh eventTitle;
        private TextMesh eventStatus;

        public Vector2Int Section { get; private set; }
        public Vector2Int Direction { get; private set; }
        public Vector2Int Destination => Section + Direction;
        public Transform VisitorPoint { get; private set; }
        internal Transform StaffArrival { get; private set; }
        public string DestinationLabel => Direction == Vector2Int.right ? "East" :
            Direction == Vector2Int.left ? "West" : Direction == Vector2Int.up ? "North" : "South";
        public bool LeadsToCourtyard => Destination == MallLayout.CourtyardGrid;
        public bool IsLinked { get; private set; }

        internal void Configure(Vector2Int section, Vector2Int direction, GameObject door, TextMesh header,
            Transform visitorPoint, Transform staffArrival, GameObject officeSign)
        {
            Section = section;
            Direction = direction;
            closedDoor = door;
            sign = header;
            VisitorPoint = visitorPoint;
            StaffArrival = staffArrival;
            officePlaque = officeSign;
        }

        internal void ConfigureEndWall(GameObject wall, float height, MallArchitecture.RetailRoof retailRoof)
        {
            endWall = wall;
            clearance = height;
            roof = retailRoof;
        }

        internal void JoinCeilings(Transform ceiling, MallExpansionGate neighbor)
        {
            passageCeiling = ceiling;
            farEnd = neighbor;
            RefreshCeiling();
        }

        internal void RefreshCeiling()
        {
            if (passageCeiling == null) return;
            float height = Mathf.Min(Height, farEnd.Height);
            // The slab also closes the step between wings of different heights.
            const float top = 9.3f;
            var size = passageCeiling.localScale;
            passageCeiling.localScale = new Vector3(size.x, top - height, size.z);
            passageCeiling.localPosition = Vector3.up * ((top + height) * 0.5f);
        }

        internal void MarkOfficeRoute(bool leadsToOffice) => officePlaque.SetActive(leadsToOffice);

        internal void ShowEventRoute(MallArt art, string title, string status)
        {
            if (title == null)
            {
                if (eventPlaque != null)
                    eventPlaque.SetActive(false);
                return;
            }

            if (eventPlaque == null)
            {
                var plaque = MallArt.Group(transform, "Event route plaque", new(0, Section == MallLayout.OfficeGrid ? 4.07f : 4.44f, -0.22f));
                if (OpenAisle)
                {
                    plaque.localPosition = new Vector3(0, 0.032f, -2.4f);
                    plaque.localRotation = Quaternion.Euler(90, 0, 0);
                    plaque.localScale = new Vector3(1.35f, 1.35f, 0.2f);
                }
                MallArt.Block(plaque, "Event plaque backing", Vector3.zero, new(4.60f, 0.54f, 0.16f), art.Ink);
                foreach (int side in new[] { -1, 1 })
                    MallArt.Block(plaque, "Event plaque trim", new(side * 2.21f, 0, -0.089f), new(0.055f, 0.43f, 0.02f), art.Mustard);
                eventTitle = art.Lettering(plaque, "", new(0, 0.092f, -0.096f), 0.052f, art.Cream.color);
                eventStatus = art.Lettering(plaque, "", new(0, -0.125f, -0.096f), 0.037f, art.Mustard.color);
                eventPlaque = plaque.gameObject;
            }

            eventTitle.text = title;
            eventStatus.text = status;
            eventPlaque.SetActive(true);
        }

        public void SetLink(string connectedSection)
        {
            IsLinked = connectedSection != null;
            closedDoor.SetActive(!IsLinked);
            if (endWall != null) endWall.SetActive(!OpenAisle);
            if (OpenAisle) return;
            sign.text = IsLinked ? $"TO  {connectedSection}" : "EXIT";
            sign.color = IsLinked ? new Color(1f, 0.95f, 0.83f) : new Color(0.66f, 1f, 0.78f);
            MallOffice.Fit(sign, Section == MallLayout.OfficeGrid ? 4.37f : 6.57f, 0.46f);
        }
    }
}
