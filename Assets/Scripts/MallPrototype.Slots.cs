using System;
using System.IO;
using UnityEngine;

namespace Westline
{
    public sealed partial class MallPrototype
    {
        internal const int SaveSlotCount = 10;
        internal int ActiveSlot { get; private set; }
        private static int pendingSlot;
        private static string SlotMarker => Path.Combine(CheckpointDirectory, "last-slot.txt");

        private static int SelectedSlot()
        {
            if (pendingSlot > 0)
            {
                int next = pendingSlot;
                pendingSlot = 0;
                return next;
            }
            try
            {
                if (File.Exists(SlotMarker) && int.TryParse(File.ReadAllText(SlotMarker),out int slot) &&
                    slot is >= 1 and <= SaveSlotCount) return slot;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                Debug.LogWarning("Could not read the last slot. Opening slot 1.");
            }
            return 1;
        }

        internal sealed class SlotSummary
        {
            internal readonly int Number;
            internal readonly MallArchive Mall;
            internal readonly bool Empty, Newer, Backup;
            internal bool Usable => Mall != null || Empty;

            internal SlotSummary(int number, MallArchive mall, bool empty, bool newer, bool backup)
            {
                Number = number;
                Mall = mall;
                Empty = empty;
                Newer = newer;
                Backup = backup;
            }
        }

        // Scan once when the picker opens. Do not change the active save's conflict baseline.
        private SlotSummary InspectSlot(int number)
        {
            var store = new MallCheckpointStore(CheckpointDirectory,number);
            foreach (var (data,backup) in store.ReadCandidates())
            {
                if (!IsValidCheckpoint(data)) continue;
                return new SlotSummary(number,new MallArchive("",default,data),false,false,backup);
            }
            return new SlotSummary(number,null,store.Vacant,store.RequiresNewerVersion,false);
        }

        internal SlotSummary[] ListSlots()
        {
            var rows = new SlotSummary[SaveSlotCount];
            for (int i=0;i<rows.Length;i++) rows[i]=InspectSlot(i+1);
            return rows;
        }

        internal bool CopyToSlot(int number)
        {
            if (!CanSaveGame || number == ActiveSlot || number < 1 || number > SaveSlotCount) return false;
            return WriteGame(new MallCheckpointStore(CheckpointDirectory,number));
        }

        internal bool SwitchSlot(int number, bool startNew)
        {
            if (!IsPaused || reloadingScene || number < 1 || number > SaveSlotCount ||
                !Application.CanStreamedLevelBeLoaded(gameObject.scene.path)) return false;
            var slot=InspectSlot(number);
            if (!slot.Usable || slot.Empty != startNew) return false;
            if (number == ActiveSlot)
            {
                if (!startNew) return RestartMall(false);
                if (!TitleOpen || !WriteNewMallCheckpoint(new MallCheckpointStore(CheckpointDirectory,number))) return false;
            }
            else
            {
                // Switching from play always saves the outgoing mall first. At the title screen
                // nothing has been played, so leave older saves in their original format.
                if (!TitleOpen && !SaveGame()) return false;
                if (startNew && !WriteNewMallCheckpoint(new MallCheckpointStore(CheckpointDirectory,number))) return false;
            }
            pendingSlot = number;
            try
            {
                Directory.CreateDirectory(CheckpointDirectory);
                File.WriteAllText(SlotMarker, number.ToString());
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                Debug.LogWarning("Could not remember the last slot. Select it again on launch.");
            }
            ReloadMallScene();
            return true;
        }
    }
}
