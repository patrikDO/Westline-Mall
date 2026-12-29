using UnityEngine;
using static Westline.MallArt;

namespace Westline
{
    // Identifiers are stored in the mall save. Append new figures at the end.
    internal enum PocketPal { None, Nibbles, Hops, Byte, Toast, Bonk, Puddle }

    internal static class PocketFigures
    {
        internal const int Count = 6;
        internal const int FullSet = (1 << Count) - 1;

        internal static string Effect(PocketPal pal) => pal switch
        {
            PocketPal.Nibbles => "Double vending profits",
            PocketPal.Hops => "Drinks heal 30 HP",
            PocketPal.Byte => "Ray cooldown −25%",
            PocketPal.Toast => "Heal 10 HP per knockout",
            PocketPal.Bonk => "Punch damage +15",
            PocketPal.Puddle => "Quack Pack reaches six",
            _ => ""
        };

        internal static Material PaintFor(MallArt art, PocketPal pal) => pal switch
        {
            PocketPal.Nibbles => art.Coral,
            PocketPal.Hops => art.Leaf,
            PocketPal.Byte => art.BannerIce,
            PocketPal.Toast => art.Wood,
            PocketPal.Bonk => art.Frost,
            _ => art.Mustard
        };

        internal static void Capsule(Transform parent, MallArt art, Vector3 at, int style)
        {
            var color = PaintFor(art, (PocketPal)(1 + style % Count));
            art.Beveled(parent,"Capsule box",at,new(.364f,.426f,.325f),color);
            Block(parent,"Window",at+new Vector3(0,.022f,-.164f),new(.279f,.274f,.017f),art.Ink);
            art.Beveled(parent,"Prize",at+new Vector3(0,.022f,-.19f),new(.21f,.206f,.072f),art.Cream);
            for (int side=-1; side<=1; side+=2)
                Block(parent,"Eyes",at+new Vector3(side*.05f,.028f,-.23f),new(.03f,.05f,.012f),art.Navy);
            Block(parent,"Label",at+new Vector3(0,-.151f,-.166f),new(.19f,.021f,.013f),art.Cream);
        }

        internal static void Display(Transform island, MallArt art)
        {
            var stand = Group(island, "Pocket Parade showcase", new(0,1.054f,0));
            art.Beveled(stand,"Mat",new(0,.022f,0),new(1.84f,.045f,1.55f),art.Navy);
            art.Beveled(stand,"Podium",new(0,.165f,.34f),new(1.79f,.257f,.64f),art.Teal);
            for (int i=0; i<Count; i++)
            {
                var pal = (PocketPal)(i+1);
                var pad = Group(stand, pal.ToString(), new((i%3-1)*.563f, i<3?.052f:.299f, i<3?-.36f:.34f));
                Shape(PrimitiveType.Cylinder,pad,"Plinth",new(0,.028f,0),new(.494f,.028f,.494f),PaintFor(art,pal));
                Shape(PrimitiveType.Cylinder,pad,"Light ring",new(0,.062f,0),new(.443f,.008f,.443f),art.Cream);
                Build(pad, art, pal, new(0,.072f,0),.44f);
                var label=art.Lettering(pad,pal.ToString().ToUpperInvariant(),new(0,.044f,-.257f),.0135f,art.Cream.color);
                Block(pad,"Nameplate",new(0,.043f,-.24f),new(.418f,.098f,.024f),art.Ink);
                MallOffice.Fit(label,.37f,.072f);
            }
            Block(island,"Club panel",new(0,.63f,-.766f),new(1.61f,.42f,.05f),art.Navy);
            art.Lettering(island,"TOY RUSH",new(0,.63f,-.799f),.054f,art.Mint.color);
        }

        internal static Transform Build(Transform parent, MallArt art, PocketPal pal, Vector3 origin, float scale)
        {
            var figure = Group(parent, pal.ToString(), origin);
            var main = PaintFor(art,pal);
            void Part(string label,float x,float y,float z,float w,float h,float d,Material paint,float roll=0)
            {
                var piece = art.Beveled(figure,label,new(x,y,z),new(w,h,d),paint);
                if (roll != 0) piece.transform.localRotation=Quaternion.Euler(0,0,roll);
            }

            Part("Body",0,.26f,0,.56f,.4f,.45f,main);
            Part("Tummy",0,.25f,-.231f,.32f,.23f,.04f,art.Cream);
            Part("Head",0,.606f,0,.77f,.55f,.58f,main);
            if (pal == PocketPal.Toast)
            {
                Part("Crust",0,.81f,0,.89f,.27f,.594f,main);
                Part("Toast",0,.61f,-.296f,.677f,.464f,.056f,art.Cream);
                Part("Butter",.12f,.934f,-.052f,.264f,.103f,.226f,art.Mustard,9);
            }
            if (pal == PocketPal.Byte)
            {
                Part("Faceplate",0,.606f,-.296f,.654f,.329f,.06f,art.Navy);
                Part("Antenna",0,.95f,0,.05f,.19f,.05f,art.Navy);
                Part("Beacon",0,1.055f,0,.154f,.136f,.154f,art.Coral);
            }
            for (int s=-1;s<=1;s+=2)
            {
                Part("Feet",s*.184f,.074f,-.075f,.232f,.143f,.319f,pal==PocketPal.Puddle?art.Coral:main);
                Part("Arms",s*.32f,.29f,-.08f,.151f,.261f,.24f,main,s*17);
                float eyeY = pal==PocketPal.Hops ? .841f : .629f;
                if (pal==PocketPal.Hops) Part("Brow",s*.218f,.837f,-.054f,.315f,.312f,.477f,main);
                if (pal is PocketPal.Nibbles or PocketPal.Bonk)
                {
                    bool bunny = pal == PocketPal.Bonk;
                    Part("Ear",s*.219f,.93f,0,bunny?.18f:.249f,bunny?.476f:.265f,.211f,main,-s*(bunny?10:32));
                    Part("Inner ear",s*.221f,.962f,-.111f,.106f,bunny?.29f:.103f,.023f,bunny?art.Coral:art.Cream,-s*14);
                }
                if (pal==PocketPal.Byte) Part("Headphone",s*.393f,.59f,0,.111f,.237f,.32f,art.Teal);
                Part("Eye",s*.181f,eyeY,-.33f,.098f,.127f,.047f,pal==PocketPal.Byte?art.Mint:art.Ink);
                if (pal!=PocketPal.Byte)
                {
                    Part("Spark",s*.181f-.012f,eyeY+.026f,-.359f,.036f,.039f,.019f,art.Cream);
                    Part("Blush",s*.254f,.51f,-.332f,.113f,.05f,.018f,pal==PocketPal.Nibbles?art.Cream:art.Coral);
                }
            }
            if (pal==PocketPal.Puddle)
            {
                Part("Quiff",0,.9f,0,.18f,.21f,.194f,main,22);
                Part("Bill",0,.505f,-.38f,.373f,.114f,.246f,art.Coral);
            }
            else Part("Smile",0,.506f,-.342f,.145f,.044f,.03f,pal==PocketPal.Byte?art.Mint:art.Ink);
            figure.localScale = Vector3.one*scale;
            return figure;
        }
    }
}
