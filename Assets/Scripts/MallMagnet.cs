using System.Collections.Generic;
using UnityEngine;

namespace Westline
{
    public sealed partial class MallPrototype
    {
        private readonly HashSet<string> collectedCoins=new();
        private readonly List<Transform> coins=new(16);
        private readonly List<Vector3> coinPoints=new(16);
        private float nextCoinScan,coinReceiptUntil;
        private int coinReceipt;
        private AudioSource coinSpeaker;
        private AudioClip coinSound;
        private Transform pickup;
        private Vector3 pickupPoint;
        private float pickupAt=-1;
        private Vector3 lastScanPos;
        private bool hasCoinPosition;
        private int CoinValue => GoldMagnet ? 300 : 200;
        internal bool ShowCoinBonus => Time.time<coinReceiptUntil;
        internal string CoinNotice => "Magnet   +"+Money(coinReceipt);
        internal string MagnetSummary => $"{Money(CoinValue)} per shop   /   Walk past a door after a sale";
        internal IReadOnlyList<Vector3> CoinPoints => coinPoints;
        private MallTenant coinTarget;
        private Vector3 coinDoor;
        internal int CoinsToday => collectedCoins.Count;

        private void CaptureCoins(MallCheckpoint save)
        {
            if(!Magnet) return;
            save.Magnet=true;
            save.GoldMagnet=GoldMagnet;
            save.CollectedCoins=new string[collectedCoins.Count];
            collectedCoins.CopyTo(save.CollectedCoins);
        }

        private void RestoreCoins(MallCheckpoint save)
        {
            if (!ArcWatch || !save.Magnet) return;
            Magnet=true;
            GoldMagnet=save.GoldMagnet;
            if (save.CollectedCoins==null || Phase!=DayPhase.Trading) return;
            foreach(var id in save.CollectedCoins)
                if (!string.IsNullOrEmpty(id)) collectedCoins.Add(id);
        }

        private void ResetCoins()
        {
            collectedCoins.Clear();
            coinPoints.Clear();
            coinTarget=null;
            if (tracking==MapDestination.Coins) tracking=MapDestination.None;
            foreach(var coin in coins) coin.gameObject.SetActive(false);
            nextCoinScan=coinReceiptUntil=0;
            hasCoinPosition=false;
            if (pickup!=null) pickup.gameObject.SetActive(false);
        }

        private void UpdateMagnet()
        {
            if(!Magnet) return;
            if (Phase!=DayPhase.Trading)
            {
                if (hasCoinPosition) ResetCoins();
                return;
            }
            if(Time.time>=nextCoinScan)
            {
                nextCoinScan=Time.time+.08f;
                ScanShopCoins();
            }
            if (pickup!=null && pickup.gameObject.activeSelf)
            {
                float u=(Time.time-pickupAt)/.34f;
                if (u>=1) pickup.gameObject.SetActive(false);
                else
                {
                    var camera=player.View.transform;
                    Vector3 pocket=camera.TransformPoint(new Vector3(.17f,-.17f,.5f));
                    pickup.position=Vector3.Lerp(pickupPoint,pocket,u)+Vector3.up*(.34f*Mathf.Sin(u*Mathf.PI));
                    pickup.localScale=Vector3.one*(.49f*(1-u));
                    pickup.rotation=camera.rotation*Quaternion.Euler(0,360*u,-22*u);
                }
            }
            for(int i=0;i<coinPoints.Count;i++)
            {
                var obj=coins[i];
                float t=Time.time+i*.41f;
                obj.position=coinPoints[i]+Vector3.up*(1.1f+.092f*Mathf.Sin(t*3));
                obj.rotation=Quaternion.Euler(0,t*112,8);
            }
        }

        private void ScanShopCoins()
        {
            coinPoints.Clear();
            var pos=PlayerPosition;
            var travel=pos-lastScanPos;
            // Swept pickups work on a scooter. Do not collect along a teleport.
            float length=travel.sqrMagnitude;
            bool sweep=hasCoinPosition && length is >.01f and <100;
            int earned=0;
            float closest=float.PositiveInfinity;
            MallTenant next=null;
            Vector3 goal=default;
            var keep=tracking==MapDestination.Coins ? coinTarget : null;
            foreach(var t in leases)
            {
                if (t.Shop==null || t.Bay==null || t.Shop.CompletedSales<1 || collectedCoins.Contains(t.TenantId)) continue;
                Transform front=t.Bay.Frontage, side=t.Bay.SideFrontage;
                int before=coinPoints.Count;
                if(!Door(front) && !Door(side))
                {
                    Consider(t,front);
                    if(side!=null) Consider(t,side);
                    continue;
                }
                if(coinPoints.Count>before) coinPoints.RemoveAt(before);
                collectedCoins.Add(t.TenantId);
                earned+=CoinValue;
            }
            coinTarget=next;
            coinDoor=goal;
            if(next==null && tracking==MapDestination.Coins) tracking=MapDestination.None;
            lastScanPos=pos;
            hasCoinPosition=true;
            for(int i=0;i<coinPoints.Count;i++)
            {
                if (i>=coins.Count)
                    coins.Add(TillStage.MintCoin(transform,art,.49f));
                if(!coins[i].gameObject.activeSelf) coins[i].gameObject.SetActive(true);
            }
            for(int i=coinPoints.Count;i<coins.Count;i++)
                if(coins[i].gameObject.activeSelf) coins[i].gameObject.SetActive(false);
            if(earned==0) return;
            coinReceipt=ShowCoinBonus ? coinReceipt+earned : earned;
            coinReceiptUntil=Time.time+1.9f;
            CashCents+=earned;
            RefreshLedger();
            RingCoin();

            void Consider(MallTenant shop,Transform door)
            {
                var at=door.position-door.forward*1.15f;
                at.y=0;
                float d=(at-pos).sqrMagnitude;
                if(shop==keep && (at-coinDoor).sqrMagnitude<.1f) d=-1;
                if(d>=closest) return;
                closest=d;
                goal=at;
                next=shop;
            }

            bool Door(Transform door)
            {
                if(door==null) return false;
                var at=door.position-door.forward*1.15f;
                at.y=0;
                if((at-pos).sqrMagnitude>24*24) return false;
                var from=sweep ? lastScanPos+travel*Mathf.Clamp01(Vector3.Dot(at-lastScanPos,travel)/length) : pos;
                if ((at-from).sqrMagnitude<=3.2f*3.2f &&
                    !Physics.Linecast(from+Vector3.up,at+Vector3.up,1,QueryTriggerInteraction.Ignore))
                {
                    var start=at+Vector3.up*1.1f;
                    if (Vector3.Dot(start-player.View.transform.position,player.View.transform.forward)>.8f)
                    {
                        if (pickup==null) pickup=TillStage.MintCoin(transform,art,.49f);
                        pickupPoint=start;
                        pickupAt=Time.time;
                        pickup.gameObject.SetActive(true);
                    }
                    return true;
                }
                if (coinPoints.Count<24) coinPoints.Add(at);
                return false;
            }
        }

        private void RingCoin()
        {
            if(coinSpeaker==null)
            {
                coinSpeaker=gameObject.AddComponent<AudioSource>();
                coinSpeaker.playOnAwake=false;
                coinSpeaker.volume=.26f;
                var data=new float[6048];
                for(int i=0;i<data.Length;i++)
                {
                    float t=i/24000f;
                    data[i]=Mathf.Sin(2*Mathf.PI*t*(i<1440?900:1350))*Mathf.Exp(-14*(i<1440?t:t-.06f));
                }
                coinSound=AudioClip.Create("Coin magnet",data.Length,1,24000,false);
                coinSound.SetData(data,0);
                coinSpeaker.clip=coinSound;
            }
            coinSpeaker.Play();
        }
    }
}
