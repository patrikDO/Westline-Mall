using UnityEngine;

namespace Westline
{
    public sealed partial class MallHud
    {
        private MallPrototype.SlotSummary[] slotRows;
        private int slotIndex;
        private string slotNote;
        private GUIStyle slotNumber, slotKey, slotSelected;

        private void OpenSlots()
        {
            slotRows = mall.ListSlots();
            slotIndex = mall.ActiveSlot - 1;
            slotNote = null;
        }

        private void DrawSlots(float width, float height)
        {
            slotNumber ??= Centered(18,Mint);
            slotKey ??= Centered(15,Cream);
            slotSelected ??= Centered(15,Night);
            const float w=688, h=552;
            float scale = Mathf.Min(1,(width-24)/w,(height-24)/h);
            var was = GUI.matrix;
            Rounded(new Rect(0,0,width,height),new Color(.02f,.06f,.08f,.74f),0);
            GUI.matrix *= Matrix4x4.TRS(new Vector3((width-w*scale)/2,(height-h*scale)/2,0),
                Quaternion.identity, new Vector3(scale,scale,1));
            Rounded(new Rect(0,0,w,h),Night,16);
            Rounded(new Rect(22,22,5,27),Mint,2);
            GUI.Label(new Rect(40,18,340,35),"Save slots",title);
            GUI.Label(new Rect(26,58,617,24),"Select a mall or start in an empty slot.",caption);
            if (Key(new Rect(548,21,116,39),"Back"))
            {
                slotRows=null;
                GUI.matrix=was;
                return;
            }
            for(int i=0;i<slotRows.Length;i++)
            {
                var row=slotRows[i];
                var data=row.Mall;
                float x=24+(i/5)*326, y=96+(i%5)*66;
                var card = new Rect(x,y,314,58);
                bool selected = i==slotIndex;
                var border=selected ? Mint : card.Contains(Event.current.mousePosition) ? Brass : Tile;
                Rounded(card,border,8);
                Rounded(new Rect(x+2,y+2,310,54),selected ? Sea : Tile,7);
                Rounded(new Rect(x+8,y+8,42,42),Night,6);
                GUI.Label(new Rect(x+8,y+8,42,42),row.Number.ToString("00"),slotNumber);
                string label = row.Empty ? "Empty" : data == null ? "Unavailable" : $"Day {data.Day}";
                if (row.Number==mall.ActiveSlot) label += "    /    Current";
                string detail = data == null ? row.Newer ? "Requires a newer game" : row.Empty ? "New mall" : "Check save files" :
                    data.Foreclosed ? "Foreclosed" : $"{data.Shops} leased   ·   {MallPrototype.Money(data.CashCents)}" +
                    (row.Backup ? "   ·   Backup" : "");
                GUI.Label(new Rect(x+62,y+6,246,23),label,action);
                GUI.Label(new Rect(x+62,y+30,246,20),detail,selected ? receiptStyle : caption);
                if (GUI.Button(card,GUIContent.none,GUIStyle.none)) { slotIndex=i; slotNote=null; }
            }
            var choice=slotRows[slotIndex];
            bool current=choice.Number==mall.ActiveSlot;
            bool copy = choice.Empty && !current && mall.CanSaveGame;
            bool resume = current && mall.TitleOpen;
            bool reload = current && !mall.TitleOpen;
            bool canOpen = choice.Usable && (mall.TitleOpen || reload && mall.HasCheckpoint || !current && mall.CanSaveGame);
            string hint = !choice.Usable ? "This slot is protected." :
                reload ? "Save from the pause menu. Reload returns to your last save." :
                mall.TitleOpen ? "Each mall has its own autosave." :
                copy ? "Save a copy to branch your mall, or start fresh." :
                "Your current mall saves before switching.";
            GUI.Label(new Rect(26,432,635,32),slotNote ?? hint,slotNote==null ? caption : receiptStyle);
            if(copy && Key(new Rect(24,480,236,46),"Save copy"))
            {
                slotNote=mall.CopyToSlot(choice.Number) ? $"Copied to slot {choice.Number:00}. You’re still in {mall.ActiveSlot:00}." :
                    "Could not create copy. Original kept.";
                slotRows=mall.ListSlots();
            }
            string next = resume ? "Continue" : reload ? "Reload" : choice.Empty ? "Start new mall" : "Open mall";
            if(canOpen && Key(new Rect(344,480,320,46),next+$"   ·   {choice.Number:00}",true))
            {
                if(resume) { slotRows=null; mall.EnterMallFromTitle(); }
                else if(reload) { slotRows=null; restartChoice=RestartChoice.Checkpoint; }
                else if(!mall.SwitchSlot(choice.Number,choice.Empty))
                {
                    slotRows=mall.ListSlots();
                    slotNote="Could not switch. Check your save and try again.";
                }
            }
            GUI.matrix=was;

            bool Key(Rect r,string label,bool primary=false)
            {
                bool hover=r.Contains(Event.current.mousePosition);
                Rounded(r,primary ? hover ? Cream : Mint : hover ? Sea : Tile,8);
                GUI.Label(r,label,primary ? slotSelected : slotKey);
                return GUI.Button(r,GUIContent.none,GUIStyle.none);
            }
        }
    }
}
