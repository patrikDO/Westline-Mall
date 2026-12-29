using UnityEngine;

namespace Westline
{
    public sealed partial class MallHud
    {
        private GUIStyle hotbarLabel;
        private float DrawHotbar(float width, float controlsTop, out float clearBottom)
        {
            var progress = mall.Progression;
            int tools = (progress.WatchBuilt ? 1 : 0) + (progress.MinimapBuilt ? 1 : 0) +
                (progress.GuardRadioBuilt ? 1 : 0) + (progress.GrappleBuilt ? 1 : 0) + (progress.MesmerizerBuilt ? 1 : 0) +
                (progress.ScooterBuilt ? 1 : 0) +
                (progress.JetFistsBuilt ? 1 : 0) + (progress.TeleporterBuilt ? 1 : 0) + (progress.StimOwned ? 1 : 0) +
                (progress.QuackPackOwned ? 1 : 0) + (progress.HasPrototype(PrototypeRecipe.StarLauncher) ? 1 : 0) +
                (progress.HasPrototype(PrototypeRecipe.ReturnStamp) ? 1 : 0) + (progress.BeatBoxOwned ? 1 : 0) +
                (progress.WhistleOwned ? 1 : 0) + (progress.PulseOwned ? 1 : 0);
            clearBottom = controlsTop;
            hotbarLabel ??= Centered(12, Muted);
            if (tools == 0 && !mall.IsPaused && mall.Phase == MallPrototype.DayPhase.WaitingForLease)
            {
                var key = new Rect(24, controlsTop - 35, 102, 26);
                Paint(key, Ink);
                GUI.Label(key, "Tab   Tablet", hotbarLabel);
                return controlsTop - 36;
            }
            if (tools == 0)
                return controlsTop;

            float itemWidth = Mathf.Min(72f, (width - 30f) / tools - 6);
            const float gap = 6f;
            float groupWidth = tools * itemWidth + (tools - 1) * gap;
            float x = (width - groupWidth) * 0.5f;
            float y = controlsTop - 38f;
            Slot(progress.WatchBuilt, mall.Watch.Equipped, "Watch");
            Slot(progress.GuardRadioBuilt, mall.RadioEquipped, "Radio");
            Slot(progress.GrappleBuilt, mall.GrappleEquipped, "Grapple");
            Slot(progress.MesmerizerBuilt, mall.MesmerizerEquipped, "Ray");
            Slot(progress.ScooterBuilt, mall.EquippedGadget == PrototypeRecipe.Scooter, "Scooter");
            Slot(progress.JetFistsBuilt, mall.EquippedGadget == PrototypeRecipe.JetFists, "Fists");
            Slot(progress.TeleporterBuilt, mall.EquippedGadget == PrototypeRecipe.Teleporter, "Travel");
            Slot(progress.StimOwned, mall.EquippedGadget == PrototypeRecipe.Stim, "Stim");
            Slot(progress.QuackPackOwned, mall.EquippedGadget == PrototypeRecipe.QuackPack, "Duck");
            Slot(progress.HasPrototype(PrototypeRecipe.StarLauncher), mall.EquippedGadget == PrototypeRecipe.StarLauncher, "Star");
            Slot(progress.HasPrototype(PrototypeRecipe.ReturnStamp),mall.EquippedGadget==PrototypeRecipe.ReturnStamp,"Stamp");
            Slot(progress.BeatBoxOwned,mall.EquippedGadget==PrototypeRecipe.BeatBox,"Beat");
            Slot(progress.WhistleOwned,mall.EquippedGadget==PrototypeRecipe.Whistle,"Dog");
            Slot(progress.PulseOwned,mall.EquippedGadget==PrototypeRecipe.Pulse,"Pulse");
            Slot(progress.MinimapBuilt, mall.MapVisible, "M  Map");
            if ((width + groupWidth) * 0.5f > width - MapPanelWidth(width) - 37f)
                clearBottom = y - 1f;
            return y;

            void Slot(bool owned, bool active, string label)
            {
                if (!owned)
                    return;
                Paint(new Rect(x, y, itemWidth, 29f), Ink);
                if (active)
                    Paint(new Rect(x, y + 26f, itemWidth, 3f), Mint);
                GUI.Label(new Rect(x, y + 2f, itemWidth, 24f), label, hotbarLabel);
                x += itemWidth + gap;
            }
        }
    }
}
