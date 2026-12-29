using System.Collections.Generic;
using UnityEngine;

namespace Westline
{
    public sealed partial class MallHud
    {
        private enum RestartChoice { None, Checkpoint, NewMall, Archive, Quit }
        private const int ArchivesPerPage = 4;

        private RestartChoice restartChoice;
        private GUIStyle pauseButton;
        private bool restartFailed;
        private bool optionsOpen;
        private IReadOnlyList<MallArchive> archivedMalls;
        private MallArchive selectedArchive;
        private int archivePage;

        private void ResetPauseMenu()
        {
            restartChoice = RestartChoice.None;
            slotRows = null;
            restartFailed = false;
            optionsOpen = false;
            controlsOpen = false;
            controlsPage = ControlsPage.Movement;
            archivedMalls = null;
            selectedArchive = null;
            archivePage = 0;
        }

        private void DrawPause(float width, float height)
        {
            if (slotRows != null) { DrawSlots(width,height); return; }
            bool canRetryExit = restartChoice == RestartChoice.Quit && restartFailed && !mall.CheckpointConflict;
            float panelWidth = controlsOpen ? 456f : optionsOpen ? 528f : 344f;
            float panelHeight = controlsOpen ? 448f : optionsOpen ? 490f : canRetryExit ? 274f : restartChoice != RestartChoice.None ? 228f :
                archivedMalls != null ? 366f : mall.TitleOpen ? 322f :
                Application.isEditor ? 368f : 414f;
            var panel = new Rect((width - panelWidth) / 2f, (height - panelHeight) / 2f, panelWidth, panelHeight);
            pauseButton ??= new GUIStyle(GUI.skin.button)
            {
                fontSize = 16,
                fontStyle = FontStyle.Bold,
                normal = { textColor = Cream },
                hover = { textColor = Mint }
            };

            if (Event.current.type == EventType.Repaint)
            {
                Paint(new Rect(0, 0, width, height), new Color(0.055f, 0.10f, 0.12f, 0.57f));
                Paint(panel, Ink);
                Paint(new Rect(panel.x, panel.y, 4f, panel.height), Mint);
            }

            float left = panel.x + 24f;
            float buttonWidth = panel.width - 48f;
            if (controlsOpen)
            {
                DrawControls(panel, left, buttonWidth);
                return;
            }
            if (optionsOpen)
            {
                DrawOptions(panel, left, buttonWidth);
                return;
            }
            if (restartChoice == RestartChoice.None)
            {
                if (archivedMalls != null)
                {
                    DrawArchivedMalls(panel, left, buttonWidth);
                    return;
                }
                if (mall.TitleOpen)
                {
                    DrawTitleMenu(panel, left, buttonWidth);
                    return;
                }
                GUI.Label(new Rect(left, panel.y + 15f, buttonWidth, 31f), $"Paused   ·   Slot {mall.ActiveSlot:00}", title);
                string status = mall.CheckpointStatus ?? "Autosaves after collection";
                GUI.Label(new Rect(left, panel.y + 50f, buttonWidth, 21f), status, caption);

                if (GUI.Button(new Rect(left, panel.y + 80f, buttonWidth, 37f), "Resume", pauseButton))
                    mall.SetPaused(false);

                bool enabled = GUI.enabled;
                GUI.enabled = enabled && mall.CanSaveGame;
                if (GUI.Button(new Rect(left, panel.y + 126f, buttonWidth, 37f), "Save game", pauseButton))
                    mall.SaveGame();
                GUI.enabled = enabled;
                if (GUI.Button(new Rect(left, panel.y + 172f, buttonWidth, 37f), "Save slots   /   Load game", pauseButton))
                    OpenSlots();
                if (GUI.Button(new Rect(left, panel.y + 218f, buttonWidth, 37f), "Options", pauseButton))
                    optionsOpen = true;
                if (GUI.Button(new Rect(left, panel.y + 264f, buttonWidth, 37f), "Reset this slot", pauseButton))
                    restartChoice = RestartChoice.NewMall;
                if (GUI.Button(new Rect(left, panel.y + 310f, buttonWidth, 37f), "Archived malls", pauseButton))
                    archivedMalls = mall.ListMallArchives();
                if (!Application.isEditor &&
                    GUI.Button(new Rect(left, panel.y + 356f, buttonWidth, 37f), "Exit to desktop", pauseButton))
                    restartChoice = RestartChoice.Quit;
                return;
            }

            bool newMall = restartChoice == RestartChoice.NewMall;
            bool archive = restartChoice == RestartChoice.Archive;
            bool quit = restartChoice == RestartChoice.Quit;
            string heading = quit ? "Exit Westline Mall?" : archive ? "Restore archived mall?" :
                newMall ? $"Reset slot {mall.ActiveSlot:00}?" : $"Reload slot {mall.ActiveSlot:00}?";
            string detail = canRetryExit ? "Saving failed. Retry or exit with your last save." :
                quit && mall.CheckpointConflict ? "The checkpoint from the other session will be kept." :
                quit ? (mall.CanSaveGame ? "Continue from here next time." : "") :
                archive ? $"Archives slot {mall.ActiveSlot:00} before restoring." :
                newMall ? "Archives this slot and starts a new mall." : "Unsaved progress will be lost.";
            GUI.Label(new Rect(left, panel.y + 15f, buttonWidth, 31f), heading, title);
            GUI.Label(new Rect(left, panel.y + 54f, buttonWidth, 21f), detail, caption);
            if (restartFailed && !quit)
                GUI.Label(new Rect(left, panel.y + 80f, buttonWidth, 21f), mall.CheckpointConflict ? "Reload the newer checkpoint first." :
                    archive ? "Could not restore this archive." : "Could not restart the mall. Try again.", caption);
            else if (archive)
                GUI.Label(new Rect(left, panel.y + 80f, buttonWidth, 21f), ArchiveLabel(selectedArchive), caption);

            string confirm = canRetryExit ? "Retry save and exit" : quit ? (mall.CanSaveGame ? "Save and exit" : "Exit to desktop") : archive ? "Restore archive" :
                newMall ? "Start new mall" : "Load game";
            if (GUI.Button(new Rect(left, panel.y + 115f, buttonWidth, 37f), confirm, pauseButton))
            {
                if (quit)
                    restartFailed = !mall.ExitToDesktop();
                else
                    restartFailed = archive ? !mall.RestoreArchivedMall(selectedArchive.Id) : !mall.RestartMall(newMall);
            }
            if (canRetryExit && GUI.Button(new Rect(left, panel.y + 162f, buttonWidth, 37f),
                mall.HasCheckpoint ? "Exit with last checkpoint" : "Exit without saving", pauseButton))
                mall.ExitToDesktop(keepPreviousCheckpoint: true);
            if (GUI.Button(new Rect(left, panel.y + (canRetryExit ? 208f : 162f), buttonWidth, 37f), "Cancel", pauseButton))
            {
                restartChoice = RestartChoice.None;
                selectedArchive = null;
                restartFailed = false;
            }
        }

        private void DrawTitleMenu(Rect panel, float left, float width)
        {
            GUI.Label(new Rect(left, panel.y + 16f, width, 36f), "Westline Mall", amount);
            if (mall.CheckpointNeedsUpdate)
            {
                GUI.Label(new Rect(left, panel.y + 55f, width, 46f), mall.CheckpointStatus, controlsStyle);
                if (GUI.Button(new Rect(left, panel.y + 220f, width, 37f), "Save slots", pauseButton))
                    OpenSlots();
                if (GUI.Button(new Rect(left, panel.y + 124f, width, 37f), "Options", pauseButton))
                    optionsOpen = true;
                if (!Application.isEditor && GUI.Button(new Rect(left, panel.y + 170f, width, 37f), "Exit to desktop", pauseButton))
                    restartChoice = RestartChoice.Quit;
                return;
            }
            if (mall.HasCheckpoint)
                GUI.Label(new Rect(left, panel.y + 51f, width, 22f),
                    mall.Phase == MallPrototype.DayPhase.Foreclosed ? $"Day {mall.Day}  ·  Mall foreclosed" :
                    $"Day {mall.Day}  ·  {mall.OpenShops} leased  ·  {MallPrototype.Money(mall.CashCents)} cash", caption);

            float row = panel.y + 83f;
            if (GUI.Button(new Rect(left, row, width, 37f), mall.HasCheckpoint ? $"Continue   ·   Slot {mall.ActiveSlot:00}" : $"Play   ·   Slot {mall.ActiveSlot:00}", pauseButton))
                mall.EnterMallFromTitle();
            row += 46f;
            if (GUI.Button(new Rect(left, row, width, 37f), "Save slots   /   New mall", pauseButton))
                OpenSlots();
            row += 46f;
            if (GUI.Button(new Rect(left, row, width, 37f), "Options", pauseButton))
                optionsOpen = true;
            row += 46f;
            if (GUI.Button(new Rect(left, row, width, 37f), "Archived malls", pauseButton))
                archivedMalls = mall.ListMallArchives();
            row += 46f;
            if (GUI.Button(new Rect(left, row, width, 37f), "Exit to desktop", pauseButton))
                restartChoice = RestartChoice.Quit;
        }

        private void DrawArchivedMalls(Rect panel, float left, float width)
        {
            GUI.Label(new Rect(left, panel.y + 15f, width, 31f), "Archived malls", title);
            int start = archivePage * ArchivesPerPage;
            int end = Mathf.Min(start + ArchivesPerPage, archivedMalls.Count);
            if (end == 0)
                GUI.Label(new Rect(left, panel.y + 59f, width, 25f), "No usable archives found", caption);
            for (int i = start; i < end; i++)
            {
                var archive = archivedMalls[i];
                float top = panel.y + 54f + (i - start) * 54f;
                if (GUI.Button(new Rect(left, top, width, 31f), ArchiveLabel(archive), pauseButton))
                {
                    selectedArchive = archive;
                    restartChoice = RestartChoice.Archive;
                }
                GUI.Label(new Rect(left + 3f, top + 31f, width - 3f, 18f),
                    archive.ArchivedAt.ToLocalTime().ToString("g"), caption);
            }
            bool enabled = GUI.enabled;
            float half = (width - 12f) * 0.5f;
            if (archivedMalls.Count > ArchivesPerPage)
            {
                GUI.enabled = enabled && archivePage > 0;
                if (GUI.Button(new Rect(left, panel.y + 280f, half, 32f), "Newer", pauseButton))
                    archivePage--;
                GUI.enabled = enabled && end < archivedMalls.Count;
                if (GUI.Button(new Rect(left + half + 12f, panel.y + 280f, half, 32f), "Older", pauseButton))
                    archivePage++;
                GUI.enabled = enabled;
            }
            if (GUI.Button(new Rect(left, panel.y + 320f, width, 32f), "Back", pauseButton))
            {
                archivedMalls = null;
                archivePage = 0;
            }
        }

        private static string ArchiveLabel(MallArchive archive) => archive.Foreclosed
            ? $"Day {archive.Day}  ·  Foreclosed  ·  {archive.Shops} shops"
            : $"Day {archive.Day}  ·  {archive.Shops} shops  ·  {MallPrototype.Money(archive.CashCents)}";

        private void DrawOptions(Rect panel, float left, float width)
        {
            GUI.Label(new Rect(left, panel.y + 15f, width, 31f), "Options", title);
            float volume = Slider("Game volume", $"{Mathf.RoundToInt(mall.GameVolume * 100f)}%",
                mall.GameVolume, 0f, 1f, 56f);
            float sensitivity = Slider("Look sensitivity", $"{mall.LookSensitivity:F1}",
                mall.LookSensitivity, MallPrototype.MinimumSensitivity, MallPrototype.MaximumSensitivity, 110f);
            float fov = Slider("Field of view", $"{Mathf.RoundToInt(mall.FieldOfView)}°",
                mall.FieldOfView, MallPrototype.MinimumFieldOfView, MallPrototype.MaximumFieldOfView, 164f);
            if (volume != mall.GameVolume || sensitivity != mall.LookSensitivity || fov != mall.FieldOfView)
                mall.ApplyOptions(volume, sensitivity, fov);

            // Rows always list the same choices, including the active value.
            float row = panel.y + 204f;
            void Setting(string label, int current, System.Action<int> select, string a, string b,
                string c = null, string d = null)
            {
                GUI.Label(new Rect(left, row, 136, 28), label, caption);
                int n = d != null ? 4 : c != null ? 3 : 2;
                float step = (width - 136f + 6f) / n;
                for (int i = 0; i < n; ++i)
                {
                    string text = i == 0 ? a : i == 1 ? b : i == 2 ? c : d;
                    if (OptionButton(new Rect(left + 136f + i * step, row, step - 6f, 28), text, i == current))
                        select(i);
                }
                row += 33f;
            }

            Setting("Opening guide", mall.ShowOpeningGuide ? 1 : 0, i => mall.SetOpeningGuide(i == 1), "Off", "On");
            Setting("Sprint", mall.ToggleSprint ? 1 : 0, i => mall.SetMovementOptions(i == 1, mall.RepeatJump), "Hold", "Toggle");
            Setting("Jump", mall.RepeatJump ? 1 : 0, i => mall.SetMovementOptions(mall.ToggleSprint, i == 1), "Tap", "Chain");
            Setting("HUD size", (mall.HudSizePercent - 100) / 15, i => mall.SetHudSize(100 + 15 * i), "100%", "115%", "130%");
            Setting("Shadows", mall.ShadowsEnabled ? 1 : 0, i => mall.SetGraphicsOptions(i == 1, mall.FrameLimit), "Off", "On");
            Setting("Frame limit", mall.FrameLimit switch { 30 => 1, 60 => 2, 120 => 3, _ => 0 },
                i => mall.SetGraphicsOptions(mall.ShadowsEnabled, i switch { 1 => 30, 2 => 60, 3 => 120, _ => 0 }),
                "Default", "30", "60", "120");
            Setting("View distance", mall.ViewDistance switch { 50 => 0, 70 => 1, _ => 2 },
                i => mall.SetViewDistance(i == 0 ? 50 : i == 1 ? 70 : 0), "50 m", "70 m", "90 m");

            float footer = (width - 16f) / 3f;
            if (GUI.Button(new Rect(left, panel.y + 443f, footer, 36f), "Back", pauseButton))
            {
                mall.SaveOptions();
                optionsOpen = false;
            }
            if (GUI.Button(new Rect(left + footer + 8f, panel.y + 443f, footer, 36f), "Controls", pauseButton))
                controlsOpen = true;
            if (GUI.Button(new Rect(left + (footer + 8f) * 2f, panel.y + 443f, footer, 36f), "Reset", pauseButton))
                mall.ResetOptions();

            float Slider(string label, string formatted, float value, float min, float max, float top)
            {
                GUI.Label(new Rect(left, panel.y + top, width - 46f, 22f), label, caption);
                GUI.Label(new Rect(left + width - 46f, panel.y + top, 46f, 22f), formatted, caption);
                return GUI.HorizontalSlider(new Rect(left, panel.y + top + 26f, width, 20f), value, min, max);
            }
        }
    }
}
