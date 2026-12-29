using UnityEngine;

namespace Westline
{
    public sealed partial class MallPersonVisual
    {
        [SerializeField] private Transform[] elbows, ankles;
        private float pace;
        private Vector2 gaze;
        private const float HipHeight=.855f;

        internal void ConfigureJoints(Transform[] forearms,Transform[] feet)
        {
            elbows=forearms;
            ankles=feet;
        }

        private void RelaxElbows()
        {
            elbows[0].localRotation=elbows[1].localRotation=Quaternion.identity;
        }

        private void ResetJoints()
        {
            RelaxElbows();
            ankles[0].localRotation=ankles[1].localRotation=Quaternion.identity;
            torso.localPosition=Vector3.up*HipHeight;
            torso.localRotation=skull.localRotation=Quaternion.identity;
            if (checkoutExpressionEndsAt<=0) mouth.localScale=neutralMouthScale;
        }

        // One half-cycle is one footfall. During stance the planted foot travels
        // backwards relative to the hips by the distance covered by the agent.
        private bool Stride(float speed,float dt)
        {
            if(dt==0) pace=0;
            else pace=Mathf.MoveTowards(pace,speed,dt*12f);
            int old=Mathf.FloorToInt(step/Mathf.PI);
            float run=Mathf.InverseLerp(2.6f,5f,pace);
            float weight=Mathf.SmoothStep(0,1,Mathf.Min(1,pace/1.1f));
            float length=Mathf.Lerp(.55f,.78f,run)*(1+.041f*Mathf.Sin(blinkOffset));
            step+=Mathf.Min(5.2f,speed)*dt*Mathf.PI/length;
            float swing=Mathf.Cos(step)*weight;
            float shift=Mathf.Sin(step)*weight;
            float breath=Mathf.Sin(Time.time*2.27f+blinkOffset);
            float drop=.009f+(.061f+.042f*run)*swing*swing+.003f*(1-weight)*breath;
            torso.localPosition=new Vector3(-.019f*shift,HipHeight-drop,0);
            torso.localRotation=Quaternion.Euler(1.6f*weight+run*10+breath*.7f,6f*swing,1.9f*shift);
            float cycle=Mathf.Repeat(step/Mathf.PI,2);
            Leg(0,cycle);
            Leg(1,Mathf.Repeat(cycle+1,2));
            leftArm.localRotation=product.gameObject.activeSelf ? Quaternion.Euler(-27-swing*4,14,4) :
                Quaternion.Euler(19*swing-4,0,-5);
            rightArm.localRotation=Quaternion.Euler((bag.activeSelf ? -8 : -19)*swing-4,0,5);
            elbows[0].localRotation=Quaternion.Euler(product.gameObject.activeSelf ? -58f : -9-run*50-6*shift,0,0);
            elbows[1].localRotation=Quaternion.Euler(bag.activeSelf ? 0f : -10-run*50+6*shift,0,0);
            bag.transform.localRotation=Quaternion.Inverse(rightArm.localRotation);
            gaze=Vector2.MoveTowards(gaze,Vector2.zero,dt*40f);
            skull.localRotation=Quaternion.Euler(gaze.y-run*8+breath*1.4f,gaze.x-5*swing,-1.2f*shift);
            if(checkoutExpressionEndsAt<=0)mouth.localScale=neutralMouthScale;
            Blink();
            return speed>.8f && Mathf.FloorToInt(step/Mathf.PI)!=old;

            void Leg(int i,float t)
            {
                float airborne=t<1 ? 0 : Mathf.Sin(Mathf.PI*(t-1));
                float z=(t<1 ? .5f-t : -.5f*Mathf.Cos((t-1)*Mathf.PI))*length*weight;
                float y=.694f-drop-airborne*(.106f+.17f*run)*weight;
                float d=Mathf.Clamp(Mathf.Sqrt(z*z+y*y),.08f,.69399f);
                float bend=Mathf.Acos(Mathf.Clamp((d*d-.342f*.342f-.352f*.352f)/(2*.342f*.352f),-1,1));
                float lift=Mathf.Atan2(.352f*Mathf.Sin(bend),.342f+.352f*Mathf.Cos(bend));
                var hip=i==0?leftLeg:rightLeg;
                hip.localRotation=Quaternion.Inverse(torso.localRotation)*
                    Quaternion.Euler(-Mathf.Rad2Deg*(Mathf.Atan2(z,y)+lift),0,0);
                knees[i].localRotation=Quaternion.Euler(bend*Mathf.Rad2Deg,0,0);
                ankles[i].localRotation=Quaternion.Euler(Mathf.Rad2Deg*(Mathf.Atan2(z,y)+lift-bend)+
                    airborne*(12+run*23)*weight,0,0);
            }
        }

        internal void LookToward(Vector3 aim, float attention=1)
        {
            if (Down || reducedDetail) return;
            Vector3 local=transform.InverseTransformDirection(aim-skull.position);
            float yaw=Mathf.Clamp(Mathf.Atan2(local.x,local.z)*Mathf.Rad2Deg,-63,63);
            float pitch=Mathf.Clamp(-Mathf.Atan2(local.y,new Vector2(local.x,local.z).magnitude)*Mathf.Rad2Deg,-22,28);
            gaze=Vector2.MoveTowards(gaze,new Vector2(yaw,pitch)*attention,Time.deltaTime*184);
            skull.localRotation=Quaternion.Euler(gaze.y,gaze.x,-.085f*gaze.x);
        }

        internal void WindUpSlam(float progress)
        {
            if (Down) return;
            float raise=Mathf.SmoothStep(0,1,progress/.54f);
            float swing=Mathf.SmoothStep(0,1,(progress-.77f)/.23f);
            float lift=raise*(1-swing);
            torso.localRotation=Quaternion.Euler(-10*lift+23*swing,0,0);
            skull.localRotation=Quaternion.Euler(16*lift-5*swing,0,0);
            for (int i=0;i<2;i++)
            {
                float side=i==0 ? -1:1;
                (i==0 ? leftArm:rightArm).localRotation=Quaternion.Euler(-151*lift-60*swing,0,side*(13+22*lift));
                elbows[i].localRotation=Quaternion.Euler(-26*lift-8,0,0);
            }
        }

        internal void InspectProduct(float progress, Vector3 target, bool handling)
        {
            float lift=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.28f,.62f,progress));
            float reach=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.06f,.31f,progress));
            float check=Mathf.Sin(Mathf.PI*Mathf.Clamp01((progress-.59f)/.4f));
            float lean=reach*(1-lift);
            torso.localRotation=Quaternion.Euler(lean*12f,-9*reach+15*lift,-3*lean);
            if(!handling){LookToward(target);return;}
            leftArm.localRotation=Quaternion.Euler(-5f-reach*67f+lift*31f,13*reach+9*lift,-6f);
            elbows[0].localRotation=Quaternion.Euler(-7f-69f*lift,check*22f,-14*check);
            if(!bag.activeSelf)
            {
                rightArm.localRotation=Quaternion.Euler(-6f-36f*lift,-30f*lift,5);
                elbows[1].localRotation=Quaternion.Euler(-10f-45f*lift,0,0);
            }
            LookToward(Vector3.Lerp(target,product.transform.position,lift));
        }

        // Solve the two arm segments in world space. The elbow points down and out,
        // and the hands stay linked to the utensils as the head leans toward a bite.
        private Vector3 Reach(int i, Vector3 goal)
        {
            var arm=i==0 ? leftArm : rightArm;
            var offset=goal-arm.position;
            float size=transform.lossyScale.y;
            float d=Mathf.Clamp(offset.magnitude/size,.082f,.434f);
            var axis=offset.normalized;
            var pole=Vector3.ProjectOnPlane(-transform.up+transform.right*(i==0?-.58f:.58f),axis).normalized;
            float a=(.246f*.246f-.189f*.189f+d*d)/(2*d);
            Vector3 upper=axis*a+pole*Mathf.Sqrt(Mathf.Max(0,.246f*.246f-a*a));
            arm.rotation=Quaternion.FromToRotation(-transform.up,upper)*transform.rotation;
            var forearm=elbows[i];
            forearm.rotation=Quaternion.FromToRotation(-transform.up,axis*d-upper)*transform.rotation;
            return forearm.TransformPoint(new Vector3(i==0?-.013f:.013f,-.189f,.013f));
        }

        internal void Dine(float time,Transform utensil,Transform cup,Vector3 plate,Vector3 drink)
        {
            if(Down)return;
            float cycle=time/(2.45f+.25f*Mathf.Sin(blinkOffset));
            bool sip=Mathf.FloorToInt(cycle)%4==2;
            float t=Mathf.Repeat(cycle,1);
            float lift=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.13f,.41f,t))*
                (1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.58f,.82f,t)));
            float chew=t>.5f && !sip ? Mathf.Abs(Mathf.Sin((t-.5f)*Mathf.PI*6)) : 0;
            torso.localRotation=Quaternion.Euler(10f+4*(1-lift),sip ? 5 : -5,0);
            skull.localRotation=Quaternion.Euler(14f-lift*(sip?28:13)+chew*3,sip?6:-6,0);
            mouth.localScale=Vector3.Scale(neutralMouthScale,new Vector3(1,1+lift+chew,1));
            var forward=transform.forward;
            Vector3 palm=Reach(0,Vector3.Lerp(plate-forward*.17f+Vector3.up*.069f,
                mouth.position+forward*.14f-Vector3.up*.04f,sip?0:lift));
            utensil.SetPositionAndRotation(palm, Quaternion.LookRotation(Vector3.Lerp(forward-Vector3.up*.16f,
                (mouth.position-palm).normalized,sip?0:lift),Vector3.up));
            var rim=mouth.position+forward*.075f;
            var tilt=transform.rotation*Quaternion.Euler(-33*lift,0,0);
            var hand=Reach(1,Vector3.Lerp(drink+Vector3.up*.08f-forward*.05f,rim-tilt*Vector3.up*.08f,sip?lift:0));
            float grab=sip ? Mathf.Clamp01(lift*5) : 0;
            cup.SetPositionAndRotation(Vector3.Lerp(drink,hand-tilt*Vector3.up*.08f,grab),
                Quaternion.Slerp(transform.rotation,tilt,grab));
        }
    }
}
