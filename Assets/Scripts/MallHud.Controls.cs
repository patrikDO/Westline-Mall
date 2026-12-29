using System.Text;
using UnityEngine;

namespace Westline
{
    public sealed partial class MallHud
    {
        private enum ControlsPage { Movement, Mall, Tools }

        private bool controlsOpen;
        private ControlsPage controlsPage;
        private GUIStyle controlsHelpStyle;

        private void DrawControls(Rect panel, float left, float width)
        {
            GUI.Label(new Rect(left, panel.y + 15f, width, 31f), "Controls", title);
            float tab = (width - 16f) / 3f;
            for (int i = 0; i < 3; i++)
            {
                var page = (ControlsPage)i;
                if (OptionButton(new Rect(left + i * (tab + 8f), panel.y + 58f, tab, 34f), page.ToString(), page == controlsPage))
                    controlsPage = page;
            }

            string instructions = controlsPage switch
            {
                ControlsPage.Movement => MovementHelp(),
                ControlsPage.Mall => "Left click    Select a person, desk or sign\nRight click or Esc    Close the menu\n" +
                    "Click the first owner in line to collect a payout.\n\n" +
                    "Optional shortcuts\nE   Interact     B   Floor plan     Q / R   Change cut\n" +
                    "C   Review lease     V   Move shop     X   Decline or end lease",
                _ => ToolHelp()
            };
            var textRect = new Rect(left, panel.y + 111f, width, panel.height - 172f);
            controlsHelpStyle ??= new GUIStyle(wrappedAction) { alignment = TextAnchor.UpperLeft, fontSize = 16 };
            GUI.Label(textRect, instructions, controlsHelpStyle);
            if (GUI.Button(new Rect(left, panel.yMax - 56f, width, 36f), "Back", pauseButton))
                controlsOpen = false;
        }

        private string MovementHelp()
        {
            string sprint = mall.ToggleSprint ? "Toggle run" : "Hold to run";
            string jump = mall.RepeatJump ? "Hold to chain jumps" : "Tap to jump";
            return $"WASD or arrows    Walk\nMouse    Look\nShift    {sprint}\nSpace    {jump}\n" +
                "Left click    Interact or use gadget\nRight click    Punch\nScroll    Change gadgets\n" +
                "Tab    Tablet\nEsc    Pause or resume\n\n" +
                (mall.RepeatJump ? "Hold Space while moving to build speed on every jump." :
                    "Jump again as you land to build speed.");
        }

        private string ToolHelp()
        {
            var help = new StringBuilder();
            help.AppendLine("Tab    Map, gadgets and unlock requirements");
            help.AppendLine("Scroll    Cycle through unlocked tools");
            help.AppendLine("Left click    Interact first, otherwise use your tool");
            help.AppendLine(mall.Progression.JetFistsBuilt ? "Right click    Punch or fire equipped Jet Fists" : "Right click    Punch or close a menu");
            help.AppendLine("M    Toggle minimap after building it");
            help.AppendLine("Gold !    A shop owner has a part you can afford");
            if (mall.Progression.GrappleBuilt)
                help.AppendLine("4    Grapple · Hold click or G to pull");
            if (mall.Progression.MesmerizerBuilt)
                help.AppendLine("5    Ray · G to fire at people or faulty robots");
            if (mall.Progression.ScooterBuilt)
                help.AppendLine("6    Scooter · Hold click to ride, S to brake");
            if (mall.QuantumGrappleUnlocked)
                help.AppendLine("H    Blink to a wall or ceiling");
            if (mall.BetaWaveUnlocked)
                help.AppendLine($"H    Fire the upgraded ray · {MallPrototype.BetaWaveRadius} m pulse on impact");
            if (mall.DispatchBeaconUnlocked)
                help.AppendLine("H    Broadcast with the guard radio");
            if (mall.LanternTrial == TraderTrial.UpgradeOwned)
                help.AppendLine("G    Watch beam · Call the procession at the booth");
            return help.ToString().TrimEnd();
        }
    }
}
