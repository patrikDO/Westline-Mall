using UnityEngine;
using UnityEngine.AI;
using static Westline.MallArt;

namespace Westline
{
    public sealed partial class MallPrototype
    {
        private Transform parcel,dropRing,dropBeacon,stampDevice,plunger,returnPad;
        private TextMesh parcelLabel,stampReadout;
        private LineRenderer stampLight;
        private float handoffTime,stampReady,stampPressed=-2f,stampWarning,returnFlash;
        private Vector3 returnPoint;
        private float returnYaw,returnPitch;
        internal bool ReturnPlaced { get; private set; }
        internal float ReturnPulse => Mathf.Clamp01((returnFlash-Time.time)*3f);
        internal string StampHint => Time.time<stampWarning ? (ReturnPlaced ? "Spot blocked. Try again." : "Stand on the floor") :
            Time.time<stampReady ? $"Recharging   ·   {stampReady-Time.time:0.0}s" :
            ReturnPlaced ? $"Click to return   ·   {BlockId(MapCellAt(returnPoint))}" : "Click to mark your spot";

        private static void Trace(Transform root,MallArt art,float radius,Color color,float width)
        {
            var ring=MallDevices.LightBar(root,art,Vector3.zero,Vector3.zero,width,color);
            ring.loop=true;
            ring.positionCount=48;
            for(int i=0;i<48;i++)
            {
                float a=i*(Mathf.PI/24);
                ring.SetPosition(i,new(Mathf.Sin(a)*radius,.07f,Mathf.Cos(a)*radius));
            }
        }

        private void ShowParcel()
        {
            if (parcel==null)
            {
                parcel=Group(player.View.transform,"Courier satchel",Vector3.zero);
                var packet=ParcelDesk.Box(parcel,art,Vector3.zero,.218f,0);
                Block(packet,"Priority label",new(-.122f,.405f,0),new(.61f,.014f,.57f),art.Cream);
                for (int i=0;i<3;i++)
                    Block(packet,"Address",new(-.199f,.417f,.13f-.095f*i),new(.325f,.01f,.032f),art.Navy);
                for (int i=0;i<4;i++)
                    Block(packet,"Stamp",new(.014f+i*.027f,.418f,.102f),new(.018f,.01f,.142f),art.Coral);
                Block(packet,"Pad",new(0,-.437f,0),new(1.08f,.082f,.96f),art.Navy);
                Block(packet,"Sleeve",new(-.122f,-.67f,.018f),new(.43f,.48f,.48f),art.Teal);
                Block(packet,"Manifest",new(0,.252f,-.454f),new(.97f,.234f,.024f),art.Ink);
                parcelLabel=art.Lettering(packet,"",new(0,.244f,-.479f),.021f,art.Cream.color);
                art.BatchFixtures(parcel);

                dropRing=Group(transform,"Zip Post handoff",Vector3.zero);
                Trace(dropRing,art,1.96f,MallDevices.Aqua,.094f);
                Trace(dropRing,art,1.76f,MallDevices.Amber,.034f);
                dropBeacon=Group(dropRing,"Floating parcel",Vector3.zero);
                ParcelDesk.Box(dropBeacon,art,Vector3.zero,.79f,0);
                foreach (int side in new[]{-1,1})
                {
                    MallDevices.LightBar(dropBeacon,art,new(0,-.969f,0),new(.358f*side,-.598f,0),.12f,MallDevices.Aqua);
                    for (int i=0;i<3;i++)
                        Block(dropBeacon,"Wing",new((.631f-i*.067f)*side,.234f-i*.148f,0),
                            new(.51f-i*.12f,.112f,.213f),art.Cream);
                }
                art.BatchFixtures(dropBeacon);
            }
            parcelLabel.text=PostRun.Cargo(Day,Delivery.Done,Delivery.Count);
            MallOffice.Fit(parcelLabel,.90f,.165f);
            dropRing.position=DropPoint;
            dropRing.gameObject.SetActive(true);
            handoffTime=Time.time;
            AnimateParcel();
        }

        private void AnimateParcel()
        {
            bool visible=heldMeal==null && !ScooterEquipped && EquippedGadget is not (PrototypeRecipe.JetFists or PrototypeRecipe.BeatBox) &&
                Time.time-swingStart>.4f;
            if (parcel.gameObject.activeSelf!=visible) parcel.gameObject.SetActive(visible);
            if (visible)
            {
                float t=Time.time;
                float lift=Mathf.Clamp01(1-(t-handoffTime)*4);
                parcel.localPosition=new(-.332f,-.226f+.008f*Mathf.Sin(t*3)-.242f*lift,.563f);
                parcel.localRotation=Quaternion.Euler(-12,17,5+2*Mathf.Cos(t*4));
            }
            dropBeacon.localPosition=Vector3.up*(1.55f+.132f*Mathf.Sin(Time.time*4.5f));
            var face=Vector3.ProjectOnPlane(DropPoint-PlayerPosition,Vector3.up);
            if (face.sqrMagnitude>.01f) dropBeacon.rotation=Quaternion.LookRotation(face);
        }

        private Transform mailBurst, flyingBox;
        private TextMesh mailWord;
        private Transform[] paperStrips;
        private Vector3 flightFrom;
        private float sentAt;

        private void HandOff()
        {
            if(mailBurst==null)
            {
                mailBurst=Group(transform,"Delivery received",Vector3.zero);
                flyingBox=ParcelDesk.Box(mailBurst,art,Vector3.zero,.46f,0);
                art.BatchFixtures(flyingBox);
                mailWord=art.Lettering(mailBurst,"",Vector3.zero,.061f,art.Mint.color);
                paperStrips=new Transform[16];
                for (int i=0;i<paperStrips.Length;i++)
                    paperStrips[i]=Block(mailBurst,"Ticker tape",Vector3.zero,Vector3.one,
                        i%4==0 ? art.Coral : i%4==1 ? art.Mint : i%4==2 ? art.Cream : art.Mustard).transform;
            }
            var door=Recipient.Bay.Frontage;
            sentAt=Time.time;
            mailBurst.gameObject.SetActive(true);
            mailBurst.SetPositionAndRotation(door.position+Vector3.up*1.27f,door.rotation);
            flightFrom=mailBurst.InverseTransformPoint(player.View.transform.TransformPoint(-.24f,-.25f,.46f));
            mailWord.text=PostRun.Cargo(Day,Delivery.Done,Delivery.Count) switch
            {
                "Emergency confetti"=>"POOF!",
                "One left shoe"=>"LEFT!",
                "Pre-owned air"=>"FRESH!",
                "One nervous egg"=>"PHEW!",
                "Tiny grand piano"=>"PLINK!",
                "Do not shake"=>"RATTLE!",
                _=>"SIGNED!"
            };
            AnimateHandoff();
        }

        private void AnimateHandoff()
        {
            if(mailBurst==null || !mailBurst.gameObject.activeSelf) return;
            float elapsed=Time.time-sentAt;
            if(elapsed>=1.09f){ mailBurst.gameObject.SetActive(false);return; }
            float u=Mathf.Clamp01(elapsed/.415f);
            float t=Mathf.Clamp01((elapsed-.284f)/.805f);
            flyingBox.localPosition=Vector3.Lerp(flightFrom,new(0,0,.64f),u)+Vector3.up*(2.47f*u*(1-u));
            flyingBox.localScale=Vector3.one*(.22f+.36f*u)*(1-Mathf.SmoothStep(0,1,(u-.76f)*4.2f));
            flyingBox.localRotation=Quaternion.Euler(0,u*120,15*(1-u));
            float show=Mathf.Min(1,t*8)*Mathf.Clamp01((1-t)*4);
            mailWord.transform.localScale=Vector3.one*show;
            mailWord.transform.localPosition=new(0,.63f+t*.57f,-.03f);
            mailWord.transform.localRotation=Quaternion.Euler(0,0,9-14*t);
            for (int i=0;i<paperStrips.Length;i++)
            {
                float a=i*2.4f;
                var bit=paperStrips[i];
                bit.localRotation=Quaternion.Euler(i*17,t*240,a*57+255*t);
                bit.localScale=new Vector3(.172f,.075f,.052f)*show;
                float radius=(1.04f+i%4*.17f)*Mathf.Sqrt(t);
                bit.localPosition=new(Mathf.Cos(a)*radius,Mathf.Sin(a)*radius+1.42f*t-1.85f*t*t,-.31f);
            }
        }

        private void EquipStamp()
        {
            if(stampDevice==null)
            {
                stampDevice=Group(player.View.transform,"Return stamp",new(.169f,-.147f,.55f),-10);
                stampDevice.localScale=Vector3.one*.71f;
                MallDevices.Grip(stampDevice,art);
                var housing=Group(stampDevice,"Punch press",Vector3.zero);
                art.Beveled(housing,"Casing",new(0,0,0),new(.242f,.165f,.207f),art.Coral);
                Block(housing,"Sole",new(0,-.096f,0),new(.25f,.048f,.224f),art.Navy);
                Block(housing,"Ink pad",new(0,-.125f,0),new(.223f,.019f,.2f),art.Mustard);
                Block(housing,"Panel",new(0,.013f,-.101f),new(.208f,.092f,.018f),art.Ink);
                stampReadout=art.Lettering(housing,"",new(0,.022f,-.113f),.0069f,art.Cream.color);
                stampLight=MallDevices.LightBar(stampDevice,art,new(-.077f,-.018f,-.113f),new(.077f,-.018f,-.113f),.009f,MallDevices.Aqua);
                MallDevices.Dial(housing,new(0,.083f,0),.151f,.034f,art.Navy,0);
                plunger=Group(stampDevice,"Spring",Vector3.zero);
                MallDevices.Dial(plunger,new(0,.126f,0),.069f,.092f,art.Bronze,0);
                for(int i=0;i<3;i++) MallDevices.Dial(plunger,new(0,.109f+i*.021f,0),.082f,.007f,art.Navy,0);
                Shape(PrimitiveType.Sphere,plunger,"Handle",new(0,.19f,0),new(.196f,.084f,.195f),art.Teal);
                MallDevices.Dial(plunger,new(0,.226f,0),.11f,.014f,art.Mint,0);
                art.BatchFixtures(housing);
                art.BatchFixtures(plunger);
            }
            stampDevice.gameObject.SetActive(true);
            AnimateStamp();
        }

        private void ShowReturnPad()
        {
            if(returnPad==null)
            {
                returnPad=Group(transform,"Marked return point",Vector3.zero);
                Trace(returnPad,art,.724f,MallDevices.Amber,.06f);
                var label=art.Lettering(returnPad,"RETURN",new(0,.082f,0),.031f,art.Mustard.color);
                label.transform.localRotation=Quaternion.Euler(90,0,0);
            }
            returnPad.SetPositionAndRotation(returnPoint,Quaternion.Euler(0,returnYaw,0));
            returnPad.gameObject.SetActive(true);
        }

        internal bool UseReturnStamp()
        {
            if (IsPaused || EquippedGadget!=PrototypeRecipe.ReturnStamp || Time.time<stampReady) return false;
            if (!ReturnPlaced)
            {
                if (!player.IsGrounded || !NavMesh.SamplePosition(PlayerPosition,out var floor,.62f,NavMesh.AllAreas))
                {
                    stampWarning=Time.time+1.45f;
                    return false;
                }
                returnPoint=floor.position;
                returnYaw=player.transform.eulerAngles.y;
                returnPitch=player.LookPitch;
                ReturnPlaced=true;
                ShowReturnPad();
                stampReady=Time.time+.56f;
            }
            else
            {
                if (!NavMesh.SamplePosition(returnPoint,out var floor,.6f,NavMesh.AllAreas) ||
                    !player.RestoreCheckpointPose(floor.position,returnYaw,returnPitch))
                {
                    stampWarning=Time.time+1.8f;
                    return false;
                }
                ClearReturn();
                stampReady=Time.time+6;
                returnFlash=Time.time+.328f;
                lastCourierPosition=PlayerPosition;
            }
            stampWarning=0;
            stampPressed=Time.time;
            OrbitSound(!ReturnPlaced,ReturnPlaced ? .64f : 1.27f);
            return true;
        }

        internal void ClearReturn()
        {
            ReturnPlaced=false;
            if(returnPad!=null) returnPad.gameObject.SetActive(false);
        }

        private void AnimateStamp()
        {
            if(stampDevice==null || !stampDevice.gameObject.activeSelf) return;
            float down=Mathf.Sin(Mathf.PI*Mathf.Clamp01((Time.time-stampPressed)*3.5f));
            plunger.localPosition=new(0,-down*.055f,0);
            stampDevice.localRotation=Quaternion.Euler(8*down,-10,0);
            var word=stampReady>Time.time ? "WAIT" : ReturnPlaced ? "RETURN" : "MARK";
            if(stampReadout.text!=word)
            {
                stampReadout.text=word;
                MallOffice.Fit(stampReadout,.183f,.049f);
            }
            stampLight.startColor=stampLight.endColor=stampReady>Time.time ? MallDevices.Amber : MallDevices.Aqua;
        }

        private void RestoreStamp(MallCheckpoint save)
        {
            if(!progression.HasPrototype(PrototypeRecipe.ReturnStamp)) return;
            if (save.ReturnCooldown is >=0 and <=6) stampReady=Time.time+save.ReturnCooldown;
            if(!save.ReturnPlaced || !float.IsFinite(save.ReturnPoint.sqrMagnitude) ||
                !float.IsFinite(save.ReturnYaw) || !float.IsFinite(save.ReturnPitch) ||
                !NavMesh.SamplePosition(save.ReturnPoint,out var floor,.6f,NavMesh.AllAreas)) return;
            returnPoint=floor.position;
            returnYaw=save.ReturnYaw;
            returnPitch=save.ReturnPitch;
            ReturnPlaced=true;
            ShowReturnPad();
        }
    }
}
