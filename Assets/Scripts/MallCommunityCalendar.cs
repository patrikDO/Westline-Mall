using UnityEngine;
using static Westline.MallArt;

namespace Westline
{
    internal enum CommunityTheme { None, CardSwap, CoffeeMarket, CostumeParade, LanternShow, TechExpo }

    internal sealed class MallCommunityCalendar : MonoBehaviour
    {
        internal const int RelayCount = 3;
        private static readonly string[] RelayNames = { "west", "south", "east" };
        [SerializeField] private TextMesh detail;
        [SerializeField] private GameObject banner;
        [SerializeField] private Transform audience;
        [SerializeField] private Collider interaction;
        private Transform lanternDisplay;
        private Transform[] paperLanterns;
        private Transform westLanterns;
        private Transform eastLanterns;
        private readonly Collider[] relays = new Collider[RelayCount];
        private readonly Renderer[] relayLamps = new Renderer[RelayCount];
        private Material idleRelay;
        private Material tunedRelay;
        private GameObject cardDisplay;
        private GameObject coffeeDisplay;
        private MallPersonVisual marketHost;
        private Transform marketTable;

        internal Collider Target => interaction;
        internal Vector3 AudiencePosition => audience.position;
        internal Vector3 LanternPosition(bool east) => (east ? eastLanterns : westLanterns).position;
        internal string RelayName(int index) => RelayNames[index];
        internal Vector3 RelayPosition(int index) => relays[index].transform.position;
        internal Vector3? MarketDisplayPosition => marketHost.gameObject.activeSelf
            ? marketTable.position + Vector3.up * 0.92f : null;

        internal static MallCommunityCalendar Build(Transform courtyard, MallArt art)
        {
            var booth = Group(courtyard, "Courtyard events booth", new(-7.6f, 0, 8.6f));
            var calendar = booth.gameObject.AddComponent<MallCommunityCalendar>();
            Block(booth, "Kiosk pedestal", new(0, 0.47f, 0), new(2.12f, 0.94f, 0.80f), art.Teal, true);
            Block(booth, "Kiosk top", new(0, 0.99f, 0), new(2.29f, 0.12f, 0.96f), art.Wood);
            Block(booth, "Events board", new(0, 1.66f, 0), new(2.49f, 1.15f, 0.10f), art.Ink);
            art.Lettering(booth, "COURTYARD EVENTS", new(0, 1.96f, -0.059f), 0.035f, art.Mint.color);
            calendar.detail = art.Lettering(booth, "", new(0, 1.54f, -0.060f), 0.028f, art.Cream.color);
            var target = Group(booth, "Events calendar interaction", new(0, 1.66f, -0.10f));
            calendar.interaction = MallOffice.InteractionTarget(target, new(2.54f, 1.16f, 0.26f));
            calendar.audience = Group(booth, "Event audience", new(0.42f, 0, -1.71f));

            var flags = Group(booth, "Event pennants", new(0, 2.42f, 0.07f));
            Block(flags, "Pennant line", Vector3.zero, new(3.2f, 0.035f, 0.040f), art.Ink);
            for (int i = 0; i < 7; i++)
            {
                var flag = Group(flags, "Pennant", new(-1.38f + i * 0.46f, -0.13f, 0), i * 7f);
                Block(flag, "Flag fabric", Vector3.zero, new(0.27f, 0.26f, 0.035f), art.Packaging[i % art.Packaging.Length]);
            }
            calendar.banner = flags.gameObject;
            calendar.banner.SetActive(false);
            calendar.BuildLanternShow(courtyard, art);
            calendar.BuildRelays(courtyard, art);
            calendar.BuildMarketDisplay(courtyard, art);
            return calendar;
        }

        private void BuildMarketDisplay(Transform courtyard, MallArt art)
        {
            marketTable = Group(courtyard, "Market table", new(-9.24f, 0, 6.75f), -90f);
            Block(marketTable, "Wood tabletop", new(0, 0.9f, 0), new(2.0f, 0.13f, 0.81f), art.Wood, true);
            for (int side = -1; side <= 1; side += 2)
                Block(marketTable, "Table leg", new(0.78f * side, 0.41f, 0), new(0.12f, 0.83f, 0.61f), art.Teal, true);

            var cards = Group(marketTable, "Card swap display", Vector3.zero);
            Block(cards, "Card sorting mat", new(0, 0.972f, -0.1f), new(1.52f, 0.018f, 0.54f), art.Leaf);
            for (int i = 0; i < 3; i++)
            {
                float x = -0.52f + i * 0.51f;
                Block(cards, "Deck box", new(x, 1.01f, 0.11f), new(0.23f, 0.10f, 0.19f), art.Packaging[i]);
                var card = Block(cards, "Trade sample", new(x + 0.12f, 0.99f, -0.20f), new(0.105f, 0.012f, 0.16f), art.Cream);
                card.transform.localRotation = Quaternion.Euler(0, -15f + i * 17f, 0);
            }
            art.Lettering(cards, "CARD SWAP", new(0, 0.64f, -0.411f), 0.032f, art.Cream.color);
            Block(cards, "Table pennant", new(0, 0.69f, -0.386f), new(1.54f, 0.4f, 0.028f), art.Teal);
            art.BatchFixtures(cards);
            cardDisplay = cards.gameObject;
            cardDisplay.SetActive(false);

            var coffee = Group(marketTable, "Coffee market display", Vector3.zero);
            Block(coffee, "Sample tray", new(-0.42f, 0.99f, -0.06f), new(0.76f, 0.06f, 0.48f), art.Ink);
            for (int i = 0; i < 4; i++)
                Shape(PrimitiveType.Cylinder, coffee, "Coffee sample", new(-0.68f + i * 0.17f, 1.095f, -0.09f),
                    new(0.12f, 0.08f, 0.12f), art.Cream);
            Shape(PrimitiveType.Cylinder, coffee, "Coffee urn", new(0.45f, 1.2f, 0.07f),
                new(0.35f, 0.24f, 0.35f), art.Ink);
            Shape(PrimitiveType.Cylinder, coffee, "Copper urn lid", new(0.45f, 1.45f, 0.07f),
                new(0.38f, 0.021f, 0.38f), art.Mustard);
            art.Lettering(coffee, "COFFEE MARKET", new(0, 0.64f, -0.411f), 0.032f, art.Cream.color);
            Block(coffee, "Table pennant", new(0, 0.69f, -0.386f), new(1.54f, 0.4f, 0.028f), art.Coral);
            art.BatchFixtures(coffee);
            coffeeDisplay = coffee.gameObject;
            coffeeDisplay.SetActive(false);

            var host = Group(marketTable, "Market host", new(0, 0, 0.78f), 180f);
            marketHost = MallPeople.Build(host, art, false);
            marketHost.Dress(12, art.Teal, art.Skin[1]);
            host.gameObject.SetActive(false);
        }

        private void BuildRelays(Transform courtyard, MallArt art)
        {
            idleRelay = art.Mustard;
            tunedRelay = art.Lamp;
            var positions = new[] { new Vector3(-8.1f, 0, -0.85f), new Vector3(0, 0, -8.2f), new Vector3(8.1f, 0, -0.85f) };
            for (int i = 0; i < RelayCount; i++)
            {
                var stand = Group(courtyard, $"Lantern relay {RelayNames[i]}", positions[i]);
                Block(stand, "Relay base", new(0, 0.06f, 0), new(0.64f, 0.12f, 0.64f), art.Ink);
                Block(stand, "Relay stand", new(0, 0.52f, 0), new(0.19f, 0.9f, 0.19f), art.Teal);
                var lens = Group(stand, "Lantern sensor", new(0, 1.16f, 0));
                Block(lens, "Sensor housing", Vector3.zero, new(0.48f, 0.43f, 0.38f), art.Ink);
                relayLamps[i] = Block(lens, "Sensor lamp", new(0, 0.075f, -0.20f), new(0.32f, 0.20f, 0.035f),
                    idleRelay).GetComponent<Renderer>();
                art.Lettering(lens, RelayNames[i].ToUpperInvariant(), new(0, -0.075f, -0.207f), 0.022f, art.Cream.color);
                relays[i] = MallOffice.InteractionTarget(lens, new(0.63f, 0.54f, 0.56f));
                stand.gameObject.SetActive(false);
            }
        }

        internal int RelayAt(Collider target)
        {
            for (int i = 0; i < RelayCount; i++)
                if (relays[i] == target)
                    return i;
            return -1;
        }

        internal void ShowRelayProgress(bool visible, int tuned)
        {
            for (int i = 0; i < RelayCount; i++)
            {
                relays[i].transform.parent.gameObject.SetActive(visible);
                relayLamps[i].sharedMaterial = i < tuned ? tunedRelay : idleRelay;
            }
        }

        private void BuildLanternShow(Transform courtyard, MallArt art)
        {
            westLanterns = Group(courtyard, "West lantern gathering", new(-10.1f, 0, 3.7f));
            eastLanterns = Group(courtyard, "East lantern gathering", new(10.1f, 0, 3.7f));
            lanternDisplay = Group(courtyard, "Floating courtyard lanterns", Vector3.zero);
            paperLanterns = new Transform[7];
            for (int i = 0; i < paperLanterns.Length; i++)
            {
                var lantern = Group(lanternDisplay, "Floating paper lantern", Vector3.zero);
                lantern.localScale = Vector3.one * (1.5f + (i % 3) * 0.31f);
                MallFixtures.BuildPaperLantern(lantern, art, i % 2 == 0 ? art.Lamp : art.Packaging[4]);
                paperLanterns[i] = lantern;
            }
            var glow = Group(lanternDisplay, "Lantern glow", new(0, 2f, 0)).gameObject.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.range = 5.4f;
            glow.intensity = 0.41f;
            glow.color = new Color(1f, 0.75f, 0.50f);
            lanternDisplay.gameObject.SetActive(false);
        }

        internal void Write(string label, bool active, CommunityTheme openTheme, bool east)
        {
            detail.text = label;
            banner.SetActive(active);
            lanternDisplay.position = LanternPosition(east);
            lanternDisplay.gameObject.SetActive(openTheme == CommunityTheme.LanternShow);
            if (lanternDisplay.gameObject.activeSelf)
                AnimateLanterns();
            cardDisplay.SetActive(openTheme == CommunityTheme.CardSwap);
            coffeeDisplay.SetActive(openTheme == CommunityTheme.CoffeeMarket);
            marketHost.gameObject.SetActive(cardDisplay.activeSelf || coffeeDisplay.activeSelf);
        }

        private void Update()
        {
            if (lanternDisplay.gameObject.activeSelf)
                AnimateLanterns();
            if (marketHost.gameObject.activeSelf)
                marketHost.Walk(0, Time.deltaTime);
        }

        private void AnimateLanterns()
        {
            for (int i = 0; i < paperLanterns.Length; i++)
            {
                float angle = Time.time * 0.58f + i * (Mathf.PI * 2f / paperLanterns.Length);
                float radius = 1.55f + (i % 3) * 0.43f;
                paperLanterns[i].localPosition = new Vector3(Mathf.Cos(angle) * radius,
                    2.78f + (i % 3) * 0.37f + Mathf.Sin(angle * 2f) * 0.29f, Mathf.Sin(angle) * radius);
                paperLanterns[i].localRotation = Quaternion.Euler(0f, angle * Mathf.Rad2Deg, 4f * Mathf.Sin(angle));
            }
        }
    }
}
