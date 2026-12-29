using UnityEngine;

namespace Westline
{
    internal sealed partial class MallEnemy
    {
        private MallEnemy seller, client;
        private int shieldHP, shieldMax;
        private float shieldFlash;
        internal int Coverage => !Out && seller != null && seller.Dangerous ? shieldHP : 0;
        internal float CoverageFraction => Coverage > 0 ? (float)shieldHP / shieldMax : 0f;
        internal bool SellingWarranty => client != null && client.Coverage > 0;
        internal bool ShieldFlash => Time.time < shieldFlash;

        internal void SellWarranty(MallEnemy target, int hp, int maximum, MallArt art)
        {
            client = target;
            target.seller = this;
            target.shieldHP = hp;
            target.shieldMax = maximum;
            WarrantyRig.Attach(this,visual,target,art);
        }

        // All sources of damage spend the same finite shield, including friendly
        // gadgets, the sweeper and attacks that strike both ends of the link.
        private int AbsorbDamage(int amount)
        {
            int absorbed = Mathf.Min(Coverage,amount);
            if (absorbed <= 0) return amount;
            shieldHP -= absorbed;
            shieldFlash = Time.time + .22f;
            return amount - absorbed;
        }

        internal bool TransferWarranty()
        {
            if (!SellingWarranty) return false;
            client.shieldHP = 0;
            return true;
        }
    }

    public sealed partial class MallPrototype
    {
        internal const int WarrantyBlocks = 4;
        private static int WarrantyStrength(int wins) => wins >= 8 ? 160 : 90;
        internal bool WarrantyReady { get; private set; }
        private float warrantyBlockedUntil;
        internal bool WarrantyBlocked => Time.time < warrantyBlockedUntil;

        private bool StealWarranty(MallEnemy target)
        {
            if (!ModelsFighting || !target.TransferWarranty()) return false;
            WarrantyReady = true;
            return true;
        }

        private bool SpendWarranty()
        {
            if (!WarrantyReady || Phase != DayPhase.Trading) return false;
            WarrantyReady = false;
            warrantyBlockedUntil = Time.time + .85f;
            immuneUntil = Time.time + 1.1f;
            return true;
        }

        private Vector3 WarrantySpawn()
        {
            // Approach on the opposite side of the kiosk to the Tagger.
            var heading = PlayerHeading;
            var forward = Mathf.Abs(heading.z) >= Mathf.Abs(heading.x) ?
                (heading.z >= 0 ? Vector3.forward : Vector3.back) :
                (heading.x >= 0 ? Vector3.right : Vector3.left);
            return ModelCenter + forward*11.5f + Vector3.Cross(Vector3.up,forward)*(ModelRound==2 ? 4.5f : -4.5f);
        }

        private static bool ValidWarranty(ModelRun run, int wins)
        {
            int sellers = 0, clients = 0;
            foreach (var foe in run.Enemies)
            {
                if (foe == null || foe.Coverage < 0 || foe.Coverage > WarrantyStrength(wins)) return false;
                if (foe.WarrantySeller)
                {
                    if (foe.Boss || foe.Tagger || foe.Coverage != 0) return false;
                    sellers++;
                }
                if (foe.Coverage > 0)
                {
                    if (foe.Tagger || foe.Boss != (run.DoubleDown || run.Round==3)) return false;
                    clients++;
                }
            }
            return clients == sellers && (clients == 0 ||
                clients == 1 && wins >= WarrantyBlocks && run.Round >= 2);
        }
    }
}
