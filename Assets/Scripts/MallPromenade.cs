using UnityEngine;
using static Westline.MallArt;

namespace Westline
{
    // Non-colliding architectural details. Keep the crossing and both walking lanes clear.
    internal static class MallPromenade
    {
        internal static void Mosaic(Transform parent,MallArt a,Vector2Int cell)
        {
            var floor=Group(parent,"Terrazzo sunburst",Vector3.zero);
            Material accent=(Mathf.Abs(cell.x+cell.y)%3) switch { 0=>a.Coral,1=>a.Mint,_=>a.BannerIce };
            void Ring(float r,float width,float y,Material material)
            {
                for(int i=0;i<32;i++)
                {
                    var q=Quaternion.Euler(0,i*11.25f,0);
                    var tile=Block(floor,"Inlay",q*new Vector3(0,y,r),
                        new Vector3(.197f*(r+width*.5f),.003f,width),material);
                    tile.transform.localRotation=q;
                }
            }
            Ring(4.24f,.085f,.006f,a.Bronze);
            Ring(4.0f,.28f,.005f,a.Teal);
            Ring(3.72f,.064f,.006f,a.Mustard);
            Ring(1.46f,.12f,.006f,a.Bronze);
            for(int i=0;i<16;i++)
            {
                var q=Quaternion.Euler(0,22.5f*i,0);
                var petal=Group(floor,"Marquetry",q*new Vector3(0,0,2.59f),i*22.5f);
                float length=i%2==0 ? 1.61f:1.17f;
                var diamond=Group(petal,"Kite",Vector3.zero);
                diamond.localScale=new Vector3(.66f,1,length);
                Block(diamond,"Petal",new(0,.006f,0),new(.7f,.004f,.7f),i%2==0?a.Teal:accent)
                    .transform.localRotation=Quaternion.Euler(0,45,0);
                Block(diamond,"Glint",new(0,.01f,0),new(.36f,.003f,.36f),a.Plaster)
                    .transform.localRotation=Quaternion.Euler(0,45,0);
            }
            for(int i=0;i<4;i++)
                Block(floor,"Star",new(0,.004f+.0018f*i,0),new(.45f,.001f,2.1f),
                    i%2==0?a.Mustard:a.Teal).transform.localRotation=Quaternion.Euler(0,45*i,0);
            a.BatchFixtures(floor,releaseWithScope:true);
        }

        internal static void Garden(Transform island,MallArt a,int arm)
        {
            var box=Group(island,"Bench garden",new(0,1.16f,MallArchitecture.BenchRadius));
            Block(box,"Trough",Vector3.zero,new(.36f,.21f,2.62f),a.Walnut);
            Block(box,"Copper lip",new(0,.102f,0),new(.39f,.05f,2.66f),a.Bronze);
            Block(box,"Soil",new(0,.129f,0),new(.32f,.017f,2.59f),a.Soil);
            for(int n=-2;n<=2;n++)
            {
                var stem=Group(box,"Palm",new(0,.13f,n*.51f),n*31+arm*22);
                for(int l=0;l<7;l++)
                {
                    var q=Quaternion.Euler(0,137.5f*l,0)*Quaternion.Euler(11+l*9,0,0);
                    float size=.69f-l*.048f+.095f*Mathf.Sin(n*13+arm);
                    var leaf=a.Beveled(stem,"Leaf",q*(Vector3.up*size*.5f),new(.134f,size,.049f),
                        l%3==0?a.Mint:l%2==0?a.Teal:a.Leaf,true);
                    leaf.transform.localRotation=q;
                }
            }
            foreach(int sign in new[]{-1,1})
            {
                var light=Group(box,"Reading lamp",new(0,0,sign*1.48f));
                Block(light,"Foot",new(0,.024f,0),new(.18f,.17f,.18f),a.Walnut);
                Block(light,"Stem",new(0,.49f,0),new(.062f,.98f,.062f),a.Bronze);
                Shape(PrimitiveType.Cylinder,light,"Cup",new(0,.952f,0),new(.248f,.044f,.248f),a.Mustard);
                Shape(PrimitiveType.Sphere,light,"Opal glass",new(0,1.134f,0),new(.417f,.412f,.417f),a.Lamp);
                Shape(PrimitiveType.Cylinder,light,"Cap",new(0,1.33f,0),new(.13f,.02f,.13f),a.Bronze);
            }
        }

        internal static void Coffers(Transform arm,MallArt a,float width,float height,float length,float center)
        {
            var panels=Group(arm,"Walnut ribs and cove lights",new(0,height-.224f,center));
            foreach(int sign in new[]{-1,1})
            {
                var cove=Group(panels,"Light well",new(sign*(width*.5f-1.65f),0,0));
                Block(cove,"Soffit",Vector3.zero,new(3.08f,.114f,length),a.Walnut);
                Block(cove,"Inner brass rail",new(-sign*1.52f,-.063f,0),new(.074f,.082f,length),a.Bronze);
                Block(cove,"Light wash",new(-sign*1.33f,-.066f,0),new(.212f,.03f,length),a.Lamp);
                Block(cove,"Shop wash",new(sign*1.28f,-.066f,0),new(.11f,.03f,length),a.Lamp);
                for(int k=0;k<6;k++)
                    Block(cove,"Oak rib",new(sign*(-1+k*.384f),-.079f,0),new(.206f,.125f,length),a.Wood);
                for(int k=0;k<5;k++)
                    Block(cove,"Bronze tie",new(0,-.142f,(k-2)*length/5),new(2.24f,.044f,.071f),a.Bronze);
            }
            a.BatchFixtures(panels,releaseWithScope:true);
        }
    }
}
