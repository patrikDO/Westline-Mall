using UnityEngine;
using static Westline.MallArt;
using static Westline.MallDevices;

namespace Westline
{
    internal sealed class BeatBoxArt : MonoBehaviour
    {
        internal static void Album(Transform parent,MallArt art,Vector3 at,int style)
        {
            Transform sleeve=Group(parent,"12-inch single",at);
            Material label=(style%4) switch {0=>art.Coral,1=>art.Mint,2=>art.Mustard,_=>art.BannerIce};
            Block(sleeve,"Sleeve",Vector3.zero,new(.302f,.32f,.17f),label);
            Dial(sleeve,new(.015f,-.011f,-.091f),.24f,.023f,art.Black);
            Dial(sleeve,new(.015f,-.011f,-.107f),.098f,.011f,label);
            Dial(sleeve,new(.015f,-.011f,-.116f),.021f,.009f,art.Cream);
            Block(sleeve,"Strip",new(-.046f,.132f,-.092f),new(.166f,.025f,.012f),art.Navy);
        }

        internal static void DJBooth(Transform table,MallArt art)
        {
            var deck=Group(table,"Side B decks",new(0,1.12f,-.246f));
            var hit=deck.gameObject.AddComponent<BoxCollider>();
            hit.center=new(0,.298f,.197f);
            hit.size=new(1.96f,1.03f,1.572f);
            hit.isTrigger=true;
            deck.gameObject.AddComponent<BeatBoxArt>();
            art.Beveled(deck,"Deck",Vector3.zero,new(1.844f,.156f,.94f),art.Ink);
            for (int i=-1;i<=1;i+=2)
            {
                Material trim=i<0 ? art.Coral : art.Mint;
                Dial(deck,new(i*.519f,.084f,0),.723f,.044f,art.Bronze,0);
                Dial(deck,new(i*.519f,.118f,0),.666f,.027f,art.Black,0);
                Dial(deck,new(i*.519f,.139f,0),.227f,.022f,trim,0);
                Dial(deck,new(i*.519f,.164f,0),.04f,.039f,art.Cream,0);
                Dial(deck,new(i*.823f,.152f,.301f),.097f,.162f,art.Charcoal,0);
                var arm=Block(deck,"Tonearm",new(i*.742f,.217f,.1f),new(.027f,.027f,.489f),art.Cream);
                arm.transform.localRotation=Quaternion.Euler(0,i*22f,0);
                Block(deck,"Needle",new(i*.65f,.194f,-.113f),new(.056f,.069f,.066f),trim);
                for(int k=0;k<4;k++) Dial(deck,new(i*.064f,.099f,.273f-.112f*k),.072f,.075f,k==0 ? trim : art.Stone,0);
                var speaker=Group(table,"Monitor",new(i*.694f,1.479f,.448f),i*13f);
                art.Beveled(speaker,"Cabinet",Vector3.zero,new(.49f,.86f,.411f),art.Charcoal);
                Dial(speaker,new(0,-.136f,-.209f),.394f,.047f,trim);
                Dial(speaker,new(0,-.136f,-.24f),.336f,.028f,art.Black);
                Dial(speaker,new(0,-.136f,-.26f),.148f,.033f,art.Wool);
                Dial(speaker,new(0,.194f,-.22f),.186f,.04f,art.Bronze);
                Dial(speaker,new(0,.194f,-.25f),.116f,.027f,art.Black);
            }
            Block(deck,"Fader",new(0,.084f,-.272f),new(.22f,.012f,.041f),art.Cream);
            Block(deck,"Slider",new(-.026f,.117f,-.272f),new(.05f,.074f,.098f),art.Coral);
            var insert=Group(table,"Merch card",new(0,1.538f,.252f));
            art.Beveled(insert,"Frame",Vector3.zero,new(.831f,.514f,.078f),art.Black);
            Block(insert,"Post",new(0,-.316f,.072f),new(.102f,.464f,.091f),art.Ink);
            MallOffice.Fit(art.Lettering(insert,"BEAT BOX",new(0,.092f,-.047f),.029f,art.Cream.color),.696f,.133f);
            MallOffice.Fit(art.Lettering(insert,"SIDE B",new(0,-.102f,-.047f),.023f,art.Mint.color),.544f,.096f);
            var face=Group(table,"Equalizer",new(0,.45f,-.764f));
            Block(face,"Cloth",Vector3.zero,new(1.65f,.69f,.035f),art.Ink);
            for(int j=0;j<17;j++)
            {
                float h=.095f+(j*139%9)*.055f;
                Block(face,"Band",new((j-8)*.091f,h/2-.276f,-.026f),new(.063f,h,.028f),j%3==0 ? art.Coral : art.Mint);
            }
        }
    }

    public sealed partial class MallPrototype
    {
        private Transform boombox,beatRing;
        private readonly Renderer[] speakerRims=new Renderer[2];
        private readonly Transform[] cones=new Transform[2];
        private readonly Renderer[] lamps=new Renderer[BeatCount];
        private readonly Transform[] floorLights=new Transform[CrowdLimit];
        private readonly Transform[] danceIcons=new Transform[CrowdLimit];
        private readonly Vector3 deckPose=new(-.34f,-.197f,.554f);
        internal bool AtDeck { get; private set; }

        private void EquipBeatBox()
        {
            if (boombox==null)
            {
                var root=boombox=Group(player.View.transform,"Beat Box",deckPose);
                root.localScale=Vector3.one*.68f;
                var casing=Group(root,"Tape deck",Vector3.zero);
                art.Beveled(casing,"Cuff",new(-.139f,-.185f,-.104f),new(.128f,.14f,.231f),art.Teal);
                art.Beveled(casing,"Palm",new(-.071f,-.124f,-.003f),new(.152f,.092f,.146f),art.Skin[0]);
                art.Beveled(casing,"Coral shell",Vector3.zero,new(.341f,.172f,.103f),art.Coral);
                art.Beveled(casing,"Faceplate",new(0,0,-.051f),new(.327f,.157f,.019f),art.Ink);
                for(int i=-1;i<=1;i+=2)
                {
                    art.Beveled(casing,"Grip post",new(i*.117f,.101f,.015f),new(.018f,.061f,.025f),art.Bronze);
                    Dial(casing,new(i*.147f,.088f,-.019f),.024f,.021f,art.Cream,0);
                    Dial(casing,new(i*.019f,-.014f,-.065f),.023f,.014f,art.Mint);
                    Dial(casing,new(i*.019f,-.014f,-.074f),.009f,.007f,art.Black);
                }
                art.Beveled(casing,"Handle",new(0,.131f,.015f),new(.253f,.022f,.026f),art.Black);
                art.Beveled(casing,"Tape",new(0,-.02f,-.062f),new(.08f,.063f,.009f),art.Wool);
                Block(casing,"Tape label",new(0,-.039f,-.069f),new(.061f,.006f,.005f),art.Cream);
                var tag=art.Lettering(casing,"SIDE B",new(0,.016f,-.064f),.0052f,art.Cream.color);
                MallOffice.Fit(tag,.069f,.019f);
                for(int i=0;i<6;i++)
                    Block(casing,"Piano key",new((i-2.5f)*.023f,.09f,-.018f),new(.019f,.017f,.037f),i==1 ? art.Mustard : art.Ink);
                art.BatchFixtures(casing);
                for(int i=0;i<2;i++)
                {
                    float x=i==0 ? -.104f : .104f;
                    speakerRims[i]=Dial(root,new(x,0,-.067f),.111f,.016f,art.Mint).GetComponent<Renderer>();
                    var cone=cones[i]=Group(root,"Woofer",new(x,0,-.076f));
                    Dial(cone,Vector3.zero,.099f,.016f,art.Black);
                    Dial(cone,new(0,0,-.007f),.078f,.011f,art.Wool);
                    Dial(cone,new(0,0,-.014f),.062f,.011f,art.Ink);
                    Dial(cone,new(0,0,-.019f),.038f,.012f,art.Bronze);
                }
                for(int i=0;i<BeatCount;i++)
                    lamps[i]=art.Beveled(root,"Level",new((i-3.5f)*.01f,.052f,-.068f),new(.0075f,.021f,.009f),art.Mint);
            }
            GoldTrim();
            boombox.gameObject.SetActive(true);
            AnimateBeatBox();
        }

        private void GoldTrim()
        {
            if (boombox==null) return;
            foreach(var rim in speakerRims) rim.sharedMaterial=GoldBox ? art.BannerGold : art.Mint;
        }

        private void PutAwayBeatBox()
        {
            EndSet(false);
            setResultUntil=0;
            boombox.gameObject.SetActive(false);
        }

        private void ClearStage()
        {
            if (beatRing!=null) beatRing.gameObject.SetActive(false);
            for(int i=0;i<CrowdLimit;i++)
            {
                if (danceIcons[i]!=null) danceIcons[i].gameObject.SetActive(false);
                if (floorLights[i]!=null) floorLights[i].gameObject.SetActive(false);
            }
        }

        private void ShowDancer(int i, MallCustomer v, float thump)
        {
            if (floorLights[i]==null)
            {
                var ring=floorLights[i]=Group(transform,"Dance spot",Vector3.zero);
                Trace(ring,art,.541f,i%2==0 ? Aqua : Amber,.048f);
                var note=danceIcons[i]=Group(transform,"Eighth notes",Vector3.zero);
                var tint=i%2==0 ? art.Mint : art.Mustard;
                for(int side=-1;side<=1;side+=2)
                {
                    Dial(note,new(side*.139f-.036f,side*.035f-.108f,0),.129f,.046f,tint);
                    Block(note,"Stem",new(side*.139f,.02f+side*.035f,0),new(.046f,.251f,.043f),tint);
                }
                Block(note,"Beam",new(0,.144f,0),new(.33f,.069f,.043f),tint).transform.localRotation=Quaternion.Euler(0,0,14);
                art.BatchFixtures(note);
                var stripe=i%2==0 ? Aqua : Amber;
                LightBar(note,art,new(-.139f,.11f,-.032f),new(.139f,.18f,-.032f),.042f,stripe);
                for(int side=-1;side<=1;side+=2)
                {
                    float x=side*.139f, y=side*.035f;
                    LightBar(note,art,new(x,y+.14f,-.032f),new(x,y-.107f,-.032f),.03f,stripe);
                    LightBar(note,art,new(x-.053f,y-.112f,-.034f),new(x-.018f,y-.109f,-.034f),.091f,stripe);
                }
            }
            var foot=floorLights[i];
            var symbol=danceIcons[i];
            if(!foot.gameObject.activeSelf) foot.gameObject.SetActive(true);
            if(!symbol.gameObject.activeSelf) symbol.gameObject.SetActive(true);
            foot.position=v.transform.position;
            foot.localScale=Vector3.one*(.91f+.27f*thump);
            symbol.position=foot.position+Vector3.up*(2.18f+.135f*thump);
            symbol.rotation=player.View.transform.rotation*Quaternion.Euler(0,0,11*Mathf.Sin(BeatTime*Mathf.PI+i));
        }

        private void AnimateBeatBox()
        {
            float now=BeatTime;
            float kick=BeatPlaying ? Mathf.Pow(Mathf.Max(0,1-Mathf.Repeat(now,1)),4) : 0;
            bool handBusy=heldMeal!=null || Time.time-swingStart<.42f;
            boombox.localPosition=deckPose+new Vector3(0,handBusy ? -.45f : .014f*kick,-.012f*kick);
            boombox.localRotation=Quaternion.Euler(15,-13,4+(BeatPlaying ? 3*Mathf.Sin(now*Mathf.PI) : 0));
            foreach(var c in cones) c.localScale=Vector3.one*(1+.13f*kick);
            for(int i=0;i<lamps.Length;i++)
            {
                Material color=BeatPlaying ? (BeatMask & (1<<i))!=0 ? art.Mint :
                    Mathf.Abs(now-i)<=BeatWindow ? art.Cream : now>i+BeatWindow ? art.Coral : art.Teal :
                    (i+1)<=BeatCount*(1-BoxRecharge/Recovery) ? GoldBox ? art.Mustard : art.Mint : art.Wool;
                if (lamps[i].sharedMaterial!=color) lamps[i].sharedMaterial=color;
            }
            if (!BeatPlaying) return;
            for(int i=0;i<CrowdLimit;i++)
            {
                if(i<Audience) ShowDancer(i,dancers[i],kick);
                else if(floorLights[i]!=null && floorLights[i].gameObject.activeSelf)
                {
                    floorLights[i].gameObject.SetActive(false);
                    danceIcons[i].gameObject.SetActive(false);
                }
            }
            if (CleanTap && BeatFlash>0)
            {
                if (beatRing==null)
                {
                    beatRing=Group(transform,"Bass wave",Vector3.zero);
                    Trace(beatRing,art,1,Aqua,.018f);
                }
                if(!beatRing.gameObject.activeSelf) beatRing.gameObject.SetActive(true);
                beatRing.position=PlayerPosition;
                float size=.55f+9.45f*(1-BeatFlash);
                beatRing.localScale=new(size,1,size);
            }
            else if(beatRing!=null && beatRing.gameObject.activeSelf) beatRing.gameObject.SetActive(false);
        }
    }
}
