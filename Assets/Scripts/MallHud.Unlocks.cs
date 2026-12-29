using UnityEngine;

namespace Westline
{
    public sealed partial class MallPrototype
    {
        internal MallTenant ShopOwner(int index) => leases[index];
        internal string Supplier(ShopKind kind) =>
            System.Array.Find(founderTenants, t => t.Template.Kind == kind)?.Template.ShopName ?? kind.ToString();

        internal bool CanAffordUnlock(MallTenant owner) =>
            owner.Shop.Kind==ShopKind.Pets && CanAdopt(owner) && CashCents>=AdoptCost ||
            owner.Shop.Kind==ShopKind.Records && CanSellBox(owner) && CashCents>=BeatPrice ||
            owner.Shop.Kind == ShopKind.Courier && Phase==DayPhase.Trading && !owner.Shop.OnStrike && !Delivered && Delivery==null && SecondsRemaining>6 ||
            owner.Shop.Kind == ShopKind.Collectibles && CanHostRush || CanBuyComponent(owner) &&
            CashCents >= MallProgression.Component(owner.Shop.Kind).PriceCents ||
            SpecialistOffer(owner, out _, out int cost) && CashCents >= cost;

        internal bool UnlockMarker(MallTenant owner, out Vector3 screen)
        {
            screen = default;
            var eye = player.View.transform.position;
            var target = owner.transform.position + Vector3.up * 1.49f;
            if ((target - eye).sqrMagnitude > 22f * 22f || !CanAffordUnlock(owner)) return false;
            screen = player.View.WorldToViewportPoint(target + Vector3.up * 0.64f);
            if (screen.z < 0.12f || screen.x < 0 || screen.x > 1 || screen.y < 0 || screen.y > 1.25f) return false;
            return !Physics.Linecast(eye, target, out var hit, ~(1 << player.gameObject.layer),
                QueryTriggerInteraction.Ignore) || hit.collider.GetComponentInParent<MallTenant>() == owner;
        }
    }

    public sealed partial class MallHud
    {
        private GUIStyle unlockSymbol;
        private void DrawUnlockMarkers(float width, float height)
        {
            if (mall.Phase is not (MallPrototype.DayPhase.Trading or MallPrototype.DayPhase.Ready)) return;
            unlockSymbol ??= Centered(20, Night);
            for (int i = 0; i < mall.OpenShops; i++)
            {
                if (!mall.UnlockMarker(mall.ShopOwner(i), out var point)) continue;
                float x = point.x * width;
                float y = Mathf.Max(26f, (1f - point.y) * height - 8f);
                if (y < 132f && (x < 360f || x > width - 255f)) continue;
                Rounded(new Rect(x - 13, y - 15, 26, 30), Night, 10);
                Rounded(new Rect(x - 11, y - 13, 22, 26), Brass, 8);
                GUI.Label(new Rect(x - 11, y - 14, 22, 26), "!", unlockSymbol);
            }
        }
    }
}
