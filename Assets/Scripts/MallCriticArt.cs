using UnityEngine;
using static Westline.MallArt;

namespace Westline
{
    public sealed partial class MallPrototype
    {
        private readonly Transform[] pressHats=new Transform[2];
        private readonly Transform[] sides=new Transform[LunchMenu.Count+1];
        private Transform pressFlag, sidePlate, tastingCircle;
        private Collider pressTarget;
        private TextMesh pressName;
        private float flagUntil;
        private bool plated;
        private MallCustomerSeat servedAt;

        internal Transform PressHat(Transform head,bool reviewer)
        {
            int index=reviewer ? 1 : 0;
            if (pressHats[index]==null)
            {
                var top=pressHats[index]=Group(transform,reviewer ? "Press beret" : "Reader visor",Vector3.zero);
                Shape(PrimitiveType.Cylinder,top,"Band",Vector3.zero,new(.44f,.036f,.44f),art.Ink);
                if (reviewer)
                {
                    var hat=Shape(PrimitiveType.Sphere,top,"Raspberry wool",new(-.032f,.062f,0),new(.595f,.178f,.553f),art.Coral);
                    hat.transform.localRotation=Quaternion.Euler(0,0,9);
                    Shape(PrimitiveType.Sphere,top,"Button",new(-.036f,.148f,0),new(.066f,.059f,.066f),art.BannerGold);
                    var badge=Group(top,"Press badge",new(-.08f,.113f,.205f),180);
                    badge.localRotation*=Quaternion.Euler(0,0,-14);
                    Block(badge,"Card",Vector3.zero,new(.222f,.116f,.014f),art.Cream);
                    var title=art.Lettering(badge,"PRESS",new(0,0,-.009f),.009f,art.Ink.color);
                    MallOffice.Fit(title,.203f,.083f);
                }
                else
                {
                    Shape(PrimitiveType.Cylinder,top,"Cap",new(0,.044f,0),new(.45f,.042f,.45f),art.Mustard);
                    Shape(PrimitiveType.Cylinder,top,"Brim",new(0,0,.19f),new(.38f,.013f,.35f),art.BannerGold);
                    Block(top,"Bookmark",new(0,.05f,.227f),new(.081f,.097f,.014f),art.Cream);
                }
                art.BatchFixtures(top);
                top.gameObject.SetActive(false);
            }
            var cap=Instantiate(pressHats[index],head,false);
            cap.localPosition=new(0,.454f,0);
            cap.gameObject.SetActive(true);
            return cap;
        }

        // The award is attached to the staff order sign, clear of the public register and its queue.
        private void AddBiteAward(MallShop shop)
        {
            const string title="Kit's pick";
            if (!Delivers(LunchMenu.Special(shop.Kind)) || shop.transform.Find(title)!=null) return;
            var ribbon=Group(shop.transform,title,new(-3.92f,2.901f,-.26f));
            art.Beveled(ribbon,"Gold edge",Vector3.zero,new(1.99f,.718f,.111f),art.BannerGold);
            art.Beveled(ribbon,"Enamel",new(0,0,-.063f),new(1.917f,.648f,.036f),art.Navy);
            MallOffice.Fit(art.Lettering(ribbon,"KIT'S PICK",new(0,-.167f,-.093f),.035f,art.Cream.color),1.58f,.166f);
            for(int i=-1;i<=1;i++)
            {
                var star=Group(ribbon,"Star",new(i*.498f,.118f,-.097f));
                void Bar(float x,float y,float w,float h) =>
                    Block(star,"Gold leaf",new(x,y,0),new(w,h,.015f),art.BannerGold);
                Bar(0,.116f,.05f,.054f);
                Bar(0,.066f,.097f,.05f);
                Bar(0,.016f,.31f,.05f);
                Bar(0,-.034f,.202f,.05f);
                Bar(-.07f,-.084f,.079f,.05f);
                Bar(.07f,-.084f,.079f,.05f);
            }
            art.BatchFixtures(ribbon,releaseWithScope:true);
        }

        private void ShowPressMarker()
        {
            if (pressFlag==null)
            {
                pressFlag=Group(transform,"Daily Bite",Vector3.zero);
                art.Beveled(pressFlag,"Gold trim",Vector3.zero,new(1.39f,.36f,.065f),art.BannerGold);
                art.Beveled(pressFlag,"Byline",new(0,0,-.037f),new(1.33f,.302f,.02f),art.Navy);
                pressName=art.Lettering(pressFlag,"KIT CRUMB",new(0,0,-.053f),.037f,new Color(1,.92f,.75f));
                pressTarget=pressFlag.gameObject.AddComponent<BoxCollider>();
                ((BoxCollider)pressTarget).size=new(1.4f,.36f,.1f);
                pressTarget.isTrigger=true;
                tastingCircle=Group(transform,"Sample pickup",Vector3.zero);
                Trace(tastingCircle,art,.94f,MallDevices.Amber,.058f);
                Trace(tastingCircle,art,.82f,MallDevices.Aqua,.021f);
            }
            flagUntil=0;
            pressTarget.enabled=true;
            pressFlag.gameObject.SetActive(true);
            SetByline("KIT CRUMB");
            UpdateReviewArt();
        }

        private void SetByline(string text)
        {
            pressName.text=text;
            MallOffice.Fit(pressName,1.18f,.24f);
        }

        private void ShowSide()
        {
            int i=(int)paper.Pairing;
            if (sides[i]==null)
            {
                var tray=sides[i]=Group(transform,"Kit's sample",Vector3.zero);
                art.Beveled(tray,"Side plate",Vector3.zero,new(.318f,.031f,.26f),art.BannerGold);
                art.Beveled(tray,"Liner",new(0,.017f,0),new(.304f,.009f,.248f),art.Ink);
                if (i==0 || paper.Pairing==Lunch.Coffee)
                {
                    Shape(PrimitiveType.Cylinder,tray,"Cup",new(0,.105f,0),new(.123f,.085f,.123f),i==0 ? art.BannerIce : art.Cream);
                    Shape(PrimitiveType.Cylinder,tray,"Lid",new(0,.197f,0),new(.131f,.009f,.131f),art.Teal);
                    Block(tray,"Straw",new(.012f,.239f,.01f),new(.011f,.088f,.011f),art.Coral);
                }
                else MallFixtures.MakeDish(tray,art,LunchMenu.Dish(paper.Pairing).Kind,Vector3.up*.023f);
                var marker=Group(tray,"Reserved",new(.111f,.105f,.071f),-10);
                Block(marker,"Stick",Vector3.zero,new(.007f,.18f,.007f),art.Bronze);
                Block(marker,"Flag",new(-.04f,.066f,0),new(.097f,.052f,.004f),art.Coral);
                var label=art.Lettering(marker,"KIT",new(-.04f,.066f,-.004f),.005f,Color.white);
                MallOffice.Fit(label,.075f,.038f);
                art.BatchFixtures(tray);
            }
            sidePlate=sides[i];
            sidePlate.SetParent(player.View.transform,false);
            sidePlate.localScale=Vector3.one*.79f;
            sidePlate.localPosition=new(-.305f,-.245f,.612f);
            sidePlate.localRotation=Quaternion.Euler(-14,14,0);
            sidePlate.gameObject.SetActive(true);
            plated=false;
        }

        private void EndReviewArt(int score)
        {
            if (pressFlag!=null)
            {
                flagUntil=score>0 ? Time.time+4.9f : 0;
                pressTarget.enabled=false;
                tastingCircle.gameObject.SetActive(false);
                pressFlag.gameObject.SetActive(score>0);
                if (score>0) SetByline(score==1 ? "ONE STAR" : score==2 ? "TWO STARS" : "THREE STARS");
            }
            if (sidePlate==null) return;
            sidePlate.SetParent(transform,false);
            plated=score>=2 && critic!=null && critic.AtLunch;
            sidePlate.gameObject.SetActive(plated);
            if (!plated) return;
            servedAt=critic.DiningSeat;
            sidePlate.localScale=Vector3.one*.87f;
            sidePlate.SetPositionAndRotation(servedAt.transform.TransformPoint(new(.403f,.81f,1.28f)),
                servedAt.transform.rotation*Quaternion.Euler(0,180,0));
        }

        private void UpdateReviewArt()
        {
            if (pressFlag==null) return;
            if (pressFlag.gameObject.activeSelf)
            {
                if (critic==null || !critic.Reviewer || !ReviewingFood && Time.time>=flagUntil)
                    pressFlag.gameObject.SetActive(false);
                else
                {
                    var at=critic.Body.HeadPosition+Vector3.up*(.57f+.043f*Mathf.Sin(Time.time*3.5f));
                    var delta=at-player.View.transform.position;
                    if (delta.sqrMagnitude>.01f) pressFlag.SetPositionAndRotation(at,Quaternion.LookRotation(delta));
                }
            }
            if (plated && (critic==null || !critic.AtLunch || critic.DiningSeat!=servedAt))
            {
                sidePlate.gameObject.SetActive(false);
                plated=false;
            }
            if (!ReviewingFood) return;
            if (tastingCircle.gameObject.activeSelf==HasSide) tastingCircle.gameObject.SetActive(!HasSide);
            if (!HasSide) tastingCircle.position=ReviewTarget;
            else if (sidePlate!=null)
            {
                bool visible=heldMeal==null && !GrapplePulling && Delivery==null &&
                    EquippedGadget is not (PrototypeRecipe.JetFists or PrototypeRecipe.BeatBox) && Time.time-swingStart>.39f;
                if (sidePlate.gameObject.activeSelf!=visible) sidePlate.gameObject.SetActive(visible);
            }
        }
    }
}
