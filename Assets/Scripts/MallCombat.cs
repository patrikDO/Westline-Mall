using System.Collections.Generic;
using UnityEngine;
using static Westline.MallArt;

namespace Westline
{
    public sealed partial class MallPrototype
    {
        private readonly List<MallEnemy> hostiles = new();
        internal IReadOnlyList<MallEnemy> Hostiles => hostiles;
        internal IReadOnlyList<MallCustomer> Shoppers => visitors;
        internal MallEnemy ThiefBody => thief?.Enemy;
        internal int Health { get; private set; } = 100;
        private float nextSample, nextRage, nextMutant, nextStim, immuneUntil, lastHit = -20f;
        internal float StimRemaining => Mathf.Max(0, player.StimUntil - Time.time);
        internal float DamageFlash => Mathf.Clamp01(1f - (Time.time - lastHit) * 2.7f);
        private Transform stimDevice;
        private ShockInjector injector;
        private readonly Renderer[] stimCells = new Renderer[5];

        private bool SpecialistOffer(MallTenant t, out string label, out int cost)
        {
            label = null;
            cost = 0;
            if (t == null || t.Shop == null || !t.AtDestination || !leases.Contains(t) ||
                t.Shop.OnStrike || Phase is not (DayPhase.Ready or DayPhase.Trading) || Collecting ||
                t.Shop.Kind is not (ShopKind.Pharmacy or ShopKind.Outfitter)) return false;
            bool lab = t.Shop.Kind == ShopKind.Pharmacy;
            int level = lab ? progression.PharmacyLevel : progression.OutfitterLevel;
            if (level < 3)
            {
                cost = level == 1 ? 6500 : 12500;
                label = lab ? level == 1 ? "Level 2  ·  Mood trials" : "Level 3  ·  Mutation lab" :
                    level == 1 ? "Level 2  ·  Protective gear" : "Level 3  ·  Armor workshop";
                return progression.Tier >= level + 2;
            }
            label = lab ? "Buy Pulse stim" : "Buy body armor";
            cost = lab ? MallProgression.Recipe(PrototypeRecipe.Stim).PriceCents : 18000;
            return !(lab ? progression.StimOwned : progression.ArmorOwned);
        }

        private void AddSpecialistOptions(MallTenant owner)
        {
            if (owner.Shop.Kind is not (ShopKind.Pharmacy or ShopKind.Outfitter)) return;
            bool lab = owner.Shop.Kind == ShopKind.Pharmacy;
            int level = lab ? progression.PharmacyLevel : progression.OutfitterLevel;
            ActionInfo = $"Level {level}   ·   Your cut {owner.AgreedShare}%";
            if (SpecialistOffer(owner, out string label, out int price))
                Purchase(label, price, () => BuySpecialistUpgrade(owner));
            else if (level < 3) ActionInfo += $"   ·   Next at Tier {level + 2}";
            else if (lab ? progression.StimOwned : progression.ArmorOwned)
                ActionInfo += lab ? "   ·   Stim owned" : "   ·   Armored";
        }

        internal bool BuySpecialistUpgrade(MallTenant owner)
        {
            if (!SpecialistOffer(owner, out _, out int price) || CashCents < price) return false;
            CashCents -= price;
            if (owner.Shop.Kind == ShopKind.Pharmacy)
            {
                if (progression.PharmacyLevel < 3) progression.PharmacyLevel++;
                else { progression.StimOwned = true; EquipGadget(PrototypeRecipe.Stim); }
            }
            else if (progression.OutfitterLevel < 3) progression.OutfitterLevel++;
            else progression.ArmorOwned = true;
            RefreshProgression();
            RefreshLedger();
            SavePlanningCheckpoint();
            return true;
        }

        private void EquipStim()
        {
            if (stimDevice == null)
            {
                stimDevice = Group(player.View.transform, "Pulse stim", new(.141f,-.198f,.53f), -14f);
                stimDevice.localRotation *= Quaternion.Euler(18, 0, -14);
                art.Beveled(stimDevice, "Cuff", new(0,-.076f,-.102f), new(.108f,.118f,.245f),art.Navy);
                art.Beveled(stimDevice, "Grip", new(0,-.033f,-.043f),new(.113f,.108f,.107f),art.Skin[0]);
                art.Beveled(stimDevice, "Injector", Vector3.zero, new(.08f,.283f,.082f),art.Cream);
                art.Beveled(stimDevice, "Window",new(0,.055f,-.042f),new(.062f,.136f,.014f),art.Ink);
                for (int i=0; i<5; i++)
                    stimCells[i] = art.Beveled(stimDevice, "Dose",new(0,.007f+.024f*i,-.052f),new(.043f,.017f,.008f),art.Mint);
                art.Beveled(stimDevice, "Plunger",new(0,.149f,0),new(.084f,.03f,.087f),art.Coral);
                art.Beveled(stimDevice, "Cap",new(0,-.152f,0),new(.062f,.029f,.062f),art.Teal);
                Block(stimDevice,"Cross",new(0,-.112f,-.042f),new(.039f,.011f,.006f),art.Coral);
                Block(stimDevice,"Cross",new(0,-.112f,-.042f),new(.011f,.039f,.006f),art.Coral);
            }
            injector ??= new ShockInjector(stimDevice,art);
            injector.Display(ShockDose,GoldDose,1-Mathf.Clamp01(TimeLeft(nextStim)/45f));
            stimDevice.gameObject.SetActive(true);
        }

        internal bool UseStim()
        {
            if (IsPaused || EquippedGadget != PrototypeRecipe.Stim || Time.time < nextStim) return false;
            Health = Mathf.Min(100, Health + 45);
            player.StimUntil = Time.time + 14f;
            nextStim = Time.time + 45f;
            DischargeStim();
            return true;
        }

        internal void HurtPlayer(int amount)
        {
            if (IsPaused || PatchShield || Time.time < immuneUntil) return;
            if (amount > 0 && SpendWarranty()) return;
            lastHit = Time.time;
            immuneUntil = Time.time + 1.1f;
            if (NightActive && Overtime)
            {
                // Enemy attacks can be mid-iteration. Retire the wave after the loop.
                overtimeHit=true;
                return;
            }
            if (ActiveLunch == Lunch.Club) amount = (amount + 1) / 2;
            int damage = progression.ArmorOwned ? amount / 2 : amount;
            Health = Mathf.Max(0, Health - damage);
            if (damage > 0 && Health <= 30 && Phase == DayPhase.Trading && PatchReady)
            {
                ReleasePatch(true);
                return;
            }
            if (SodaActive) soda.Spilled = true;
            if (Health > 0) return;
            if (ModelsFighting) modelDefeat = true;
            if (OutbreakLive) outbreakDefeat = true;
            HolsterGadget();
            if (SodaActive || BlackoutActive || TillActive || Invaded) ReturnToExpo("Knocked flat!");
            else player.RestoreCheckpointPose(office.MeetingSpot.position, 180, 0);
            Health = 60;
            immuneUntil = Time.time + 6f;
        }

        internal bool HitPerson(MallPersonVisual person, Vector3 impulse, bool blast, int foamDamage=0)
        {
            if (!person.TryGetComponent<MallEnemy>(out var enemy)) return person.KnockBack(impulse);
            int damage = foamDamage>0 ? foamDamage : blast ? 80 : (StimRemaining > 0 ? 65 : 25) + (WornCharm == PocketPal.Bonk ? 15 : 0);
            if (blast && ArcRank == 3) damage += 30;
            if (!blast && foamDamage==0 && ActiveLunch == Lunch.Noodles) damage += 25;
            return HitEnemy(enemy, damage, impulse, blast);
        }

        private bool HitEnemy(MallEnemy enemy, int damage, Vector3 impulse, bool launch)
        {
            if (!enemy.Hit(damage, impulse, launch)) return false;
            if (enemy.Out && WornCharm == PocketPal.Toast) Health = Mathf.Min(100, Health + 10);
            if (enemy.Kind == HostileKind.Thief && enemy.Out && ActiveThief?.Stop(impulse) == true)
                StopThief(false);
            return true;
        }

        private void SchedulePharmacy()
        {
            nextSample = Time.time + 12;
            nextRage = Time.time + 34;
            nextMutant = Time.time + 52;
            Health = 100;
        }

        internal void TryHappySample(MallCustomer customer)
        {
            if (leases.Count < 2 || SecondsRemaining < 22 || Phase != DayPhase.Trading) return;
            int first = Random.Range(0, leases.Count);
            for (int i = 0; i < leases.Count; i++)
            {
                var shop = leases[(first + i) % leases.Count].Shop;
                if (shop.Kind != ShopKind.Pharmacy && customer.ExtraStop(shop)) break;
            }
        }

        internal MallCustomer NearestVictim(Vector3 pos, MallCustomer except, bool sample = false)
        {
            MallCustomer best = null;
            float distance = sample ? 23f * 23f : 18f * 18f;
            foreach (var v in visitors)
            {
                if (v == null || v == except || !v.CanReact || sample && !v.CanSample) continue;
                float d = (pos - v.transform.position).sqrMagnitude;
                if (d >= distance) continue;
                best = v;
                distance = d;
            }
            return best;
        }

        private void UpdatePharmacy()
        {
            int level = progression.PharmacyLevel;
            if (SecondsRemaining < 20 || Time.time < nextSample &&
                (level < 2 || Time.time < nextRage) && (level < 3 || Time.time < nextMutant)) return;
            var lab = leases.Find(t => t.Shop.Kind == ShopKind.Pharmacy && !t.Shop.OnStrike);
            if (lab == null)
            {
                nextSample = Time.time + 5;
                nextRage = Mathf.Max(nextRage, Time.time + 6);
                nextMutant = Mathf.Max(nextMutant, Time.time + 9);
                return;
            }
            var door = lab.Bay.Frontage;
            if (level >= 3 && Time.time >= nextMutant)
            {
                nextMutant = Time.time + Random.Range(62f, 86f);
                var mutant = MallEnemy.Spawn(layout, art, door.position - door.forward, HostileKind.Mutant);
                if (mutant != null)
                {
                    hostiles.Add(mutant);
                    ShowIncident("Lab escape", lab);
                }
            }
            if (level >= 2 && Time.time >= nextRage)
            {
                var victim = NearestVictim(door.position, null, true);
                nextRage = Time.time + (victim == null ? 3f : Random.Range(44f, 64f));
                if (victim != null)
                {
                    victim.StartRage();
                    hostiles.Add(MallEnemy.Bind(victim.Body, HostileKind.Angry, layout, victim));
                    ShowIncident("Angry shopper", lab);
                }
            }
            if (Time.time >= nextSample)
            {
                var visitor = NearestVictim(door.position, null, true);
                nextSample = Time.time + (visitor == null ? 3f : Random.Range(15f, 24f));
                if (visitor != null) TryHappySample(visitor);
            }
        }

        private bool modelDefeat;

        private void UpdateCombat()
        {
            if (stimDevice != null && stimDevice.gameObject.activeSelf)
            {
                float charge = 1f - Mathf.Clamp01((nextStim - Time.time) / 45f);
                for (int i = 0; i < stimCells.Length; i++)
                    stimCells[i].sharedMaterial = charge * 5 < i + 1 ? art.Teal :
                        GoldDose ? art.BannerGold : ShockDose ? art.Leaf : art.Mint;
                injector.Display(ShockDose,GoldDose,charge);
                stimDevice.localPosition = new(.141f, -.198f + .04f * Mathf.Clamp01((StimRemaining - 13.4f) * 1.67f),.53f);
            }
            if (VaultActive)
            {
                vaultGate.Animate();
                TickCoinTrap();
            }
            UpdateFreight();
            if (NightActive) UpdateNight();
            if (ArcWatch) UpdateArcWatch();
            can?.AnimateBurst();
            AnimateDucks();
            UpdateDuckpin();
            AnimateBumper();
            UpdatePatch();
            if (Phase == DayPhase.Trading) UpdatePharmacy();
            if (!modelDefeat) UpdateModels();
            if (!outbreakDefeat) UpdateOutbreak();
            for (int i = hostiles.Count - 1; i >= 0; i--)
            {
                var enemy = hostiles[i];
                if (enemy != null && (Phase == DayPhase.Trading || NightActive) && enemy.Tick(this)) continue;
                if (enemy != null && !enemy.Out && enemy.Kind == HostileKind.Model) modelDefeat = true;
                if (enemy != null && enemy.Carrier && !enemy.Out) outbreakDefeat = true;
                if (enemy != null && enemy.Kind == HostileKind.Vault) FinishVault(enemy,false);
                if (enemy != null) enemy.Retire();
                hostiles.RemoveAt(i);
            }
            // Finish after the iteration so a final hit cannot invalidate the enemy list.
            if (modelDefeat)
            {
                modelDefeat = false;
                EndModelFight("Out of action   ·   Retry");
            }
            if (outbreakDefeat) StopOutbreak("Out of action   ·   Retry");
            if (overtimeHit && NightActive) ReturnToExpo("Hit!");
            else if (DefendingDuck && DuckHealth <= 0) EndNight(false);
        }

        internal bool CombatScreen(Vector3 head, out Vector3 screen, bool checkCover=true)
        {
            var camera = player.View;
            screen = camera.WorldToViewportPoint(head);
            return screen.z > .15f && screen.z < 30f && screen.x > 0 && screen.x < 1 && screen.y > 0 && screen.y < 1 &&
                (!checkCover || !Physics.Linecast(camera.transform.position, head, 1 << 0, QueryTriggerInteraction.Ignore));
        }
    }

    public sealed partial class MallHud
    {
        private GUIStyle keyBoss, keySeller, shieldText;
        private bool ShowHealth => mall.WarrantyReady || mall.WarrantyBlocked || mall.PatchShield || mall.PatchReady && mall.Phase == MallPrototype.DayPhase.Trading ||
            mall.TillActive || mall.Health < 100 || mall.SodaActive || mall.BlackoutActive || mall.Hostiles.Count > 0 ||
            mall.Progression.ArmorOwned || mall.StimRemaining > 0;

        // Reserve the whole tag, including the health bar and any Warranty shield.
        // Keep each marker aligned with its target, stacking upwards in a crowd.
        private readonly List<Rect> combatTags = new(12);
        private void PlaceCombatTag(ref float x,ref float top,float span,float above,float width,float height)
        {
            x=Mathf.Clamp(x,span*.5f+4,width-span*.5f-4);
            float clockCenter = width*.5f + (width<880 ? 0 : 49);
            float minY = Mathf.Abs(x-clockCenter) < 147+span*.5f ? (width<880 ? 208 : 87) : 4;
            if (x<348+span*.5f || x>width-247-span*.5f) minY=Mathf.Max(minY,151);
            var box = new Rect(x-span*.5f,Mathf.Clamp(top-above,minY,height-above-12),span,above+10);
            var natural = box;
            bool rising=true;
            // A move clears at least one marker. Switch direction once at the clock.
            for(int pass=0;pass<=combatTags.Count*2+1;pass++)
            {
                int i=0;
                while(i<combatTags.Count && !box.Overlaps(combatTags[i])) i++;
                if(i==combatTags.Count) break;
                var other=combatTags[i];
                box.y=rising ? other.yMin-box.height-2 : other.yMax+2;
                if(box.y<minY) { box=natural; rising=false; }
                if(box.yMax>height) { box=natural; break; }
            }
            combatTags.Add(box);
            top=box.y+above;
        }

        private void DrawCombat(float width, float height, float y)
        {
            var danger = new Color(1f, .32f, .24f);
            if (mall.DamageFlash > 0)
                Paint(new Rect(0, 0, width, height), new Color(.94f,.12f,.08f,mall.DamageFlash * .27f));

            if (ShowHealth)
            {
                bool armored = mall.Progression.ArmorOwned;
                float left = width - 222;
                Rounded(new Rect(left, y, 198, 26), Ink, 5);
                if (armored)
                {
                    Rounded(new Rect(left + 9, y + 5, 14, 13), new Color(.44f,.79f,1f), 3);
                    Paint(new Rect(left + 13, y + 18, 6, 2), new Color(.44f,.79f,1f));
                }
                else
                {
                    Paint(new Rect(left + 10, y + 11, 12, 4), Mint);
                    Paint(new Rect(left + 14, y + 7, 4, 12), Mint);
                }
                bool drone = mall.PatchShield || mall.PatchReady && mall.Phase == MallPrototype.DayPhase.Trading;
                bool insured = mall.WarrantyReady || mall.WarrantyBlocked;
                if (insured)
                {
                    var badge = new Rect(left+29,y+4,48,18);
                    Rounded(badge,AlphaBlue,5);
                    GUI.Label(badge,mall.WarrantyReady ? "1 HIT" : "BLOCK",shieldText ??= Centered(11,Night));
                }
                float length = (drone ? 96f : 120f) - (insured ? 50 : 0);
                float healthStart = left + (insured ? 82 : 32);
                Rounded(new Rect(healthStart,y + 9,length,8), Tile,4);
                Rounded(new Rect(healthStart,y + 9,length * mall.Health / 100f,8), mall.Health > 30 ? Mint : danger,4);
                if (drone)
                {
                    var color = mall.GoldPatch ? Brass : Mint;
                    Rounded(new Rect(left+137,y+6,18,14),color,4);
                    Rounded(new Rect(left+140,y+9,12,8),Night,2);
                    Paint(new Rect(left+142,y+11,2,4),color);
                    Paint(new Rect(left+148,y+11,2,4),color);
                    if (mall.PatchShield)
                        Rounded(new Rect(healthStart,y+20,length*mall.ShieldFraction,3),color,1);
                }
                GUI.Label(new Rect(left + 162,y,34,26), mall.Health.ToString(), caption);
            }
            DrawNight(width);
            DrawClubMarkers(width,height);
            DrawDogTag(width,height);
            combatTags.Clear();
            Enemy(mall.ThiefBody);
            foreach (var enemy in mall.Hostiles) Enemy(enemy);
            foreach (var v in mall.Shoppers)
            {
                if (v == null || v.HappyUntil <= Time.time && v.SavedLunchUntil <= Time.time ||
                    !mall.CombatScreen(v.Body.HeadPosition + Vector3.up * (v.WearingToy ? .78f : .29f), out var point)) continue;
                var mark = new Vector2(width * point.x, height * (1 - point.y) + 2 * Mathf.Sin(Time.time * 5));
                if (v.SavedLunchUntil > Time.time && !v.Body.Down)
                {
                    Rounded(new Rect(mark.x-68,mark.y-13,136,26), Night, 7);
                    GUI.Label(new Rect(mark.x-55,mark.y-12,119,24), "Five-second rule!", caption);
                }
                else if (v.HappyUntil > Time.time) Face(mark, false);
            }

            void Enemy(MallEnemy enemy)
            {
                if (enemy == null || !mall.CombatScreen(enemy.Head + Vector3.up * (enemy.Kind == HostileKind.Vault ? .54f : .18f), out var point)) return;
                float x = point.x * width, top = height * (1 - point.y);
                if (enemy.Out)
                {
                    if (!enemy.GetComponent<MallPersonVisual>().Down) return;
                    for (int i = 0; i < 3; i++)
                    {
                        float a = Time.time * 4.5f + i * 2.0944f;
                        Vector2 star = new(x + 20f*Mathf.Cos(a), top - 9 + 6f*Mathf.Sin(a));
                        var old = GUI.matrix;
                        GUI.matrix = RotateHud(old, star, Time.time * 124f);
                        Paint(new Rect(star.x - 5, star.y - 1.5f, 10, 3), Brass);
                        Paint(new Rect(star.x - 1.5f, star.y - 5, 3, 10), Brass);
                        GUI.matrix = old;
                    }
                    return;
                }
                float length = Mathf.Clamp(94 - point.z * 3, 38, 82);
                bool covered = enemy.Coverage > 0;
                bool wired = mall.WireLock(enemy);
                string cue=enemy.Carrier ? (enemy.Runner ? "SPRINTER" : "BRUTE") :
                    enemy.Kind == HostileKind.Vault ? "VAULT RUNNER" :
                    enemy.SellingWarranty ? (mall.MesmerizerEquipped ? "STEAL SHIELD" : "WARRANTY") :
                    enemy.Sticker != null ? "TAGGER" : !enemy.Foreman ? null : enemy.SlamLeft<=0 ? "FLOOR BOSS" :
                    wired ? "RIGHT CLICK!" : mall.CanCounterSlam ? "DODGE OR SLAM" : "DODGE!";
                float labelWidth = cue == null ? 0 : enemy.Carrier ? 94 : cue=="TAGGER" ? 74 : cue=="FLOOR BOSS" || cue=="WARRANTY" ? 108 : 134;
                float above = cue!=null ? (covered?41:33) : enemy.Kind==HostileKind.Angry ? 30 : enemy.Runner ? 24 : 8;
                PlaceCombatTag(ref x,ref top,Mathf.Max(length+(wired?17:5),labelWidth)+4,above,width,height);
                float start = x - length / 2;
                if (wired)
                {
                    Color tint = mall.GoldWire ? Brass : MallDevices.Aqua;
                    for (int side=-1; side<=1; side+=2)
                    {
                        float edge=x+side*(length/2+6);
                        Rounded(new Rect(edge-2,top-7,4,16),Night,2);
                        Rounded(new Rect(edge-1,top-6,2,14),tint,1);
                        Rounded(new Rect(edge-1+(side<0?0:-6),top+6,8,2),tint,1);
                    }
                }
                Rounded(new Rect(start - 2,top - 4,length + 4,10), Night,3);
                Rounded(new Rect(start,top - 2,length * enemy.Health / enemy.Maximum,6),danger,2);
                if (covered)
                {
                    Rounded(new Rect(start-2,top-12,length+4,9),Night,3);
                    Rounded(new Rect(start,top-10,length*enemy.CoverageFraction,5),enemy.ShieldFlash ? Cream : AlphaBlue,2);
                }
                if (cue!=null)
                {
                    var label=new Rect(x-labelWidth*.5f,top-above,labelWidth,24);
                    Rounded(label,Night,5);
                    GUI.Label(label,cue,enemy.SellingWarranty ? (keySeller ??= Centered(13,AlphaBlue)) :
                        (keyBoss ??= Centered(13,Brass)));
                }
                if (enemy.Runner && !enemy.Carrier) Diamond(new Vector2(x,top-14),Brass);
                if (enemy.Kind == HostileKind.Angry) Face(new Vector2(x, top - 18), true);
            }

            void Face(Vector2 pos, bool angry)
            {
                float x = pos.x, top = pos.y;
                Rounded(new Rect(x - 11,top - 11,22,22),Night,11);
                Rounded(new Rect(x - 10,top - 10,20,20),angry ? danger : Brass,10);
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    Paint(new Rect(x + sign * 4 - 1,top - 4,2,3),Night);
                    if (angry) Paint(new Rect(x + sign * 3 - 1,top - 3,2,2),Night);
                    Paint(new Rect(x + sign * 4 - 1,top + (angry ? 4 : 2),2,2),Night);
                }
                Paint(new Rect(x - 3,top + (angry ? 3 : 4),6,2),Night);
            }
        }
    }
}
