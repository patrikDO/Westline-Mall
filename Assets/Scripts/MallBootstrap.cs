using UnityEngine;
using UnityEngine.Rendering;
using static Westline.MallArt;

namespace Westline
{
    [DisallowMultipleComponent]
    public sealed class MallBootstrap : MonoBehaviour
    {
        internal const int DefaultFrameTarget = 120;
        [SerializeField] private Material materialSource = null;
        [SerializeField] private Shader worldTextShader = null;

        private MallArt art;
        private float previousShadowDistance;
        private int previousVSync;
        private int previousFrameTarget;

        private void Awake()
        {
            previousFrameTarget = Application.targetFrameRate;
            previousVSync = QualitySettings.vSyncCount;
            Application.targetFrameRate = DefaultFrameTarget;
            previousShadowDistance = QualitySettings.shadowDistance;
            QualitySettings.shadowDistance = Mathf.Min(previousShadowDistance, 29f);
            art = new MallArt(materialSource != null ? materialSource.shader : Shader.Find("Standard"), worldTextShader);

            // Configure every component before Unity calls Awake on the assembled scene.
            var root = Group(transform, "Westline Mall", Vector3.zero);
            root.gameObject.SetActive(false);
            var geometry = Group(root, "Mall architecture", Vector3.zero);
            var layout = new MallLayout(geometry, art);
            var office = MallOffice.Build(layout.OfficeRoot, art);
            var keyLight = AddLighting(root);

            var templates = Group(root, "Runtime templates", Vector3.zero);
            templates.gameObject.SetActive(false);
            var tenantGroup = Group(root, "Tenants", Vector3.zero);
            var customer = MallFixtures.BuildCustomer(templates, art);
            var tenants = new[]
            {
                MallFixtures.BuildTenant(tenantGroup, art, "Morgan Vale", MallFixtures.BuildShop(templates, art, ShopKind.Cards), 35, 0),
                MallFixtures.BuildTenant(tenantGroup, art, "Jules Park", MallFixtures.BuildShop(templates, art, ShopKind.Pantry), 30, 1),
                MallFixtures.BuildTenant(tenantGroup, art, "Inez Flores", MallFixtures.BuildShop(templates, art, ShopKind.Jeweler), 35, 4),
                MallFixtures.BuildTenant(tenantGroup, art, "Leah Bell", MallFixtures.BuildShop(templates, art, ShopKind.HomeGoods), 40, 5),
                MallFixtures.BuildTenant(tenantGroup, art, "Parker Quinn", MallFixtures.BuildShop(templates, art, ShopKind.Accounting), 40, 6),
                MallFixtures.BuildTenant(tenantGroup, art, "Samira Chen", MallFixtures.BuildShop(templates, art, ShopKind.Electronics), 45, 2),
                MallFixtures.BuildTenant(tenantGroup, art, "Ellis Reed", MallFixtures.BuildShop(templates, art, ShopKind.Cafe), 40, 3),
                MallFixtures.BuildTenant(tenantGroup, art, "Rowan Diaz", MallFixtures.BuildShop(templates, art, ShopKind.Components), 45, 7),
                MallFixtures.BuildTenant(tenantGroup, art, "Devin Brooks", MallFixtures.BuildShop(templates, art, ShopKind.Marketing), 40, 8),
                MallFixtures.BuildTenant(tenantGroup, art, "Ari Stone", MallFixtures.BuildShop(templates, art, ShopKind.Security), 40, 9),
                MallFixtures.BuildTenant(tenantGroup, art, "Micah Lane", MallFixtures.BuildShop(templates, art, ShopKind.Hardware), 40, 10),
                MallFixtures.BuildTenant(tenantGroup, art, "Sage Moreno", MallFixtures.BuildShop(templates, art, ShopKind.Leasing), 45, 11),
                MallFixtures.BuildTenant(tenantGroup, art, "Ellis Shaw", MallFixtures.BuildShop(templates, art, ShopKind.LiftEquipment), 45, 12),
                MallFixtures.BuildTenant(tenantGroup, art, "Pia Voss", MallFixtures.BuildShop(templates, art, ShopKind.Robotics), 45, 13),
                MallFixtures.BuildTenant(tenantGroup, art, "River Chen", MallFixtures.BuildShop(templates, art, ShopKind.JuiceKiosk), 35, 14),
                MallFixtures.BuildTenant(tenantGroup, art, "Alex Rios", MallFixtures.BuildShop(templates, art, ShopKind.Warehouse), 40, 15),
                MallFixtures.BuildTenant(tenantGroup, art, "Arielle Cho", MallFixtures.BuildShop(templates, art, ShopKind.Investigations), 40, 16),
                MallFixtures.BuildTenant(tenantGroup, art, "River Yu", MallFixtures.BuildShop(templates, art, ShopKind.ResearchLab), 45, 17),
                MallFixtures.BuildTenant(tenantGroup, art, "Tomas Green", MallFixtures.BuildShop(templates, art, ShopKind.Tabletop), 35, 18),
                MallFixtures.BuildTenant(tenantGroup, art, "Juniper Reed", MallFixtures.BuildShop(templates, art, ShopKind.RoleplayClub), 40, 19),
                MallFixtures.BuildTenant(tenantGroup, art, "Marin Sol", MallFixtures.BuildShop(templates, art, ShopKind.LanternAtelier), 40, 20),
                MallFixtures.BuildTenant(tenantGroup, art, "Noa Silva", MallFixtures.BuildShop(templates, art, ShopKind.Apparel), 40, 21),
                MallFixtures.BuildTenant(tenantGroup, art, "Sasha Finch", MallFixtures.BuildShop(templates, art, ShopKind.ShoeKiosk), 35, 22),
                MallFixtures.BuildTenant(tenantGroup, art, "Marlo Fields", MallFixtures.BuildShop(templates, art, ShopKind.Deli), 35, 23),
                MallFixtures.BuildTenant(tenantGroup, art, "Kit Arroyo", MallFixtures.BuildShop(templates, art, ShopKind.Arcade), 35, 24),
                MallFixtures.BuildTenant(tenantGroup, art, "Jo Rivera", MallFixtures.BuildShop(templates, art, ShopKind.Department), 40, 25),
                MallFixtures.BuildTenant(tenantGroup, art, "Kai Grant", MallFixtures.BuildShop(templates, art, ShopKind.Superstore), 40, 26),
                MallFixtures.BuildTenant(tenantGroup, art, "Alex Park", MallFixtures.BuildShop(templates, art, ShopKind.Pharmacy), 35, 27),
                MallFixtures.BuildTenant(tenantGroup, art, "Sage Hunt", MallFixtures.BuildShop(templates, art, ShopKind.Outfitter), 40, 28),
                MallFixtures.BuildTenant(tenantGroup, art, "Gia Romano", MallFixtures.BuildShop(templates, art, ShopKind.Pizza), 40, 29),
                MallFixtures.BuildTenant(tenantGroup, art, "Jun Ueda", MallFixtures.BuildShop(templates, art, ShopKind.Noodles), 40, 30),
                MallFixtures.BuildTenant(tenantGroup, art, "Jules Bell", MallFixtures.BuildShop(templates, art, ShopKind.Gelato), 40, 31),
                MallFixtures.BuildTenant(tenantGroup, art, "Nico Finch", MallFixtures.BuildShop(templates, art, ShopKind.Collectibles), 40, 32),
                MallFixtures.BuildTenant(tenantGroup, art, "Penny Miles", MallFixtures.BuildShop(templates, art, ShopKind.Courier), 40, 33),
                MallFixtures.BuildTenant(tenantGroup, art, "Bea Sharp", MallFixtures.BuildShop(templates, art, ShopKind.Records), 35, 34),
                MallFixtures.BuildTenant(tenantGroup, art, "Dot Barker", MallFixtures.BuildShop(templates, art, ShopKind.Pets), 35, 35)
            };
            foreach (var tenant in tenants)
                tenant.Template.BatchShopFixtures(art);
            var player = BuildPlayer(root);

            var simulation = Group(root, "Mall simulation", Vector3.zero).gameObject;
            simulation.AddComponent<MallPrototype>().Configure(player, customer, layout, art, tenantGroup, tenants, office, keyLight);
            simulation.AddComponent<MallHud>();
            root.gameObject.SetActive(true);
        }

        private void OnDestroy()
        {
            Application.targetFrameRate = previousFrameTarget;
            QualitySettings.vSyncCount = previousVSync;
            QualitySettings.shadowDistance = previousShadowDistance;
            art?.Dispose();
        }

        private static FirstPersonController BuildPlayer(Transform root)
        {
            var player = Group(root, "Player", new(3.8f, 0.05f, -21.5f));
            player.gameObject.layer = 2;
            var capsule = player.gameObject.AddComponent<CharacterController>();
            capsule.height = 1.78f;
            capsule.radius = 0.31f;
            capsule.center = Vector3.up * (capsule.height * 0.5f);
            capsule.stepOffset = 0.22f;
            capsule.skinWidth = 0.032f;
            var avoidance = player.gameObject.AddComponent<UnityEngine.AI.NavMeshObstacle>();
            avoidance.shape = UnityEngine.AI.NavMeshObstacleShape.Capsule;
            avoidance.radius = capsule.radius;
            avoidance.height = capsule.height;
            avoidance.center = capsule.center;
            avoidance.carving = false;

            var eyes = Group(player, "First-person camera", new(0, 1.64f, 0));
            eyes.gameObject.tag = "MainCamera";
            var view = eyes.gameObject.AddComponent<Camera>();
            view.fieldOfView = 68f;
            view.nearClipPlane = 0.045f;
            view.farClipPlane = 90f;
            view.clearFlags = CameraClearFlags.SolidColor;
            view.backgroundColor = RenderSettings.fogColor;
            eyes.gameObject.AddComponent<AudioListener>();

            var controller = player.gameObject.AddComponent<FirstPersonController>();
            controller.Configure(view);
            return controller;
        }

        private static Light AddLighting(Transform root)
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.66f, 0.66f, 0.64f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.63f, 0.74f, 0.71f);
            RenderSettings.fogStartDistance = 30f;
            RenderSettings.fogEndDistance = 83f;

            var sun = Group(root, "Broad warm key", Vector3.zero);
            sun.localRotation = Quaternion.Euler(61f, -36f, 0f);
            var light = sun.gameObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.91f, 0.77f);
            light.intensity = 0.45f;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.19f;
            return light;
        }
    }
}
