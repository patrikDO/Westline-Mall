using UnityEngine;
using static Westline.MallArt;

namespace Westline
{
    internal sealed class MallOffice : MonoBehaviour
    {
        private const float TaskLightIntensity = 0.35f;
        [SerializeField] private TextMesh ledger;
        [SerializeField] private TextMesh leaseRate;
        [SerializeField] private TextMesh hours;
        [SerializeField] private TextMesh demandDay;
        [SerializeField] private TextMesh directory;
        [SerializeField] private TextMesh ownerReports;
        [SerializeField] private TextMesh[] demandNumbers;
        [SerializeField] private Renderer[] demandBars;
        [SerializeField] private Material filledDemand;
        [SerializeField] private Material emptyDemand;
        [SerializeField] private Material surgeDemand;
        [SerializeField] private Renderer hoursPanel;
        [SerializeField] private Transform switchToggle;
        [SerializeField] private Material openColor;
        [SerializeField] private Material closedColor;
        internal const int OfferCapacity = 3;
        private readonly Transform[] meetingSpots = new Transform[OfferCapacity];
        [SerializeField] private Transform[] settlementSpots;
        [SerializeField] private Collider computerTarget;
        [SerializeField] private Collider switchTarget;
        private Light taskLight;
        private GameObject collections;
        internal void SetCollections(bool open) => collections.SetActive(open);

        public Transform MeetingSpot => meetingSpots[0];
        internal Transform OfferSpot(int place) => meetingSpots[place];
        public Collider ComputerTarget => computerTarget;
        internal Collider LedgerTarget { get; private set; }
        internal Collider DirectoryTarget { get; private set; }
        internal Collider OwnerReportsTarget { get; private set; }
        public Collider SwitchTarget => switchTarget;
        internal Vector3 SwitchApproach { get; private set; }
        internal MallOfficeAnnex Annex { get; private set; }
        public MallProgressionOffice ProgressionStations { get; private set; }
        public int SettlementCapacity => settlementSpots.Length;

        public Transform SettlementSpot(int index) => settlementSpots[index];
        public void WriteLedger(string text)
        {
            ledger.text = text;
            Fit(ledger, 2.6f, 1.03f);
        }

        internal static void Fit(TextMesh label, float width, float height)
        {
            Vector3 size = label.GetComponent<MeshRenderer>().localBounds.size;
            float scale = Mathf.Min(1f, width / Mathf.Max(0.001f, size.x), height / Mathf.Max(0.001f, size.y));
            label.transform.localScale = Vector3.one * scale;
        }
        public void WriteRate(int share, bool paused)
        {
            leaseRate.text = $"{(paused ? "OFFERS PAUSED" : "LEASE RATE")}\n{share}%";
            Fit(leaseRate, 0.58f, 0.33f);
        }

        internal void WriteDirectory(string content)
        {
            directory.text = content;
            Fit(directory, 1.36f, 0.44f);
        }
        internal void WriteOwnerReports(int reports)
        {
            OwnerReportsTarget.gameObject.SetActive(reports > 0);
            ownerReports.text = reports == 1 ? "1 open report" : $"{reports} open reports";
        }
        internal void SetTaskLighting(float power)
        {
            taskLight.intensity = TaskLightIntensity * power;
            Annex?.SetLighting(power);
        }

        public void WriteDemand(int day, MallDemand market)
        {
            demandDay.text = $"DAY {day}";
            for (int row = 0; row < MallDemand.Labels.Length; row++)
            {
                int demand = market.EffectiveScore(row);
                demandNumbers[row].text = demand > 5 ? $"{demand}/10" : $"{demand}/5";
                demandNumbers[row].color = demand > 5 ? surgeDemand.color : filledDemand.color;
                for (int bar = 0; bar < 5; bar++)
                    demandBars[row * 5 + bar].sharedMaterial = demand > 5 ? surgeDemand :
                        bar < demand ? filledDemand : emptyDemand;
            }
        }

        public void SetOpen(bool open)
        {
            hours.text = open ? "OPEN" : "CLOSED";
            hoursPanel.sharedMaterial = open ? openColor : closedColor;
            switchToggle.localRotation = Quaternion.Euler(open ? -27f : 27f, 0, 0);
        }

        public void SetForeclosed()
        {
            SetOpen(false);
            hours.text = "FORECLOSED";
            hours.characterSize = 0.044f;
        }

        public static MallOffice Build(Transform mall, MallArt art)
        {
            var office = Group(mall, "Owner's office", new(-8f, 0, 7.7f));
            var layout = office.gameObject.AddComponent<MallOffice>();
            // Face the entrance, leaving the switch, front doorway and collections lane clear.
            for (int i = 0; i < OfferCapacity; i++)
            {
                var position = new Vector3(1.67f + i * 1.23f, 0, -3.12f - i * 0.12f);
                layout.meetingSpots[i] = Group(office, "Tenant meeting spot", position, 200f + 13f * i);
                Block(office, "Leasing mat", position + Vector3.up * 0.037f, new(1.12f, 0.017f, 1.02f), art.Navy);
                Block(office, "Leasing mat edge", position + new Vector3(0,0.05f,-0.38f), new(1.04f,0.009f,0.036f), art.Bronze);
            }
            // Twelve places for a full starter block. A U-turn keeps the doorway,
            // owner's desk, checklist and the return lane open.
            var spots = layout.settlementSpots = new Transform[12];
            for (int i = 0; i < spots.Length; i++)
            {
                var point = i < 5 ? new Vector3(-0.33f, 0, -1.41f + 1.25f * i) :
                    i < 8 ? new Vector3(-0.33f + (i - 4) * 1.21f, 0, 3.59f) :
                    new Vector3(3.30f, 0, 3.59f - (i - 7) * 1.25f);
                spots[i] = Group(office, $"Payout position {i+1}", point, i < 5 ? 180 : i < 8 ? -90 : 0);
            }
            var station = Group(office, "Collections lane", new(-0.33f, 0, -1.41f));
            layout.collections = station.gameObject;
            Block(station, "Payment mat", new(0, 0.043f, -0.39f), new(1.40f, 0.018f, 1.65f), art.Navy);
            Block(station, "Queue line", new(0, 0.058f, -0.71f), new(1.36f, 0.01f, 0.054f), art.Bronze);
            art.Lettering(station, "COLLECT", new(0, 0.068f, -0.96f), 0.036f, art.Cream.color)
                .transform.localRotation = Quaternion.Euler(90, 0, 0);
            for (int i = 1; i < spots.Length; i++)
                Block(station, "Line marker", station.InverseTransformPoint(spots[i].position) + Vector3.up * 0.042f,
                    new(0.30f, 0.012f, 0.30f), art.Bronze).transform.localRotation = Quaternion.Euler(0, 45, 0);
            art.BatchFixtures(station);
            layout.SetCollections(false);
            Block(office, "Parquet", new(0, 0.014f, 0), new(10.7f, 0.024f, 11.0f), art.Walnut);
            Block(office, "Rug binding", new(-2.46f, 0.032f, -2.5f), new(4.16f, 0.015f, 3.42f), art.Bronze);
            Block(office, "Desk rug", new(-2.46f, 0.039f, -2.5f), new(4.04f, 0.016f, 3.30f), art.Wool);
            Block(office, "Back wall", new(0, 2.24f, 5.49f), new(10.92f, 4.48f, 0.2f), art.Stone, true);
            Block(office, "Back trim", new(0, 0.54f, 5.37f), new(10.8f, 1.08f, 0.07f), art.Navy);
            Block(office, "Picture rail", new(0, 1.08f, 5.35f), new(10.8f, 0.04f, 0.1f), art.Bronze);
            for (int side = -1; side <= 1; side += 2)
            {
                Block(office, "Side wall", new(side * 5.45f, 2.24f, 0), new(0.19f, 4.48f, 11.06f), art.Stone, true);
                Block(office, "Paneling", new(side * 5.34f, 0.54f, 0), new(0.05f, 1.08f, 10.9f), art.Navy);
                Block(office, "Rail", new(side * 5.32f, 1.08f, 0), new(0.09f, 0.04f, 10.9f), art.Bronze);
                Block(office, "Glazed partition", new(side * 3.48f, 2.22f, -5.49f), new(3.94f, 4.44f, 0.08f), art.Window, true);
                for (int j = 0; j < 3; j++)
                    Block(office, "Mullion", new(side * (1.53f + j * 1.946f), 2.22f, -5.49f), new(0.1f, 4.44f, 0.16f), art.Navy);
                for (int j = 0; j < 2; j++)
                    Block(office, "Privacy film", new(side * 3.48f, 1.1f + j * 0.14f, -5.49f),
                        new(3.85f, j == 0 ? 0.15f : 0.047f, 0.09f), art.Frost);
                Block(office, "Kick plate", new(side * 3.48f, 0.105f, -5.49f), new(3.93f, 0.21f, 0.17f), art.Navy);
                Block(office, "Jamb", new(side * 1.53f, 1.45f, -5.49f), new(0.16f, 2.9f, 0.25f), art.Walnut, true);
            }
            Block(office, "Transom", new(0, 3.64f, -5.49f), new(3.05f, 1.58f, 0.09f), art.Window, true);
            Block(office, "Cross rail", new(0, 2.94f, -5.49f), new(10.9f, 0.1f, 0.19f), art.Navy);
            Block(office, "Office plaque", new(0, 2.9f, -5.54f), new(3.21f, 0.46f, 0.22f), art.Walnut, true);
            art.Lettering(office, "OWNER'S OFFICE", new(0, 2.9f, -5.661f), 0.049f, art.Cream.color);
            layout.taskLight = Group(office, "Office task light", new(0, 3.88f, 0.4f)).gameObject.AddComponent<Light>();
            layout.taskLight.type = LightType.Point;
            layout.taskLight.color = new Color(1f, 0.94f, 0.84f);
            layout.taskLight.range = 8.2f;

            var desk = Group(office, "Manager's desk", new(-2.6f, 0, -2.21f));
            Block(desk, "Desk top", new(0, 0.81f, 0), new(2.2f, 0.13f, 0.92f), art.Walnut, true);
            Block(desk, "Drawer unit", new(-0.72f, 0.38f, 0), new(0.52f, 0.75f, 0.78f), art.Navy, true);
            Block(desk, "Leg", new(0.83f, 0.38f, 0), new(0.12f, 0.76f, 0.76f), art.Ink, true);
            for (int row = 1; row <= 3; row++)
                Block(desk, "Drawer handle", new(-0.72f, 0.19f * row, -0.41f), new(0.23f, 0.041f, 0.05f), art.Cream);

            Block(desk, "Monitor stand", new(-0.36f, 0.99f, -0.17f), new(0.28f, 0.27f, 0.21f), art.Ink);
            var computer = Group(desk, "Leasing computer", new(-0.36f, 1.24f, -0.17f));
            Block(computer, "Monitor housing", Vector3.zero, new(0.68f, 0.43f, 0.12f), art.Ink);
            Block(computer, "Monitor glass", new(0, 0, 0.067f), new(0.61f, 0.36f, 0.01f), art.Teal);
            art.Lettering(computer, "LEASING", new(0, 0, -0.067f), 0.022f, art.Mint.color);
            layout.leaseRate = art.Lettering(computer, "", new(0, 0, 0.074f), 0.018f, art.Mint.color);
            layout.leaseRate.transform.localRotation = Quaternion.Euler(0, 180, 0);
            layout.computerTarget = InteractionTarget(computer, new(0.83f, 0.58f, 0.28f));
            Block(desk, "Keyboard", new(-0.36f, 0.895f, 0.19f), new(0.52f, 0.038f, 0.19f), art.Ink);
            var reports = Group(office, "Owner's reports", new(5.23f, 1.75f, -2.25f), 90f);
            Block(reports, "Report holder", Vector3.zero, new(2.26f, 1.02f, 0.12f), art.Walnut);
            Block(reports, "Paper report card", new(0, 0, -0.063f), new(2.08f, 0.87f, 0.012f), art.Cream);
            Block(reports, "Clip", new(0, 0.44f, -0.09f), new(0.47f, 0.14f, 0.06f), art.Ink);
            art.Lettering(reports, "OWNER'S REPORTS", new(0, 0.137f, -0.076f), 0.034f, art.Teal.color);
            layout.ownerReports = art.Lettering(reports, "", new(0, -0.15f, -0.076f), 0.031f, art.Ink.color);
            layout.OwnerReportsTarget = InteractionTarget(reports, new(2.29f, 1.06f, 0.22f));
            layout.WriteOwnerReports(0);

            var files = Group(office, "Manager's files", new(-3.83f, 0, 4.91f));
            MallOfficeAnnex.FileShelf(files, Vector3.zero, art, art.Coral);
            art.BatchFixtures(files);
            var plant = Group(office, "Office palm", new(4.22f, 0, 4.31f));
            Shape(PrimitiveType.Cylinder, plant, "Ceramic pot", new(0, 0.32f, 0), new(0.62f, 0.32f, 0.62f), art.Stone);
            Shape(PrimitiveType.Cylinder, plant, "Pot rim", new(0, 0.62f, 0), new(0.63f, 0.024f, 0.63f), art.Bronze);
            for (int i = 0; i < 11; i++)
            {
                var stalk = Group(plant, "Stem", new(0, 0.6f, 0), i * 137.5f);
                float h = 0.88f - i * 0.035f;
                Shape(PrimitiveType.Sphere, stalk, "Frond", new(0, h, i * 0.039f),
                    new(0.23f, h * 2.16f, 0.11f), i % 3 == 0 ? art.Mint : art.Leaf)
                    .transform.localRotation = Quaternion.Euler(i * 4.9f, 0, 0);
            }
            art.BatchFixtures(plant);
            Block(desk, "Notebook", new(0.61f, 0.90f, 0.01f), new(0.45f, 0.034f, 0.31f), art.Cream);
            Block(desk, "Pencil", new(0.74f, 0.93f, 0.02f), new(0.021f, 0.024f, 0.20f), art.Mustard);

            var chair = Group(office, "Desk chair", new(-2.59f, 0, -1.26f));
            Block(chair, "Chair seat", new(0, 0.49f, 0), new(0.64f, 0.13f, 0.56f), art.Coral, true);
            Block(chair, "Chair back", new(0, 0.8f, 0.26f), new(0.61f, 0.62f, 0.12f), art.Coral, true);
            Shape(PrimitiveType.Cylinder, chair, "Chair stem", new(0, 0.23f, 0), new(0.12f, 0.22f, 0.12f), art.Ink);
            Block(chair, "Chair base", new(0, 0.06f, 0), new(0.58f, 0.09f, 0.55f), art.Ink);

            var board = Group(office, "Wall ledger", new(-5.23f, 1.86f, -2.25f), -90f);
            Block(board, "Ledger frame", Vector3.zero, new(2.96f, 1.71f, 0.08f), art.Ink);
            Block(board, "Ledger surface", new(0, 0, -0.044f), new(2.84f, 1.59f, 0.025f), art.Cream);
            art.Lettering(board, "MALL LEDGER", new(0, 0.54f, -0.064f), 0.041f, art.Ink.color);
            Block(board, "Ledger rule", new(0, 0.31f, -0.066f), new(2.45f, 0.02f, 0.01f), art.Teal);
            layout.ledger = art.Lettering(board, "", new(-1.23f, -0.25f, -0.067f), 0.030f, art.Ink.color, TextAnchor.MiddleLeft);
            layout.LedgerTarget = InteractionTarget(board, new(2.98f, 1.75f, 0.16f));

            layout.openColor = art.Teal;
            layout.closedColor = art.Coral;
            layout.hoursPanel = Block(board, "Mall hours sign", new(0, 1.13f, -0.06f), new(1.68f, 0.45f, 0.09f), art.Coral)
                .GetComponent<Renderer>();
            layout.hours = art.Lettering(board, "CLOSED", new(0, 1.13f, -0.113f), 0.056f, art.Ink.color);

            var daySwitch = Group(office, "Mall light switch", new(3.64f, 1.39f, -5.33f), 180f);
            layout.SwitchApproach = office.TransformPoint(new Vector3(3.64f, 0, -4.30f));
            Block(daySwitch, "Switch plate", Vector3.zero, new(0.29f, 0.43f, 0.086f), art.Cream);
            layout.switchToggle = Block(daySwitch, "Switch lever", new(0, 0, -0.073f), new(0.08f, 0.17f, 0.104f), art.Ink).transform;
            Block(daySwitch, "Switch label", new(0, 0.31f, -0.015f), new(0.55f, 0.155f, 0.046f), art.Ink);
            art.Lettering(daySwitch, "MALL LIGHTS", new(0, 0.31f, -0.044f), 0.016f, art.Cream.color);
            layout.switchTarget = InteractionTarget(daySwitch, new(0.52f, 0.67f, 0.28f));
            var directory = Group(office, "Shop directory", new(2.5f, 1.75f, -5.30f), 180f);
            Block(directory, "Directory frame", Vector3.zero, new(1.54f, 0.91f, 0.11f), art.Ink);
            Block(directory, "Directory screen", new(0, 0, -0.06f), new(1.42f, 0.78f, 0.023f), art.Teal);
            art.Lettering(directory, "SHOP DIRECTORY", new(0, 0.244f, -0.078f), 0.022f, art.Mint.color);
            layout.directory = art.Lettering(directory, "0 leased shops", new(0, -0.102f, -0.079f), 0.022f, art.Cream.color);
            layout.DirectoryTarget = InteractionTarget(directory, new(1.59f, 0.96f, 0.23f));
            layout.Annex = new MallOfficeAnnex(mall, layout, art);
            layout.ProgressionStations = MallProgressionOffice.Build(office, layout.Annex, art);
            layout.SetTaskLighting(1f);
            layout.SetOpen(false);
            return layout;
        }

        internal GameObject BuildDemandBoard(Transform office, MallArt art)
        {
            var board = Group(office, "Customer demand whiteboard", new(3.48f, 1.77f, 3.78f), 90f);
            Block(board, "Whiteboard frame", Vector3.zero, new(5.2f, 2.56f, 0.12f), art.Ink);
            Block(board, "Whiteboard surface", new(0, 0, -0.068f), new(5.05f, 2.41f, 0.035f), art.Cream);
            art.Lettering(board, "CUSTOMER DEMAND", new(-2.31f, 0.88f, -0.093f), 0.055f, art.Ink.color, TextAnchor.MiddleLeft);
            demandDay = art.Lettering(board, "", new(2.03f, 0.88f, -0.093f), 0.034f, art.Teal.color);
            Block(board, "Heading rule", new(0, 0.65f, -0.103f), new(4.65f, 0.024f, 0.019f), art.Teal);

            filledDemand = art.Teal;
            emptyDemand = art.Plaster;
            surgeDemand = art.Mustard;
            int rows = MallDemand.Labels.Length;
            demandNumbers = new TextMesh[rows];
            demandBars = new Renderer[rows * 5];
            const float firstRow = 0.48f;
            const float lastRow = -0.99f;
            float rowSpacing = (firstRow - lastRow) / Mathf.Max(1, rows - 1);
            float barHeight = Mathf.Min(rowSpacing * 0.78f, 0.125f);
            float labelSize = Mathf.Min(rowSpacing * 0.175f, 0.034f);
            for (int row = 0; row < rows; row++)
            {
                float y = firstRow - row * rowSpacing;
                art.Lettering(board, MallDemand.Labels[row], new(-2.31f, y, -0.093f), labelSize, art.Ink.color, TextAnchor.MiddleLeft);
                demandNumbers[row] = art.Lettering(board, "", new(2.03f, y, -0.093f), labelSize, art.Ink.color);
                for (int bar = 0; bar < 5; bar++)
                    demandBars[row * 5 + bar] = Block(board, "Demand bar", new(0.03f + bar * 0.365f, y, -0.107f),
                        new(0.3f, barHeight, 0.017f), emptyDemand).GetComponent<Renderer>();
            }
            return board.gameObject;
        }

        internal static BoxCollider InteractionTarget(Transform target, Vector3 size)
        {
            target.gameObject.layer = 2;
            var collider = target.gameObject.AddComponent<BoxCollider>();
            collider.isTrigger = true;
            collider.size = size;
            return collider;
        }
    }
}
