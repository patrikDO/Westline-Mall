using UnityEngine;
using static Westline.MallArt;

namespace Westline
{
    public sealed partial class MallPrototype
    {
        private GameObject scooter;
        private readonly LineRenderer[] speedGauge = new LineRenderer[9];

        internal bool ScooterEquipped => player.ScooterMounted;

        internal bool SetScooterEquipped(bool equipped)
        {
            if (equipped && (!progression.ScooterBuilt || !player.CanMountScooter))
                return false;
            if (equipped)
            {
                HolsterOtherPrototypes(PrototypeRecipe.Scooter);
                if (scooter == null)
                    BuildScooter();
            }

            player.OnScooterTravel = equipped ? RideBumper : null;
            player.SetScooterMounted(equipped);
            SyncScooterModel();
            return true;
        }

        private void SyncScooterModel()
        {
            if (scooter == null) return;
            if (scooter.activeSelf != ScooterEquipped) scooter.SetActive(ScooterEquipped);
            if (!ScooterEquipped) return;
            SyncBumper();
            int lit = Mathf.RoundToInt(player.ScooterThrottle * speedGauge.Length);
            for (int i = 0; i < speedGauge.Length; i++)
            {
                var color = i >= lit ? new Color(.22f,.29f,.35f) : i < 7 ? MallDevices.Aqua : MallDevices.Amber;
                speedGauge[i].startColor = speedGauge[i].endColor = color;
            }
        }

        private void BuildScooter()
        {
            var frame = Group(player.transform, "Service scooter", Vector3.zero);
            art.Beveled(frame, "Service deck", new(0, 0.13f, 0.09f), new(0.42f, 0.12f, 1.23f), art.Teal);
            Block(frame, "Grip mat", new(0, 0.20f, 0.06f), new(0.32f, 0.025f, 0.81f), art.Ink);
            Block(frame, "Deck stripe", new(0, 0.214f, 0.31f), new(0.33f, 0.012f, 0.06f), art.Mustard);
            foreach (float wheelZ in new[] { -0.42f, 0.71f })
            {
                var wheel = Shape(PrimitiveType.Cylinder, frame, "Scooter wheel", new(0, 0.15f, wheelZ),
                    new(0.27f, 0.063f, 0.27f), art.Ink);
                wheel.transform.localRotation = Quaternion.Euler(0, 0, 90f);
            }
            Block(frame, "Steering column", new(0, 0.73f, 0.71f), new(0.088f, 1.16f, 0.095f), art.Teal);
            Block(frame, "Handlebar", new(0, 1.31f, 0.72f), new(0.65f, 0.061f, 0.063f), art.Ink);
            foreach (float side in new[] { -1f, 1f })
                art.Beveled(frame, "Rubber grip", new(side * 0.26f, 1.31f, 0.72f), new(0.17f, 0.085f, 0.084f), art.Ink);
            var console = Group(frame, "Scooter instruments", new(0,1.345f,.673f));
            console.localRotation = Quaternion.Euler(24f,0,0);
            art.Beveled(console, "Alloy fairing", Vector3.zero, new(.235f,.128f,.072f),art.Teal);
            art.Beveled(console, "Trim", new(0,0,-.033f), new(.214f,.115f,.018f),art.Bronze);
            art.Beveled(console, "Display", new(0,0,-.043f), new(.199f,.099f,.012f),art.Navy);
            art.Lettering(console,"WESTLINE",new(0,.023f,-.051f),.004f,art.Cream.color);
            for(int i=-4;i<=4;i++)
                speedGauge[i+4] = MallDevices.LightBar(console,art,new(i*.018f,-.029f,-.052f),new(i*.018f,-.01f,-.052f),.009f,i>2?MallDevices.Amber:MallDevices.Aqua);
            for(int s=-1;s<=1;s+=2)
            {
                var grip=Group(frame,"Grip assembly",new(.258f*s,1.31f,.72f));
                grip.localRotation=Quaternion.Euler(0,0,90);
                for(int i=-4;i<=4;i++) MallDevices.Dial(grip,new(0,.014f*i,0),.075f,.008f,Mathf.Abs(i)==4?art.Bronze:art.Navy,0);
                art.Beveled(frame,"Hand brake",new(s*.225f,1.304f,.805f),new(.157f,.017f,.017f),art.Stone);
                art.Beveled(frame,"Brake pivot",new(s*.157f,1.312f,.763f),new(.035f,.044f,.098f),art.Ink);
                art.Beveled(frame,"Fork",new(s*.055f,.256f,.71f),new(.029f,.248f,.078f),art.Mustard);
                Block(frame,"Grip tape",new(s*.124f,.214f,.115f),new(.067f,.008f,1.06f),art.Navy);
            }
            art.BatchFixtures(frame);
            scooter = frame.gameObject;
        }
    }
}
