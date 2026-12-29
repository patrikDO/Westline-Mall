using UnityEngine;
using LeaseCommand = Westline.MallPrototype.LeaseCommand;

namespace Westline
{
    public sealed partial class MallHud
    {
        private int inboxSession = -1;
        private readonly float[] signAfter = new float[MallOffice.OfferCapacity];
        private readonly string[] leaseReceipts = new string[MallOffice.OfferCapacity];
        private GUIStyle leaseName, leaseCaption, leaseCut, leaseSubhead;

        private void DrawTabletLeases()
        {
            if (inboxSession != mall.TabletSession)
            {
                inboxSession = mall.TabletSession;
                System.Array.Clear(leaseReceipts,0,leaseReceipts.Length);
                System.Array.Clear(signAfter,0,signAfter.Length);
            }
            leaseName ??= new GUIStyle(deviceText) { fontSize = 17, wordWrap = true,
                alignment = TextAnchor.MiddleLeft, fontStyle = FontStyle.Bold };
            leaseCaption ??= Style(13,FontStyle.Bold,Pencil);
            leaseCut ??= Centered(18,Night);
            leaseSubhead ??= Centered(13,Sea);
            bool live = mall.CanManageTabletLeases;
            GUI.Label(new(332,44,260,30), mall.Filling ? mall.FillLabel : $"Base cut {mall.AdvertisedShare}%   /   {mall.VacantBays} vacant", leaseCaption);
            if (mall.Progression.AnalystHired && DeviceKey(new(598,42,151,34),
                mall.RecruitmentPaused ? "Resume offers" : "Pause offers",mall.RecruitmentPaused,false,mall.TabletLeasingSettings))
                mall.ToggleRecruitmentPause();

            GUI.Label(new(216,91,100,35),mall.Filling ? "After fill" : "Auto-sign",deviceText);
            Mode(316,"Manual",AutomaticLeasing.Manual);
            Mode(499,"New types",AutomaticLeasing.NewShopTypes);
            Mode(682,"All offers",AutomaticLeasing.AllOffers);

            bool empty = true, arriving = false;
            for (int i=0; i<mall.Offers.Count; i++)
            {
                var t=mall.Offers[i];
                if (t!=null || leaseReceipts[i]!=null) empty=false;
                if (t!=null && !t.AtDestination) arriving=true;
            }
            if (empty)
            {
                Rounded(new Rect(215,141,642,340),Color.white,12);
                // The coordinator's folder doubles as an empty inbox icon.
                Rounded(new Rect(484,220,50,22),Sea,6);
                Rounded(new Rect(484,230,104,66),Sea,7);
                Rounded(new Rect(493,236,86,36),Soft,3);
                Rounded(new Rect(501,241,70,24),ScreenPaper,3);
                Rounded(new Rect(484,252,104,44),Mint,6);
                Rounded(new Rect(520,264,32,6),Sea,3);
                GUI.Label(new(242,312,590,32),mall.RecruitmentPaused ? "Offers paused" :
                    mall.Filling ? "Coordinator on assignment" : mall.VacantBays==0 ? "All bays leased" : "No offers waiting",leaseCut);
                GUI.Label(new(242,348,590,26),mall.RecruitmentPaused ? "Resume offers to invite tenants." :
                    mall.Filling ? "Manage the leasing queue on the map." :
                    mall.VacantBays==0 ? "Expand to make room for more shops." : "New arrivals will appear here.",leaseSubhead);
                LeaseMap(new Rect(442,390,188,40));
                return;
            }

            // Keep every arrival at its own desk. A double-click can never sign the next offer.
            for (int i=0; i<mall.Offers.Count; i++)
            {
                float y=141+i*116;
                var t=mall.Offers[i];
                if (t==null)
                {
                    Rounded(new Rect(215,y,642,108),Soft,10);
                    GUI.Label(new(233,y+15,94,21),$"DESK   {i+1:00}",deviceSmall);
                    GUI.Label(new(233,y+40,600,39),leaseReceipts[i] ??
                        (mall.RecruitmentPaused ? "Offers paused" : mall.Filling ? "Offers resume after filling" : mall.VacantBays==0 ?
                            "No vacant bays" : "Waiting for an offer"),deviceText);
                    continue;
                }
                if (DrawLeaseCard(t,i,y,live)) return;
            }

            string hint = mall.FightingOnFloor ? "Finish the fight to review offers." :
                mall.NightActive ? "Review offers after the night shift." :
                !live ? "Available after closing." :
                mall.Filling ? "Sign here or manage the queue on the map." :
                arriving ? "Close the tablet to let applicants reach the office." :
                mall.Phase==MallPrototype.DayPhase.Ready ? $"Signed shops open on day {mall.Day+1}." :
                mall.LeasingMode==AutomaticLeasing.Manual ? "Choose a bay or sign for automatic placement." :
                "Reserved bays, counteroffers and custom cuts stay with you.";
            GUI.Label(new(217,488,473,32),hint,deviceNote);
            LeaseMap(new Rect(700,485,157,36));

            void LeaseMap(Rect bounds)
            {
                if (!mall.Filling) mall.CountFreeStorefronts(vacanciesByBlock);
                bool available = mall.Filling || vacanciesByBlock.Count > 0;
                string label = mall.Filling ? "View queue" : available ? "Find vacancies" : "No free shops";
                if (!DeviceKey(bounds,label,true,false,available)) return;
                if (mall.Filling) mapFocus = selectedBlock = mall.FillBlock;
                else
                {
                    int most = 0;
                    foreach (var pair in vacanciesByBlock)
                        if (pair.Value > most)
                        {
                            most = pair.Value;
                            mapFocus = selectedBlock = pair.Key;
                        }
                }
                page = TabletPage.Map;
            }

            void Mode(float x,string label,AutomaticLeasing mode)
            {
                if (DeviceKey(new(x,90,175,37),label,mall.LeasingMode==mode,false,mall.TabletLeasingSettings))
                    mall.SetLeasingMode(mode);
            }
        }

        private bool DrawLeaseCard(MallTenant t,int desk,float y,bool live)
        {
            var shop=t.Template;
            var kind=shop.Kind;
            bool ready=t.AtDestination;
            var bay=mall.FindVacantSlot(t);
            int score=mall.Demand.EffectiveScore(MallDemand.DemandLine(kind));
            Rounded(new Rect(215,y,642,108),Color.white,10);
            Rounded(new Rect(215,y+11,5,86),mall.BannerColor(kind),2);
            DrawTier(new(233,y+10,63,22),t);
            GUI.Label(new(308,y+10,154,22),$"Demand  {score}/{(score>5?10:5)}",leaseCaption);
            GUI.Label(new(233,y+32,224,46),shop.ShopName,leaseName);
            GUI.Label(new(233,y+77,224,22),shop.Category,deviceNote);

            if (!ready)
            {
                GUI.Label(new(473,y+33,370,42),t.Down ? "Getting back up" : "Heading to the office",keyDark);
                return false;
            }

            Rounded(new Rect(460,y+13,2,82),Soft,1);
            bool edit=live && !t.Down;
            GUI.Label(new(469,y+10,158,22),t.Countered ? "COUNTEROFFER" : t.RayAgreement ?
                "RAY DEAL" : "YOUR CUT",leaseSubhead);
            if (DeviceKey(new(477,y+37,39,33),"−",false,false,edit && t.DraftShare>MallPrototype.MinShare))
                return Submit(LeaseCommand.Lower);
            GUI.Label(new(517,y+37,62,33),$"{t.DraftShare}%",leaseCut);
            if (DeviceKey(new(580,y+37,39,33),"+",false,false,edit && t.DraftShare<MallPrototype.MaxNegotiatedShare))
                return Submit(LeaseCommand.Raise);
            GUI.Label(new(470,y+75,156,24),MallPrototype.Money(t.DraftCutCents)+" / sale",keyDark);

            string space=bay==null ? "No free bay" : t.OfferBay!=null ? "Reserved" : "Choose bay";
            if (DeviceKey(new(635,y+14,101,36),space,t.OfferBay!=null,false,edit && bay!=null))
                return Submit(LeaseCommand.Plan);
            if (DeviceKey(new(745,y+14,98,36),t.DraftShare>t.NegotiationLimit ? "Propose" : "Sign",
                true,false,edit && bay!=null && Time.unscaledTime >= signAfter[desk])) return Submit(LeaseCommand.Sign);
            if (DeviceKey(new(745,y+58,98,36),"Decline",false,false,edit))
                return Submit(LeaseCommand.Decline);
            if (bay!=null && leaseReceipts[desk]==null)
            {
                string label=bay.AnchorOnly ? "Big box" : bay.KioskOnly ? "Kiosk" : bay.FoodOnly ? "Stall" :
                    bay.SideFrontage!=null ? "Corner" : "Retail";
                GUI.Label(new(632,y+58,108,36),label,leaseSubhead);
            }
            if (leaseReceipts[desk]!=null)
                GUI.Label(new(632,y+58,108,36),leaseReceipts[desk],leaseSubhead);
            return false;

            bool Submit(LeaseCommand command)
            {
                leaseReceipts[desk]=null;
                bool done=mall.ManageOffer(t,command);
                if (done && command==LeaseCommand.Sign)
                    leaseReceipts[desk]=$"{shop.ShopName}   ·   Signed at {t.AgreedShare}%";
                else if (done && command==LeaseCommand.Decline)
                    leaseReceipts[desk]=shop.ShopName+"   ·   Declined";
                // A repeated click on Propose must not accept the tenant's new rate.
                else if (!done && command==LeaseCommand.Sign && t.Countered)
                    signAfter[desk]=Time.unscaledTime+.48f;
                else if (!done)
                    leaseReceipts[desk]="Try another bay";
                return true;
            }
        }
    }
}
