using UnityEngine;

namespace Westline
{
    public sealed partial class MallPersonVisual : MonoBehaviour
    {
        [SerializeField] private Renderer[] clothes;
        [SerializeField] private Renderer[] skin;
        [SerializeField] private GameObject[] hairstyles;
        [SerializeField] private Transform leftLeg;
        [SerializeField] private Transform rightLeg;
        [SerializeField] private Transform[] knees;
        [SerializeField] private Transform[] eyes;
        [SerializeField] private Transform[] eyebrows;
        [SerializeField] private Transform mouth;
        [SerializeField] private Vector3 neutralMouthScale;
        [SerializeField] private Transform leftArm;
        [SerializeField] private Transform rightArm;
        [SerializeField] private Renderer bagPaper;
        [SerializeField] private Renderer product;
        [SerializeField] private GameObject bag;
        [SerializeField] private GameObject glasses;
        [SerializeField] private GameObject satchel;
        [SerializeField] private Renderer[] fineDetails;

        [SerializeField] private CapsuleCollider personalSpace;
        [SerializeField] private Transform torso, skull;
        private MallKnockdown knockdown;
        internal bool Down => knockdown != null && knockdown.isActiveAndEnabled;

        internal void ConfigureSkeleton(CapsuleCollider capsule, Transform spine, Transform neck)
        {
            personalSpace = capsule;
            torso = spine;
            skull = neck;
        }

        // Shared impact entry for the fists and future crowd events.
        internal bool KnockBack(Vector3 velocity)
        {
            if (!isActiveAndEnabled || Down || torso == null) return false;
            ResetJoints();
            if (knockdown == null)
            {
                knockdown = gameObject.AddComponent<MallKnockdown>();
                knockdown.Bind(personalSpace, new[] { torso, skull, leftArm, rightArm, leftLeg, rightLeg, knees[0], knees[1] });
            }
            knockdown.Launch(velocity);
            return true;
        }

        private float step;
        private float blinkOffset;
        private bool eyesClosed;
        private bool reducedDetail;
        private float nextDetailCheck;
        private float checkoutExpressionEndsAt;

        internal Transform LeftArm => leftArm;
        internal Transform HeadAnchor => skull;
        internal Vector3 HeadPosition => skull.TransformPoint(new Vector3(0, .45f, 0));
        private Transform uniform;
        internal Transform Uniform => uniform != null ? uniform : uniform = MallArt.Group(torso, "Uniform", -torso.localPosition);

        internal void Configure(Renderer[] clothing, Renderer[] skinParts, GameObject[] hair, Transform[] limbs,
            Transform[] kneeJoints, Transform[] eyePivots, Transform[] browPivots, Transform mouthMesh,
            Renderer shoppingBagPaper, Renderer itemForCheckout, GameObject eyewear, GameObject canvasSatchel, Renderer[] detailRenderers)
        {
            clothes = clothing;
            skin = skinParts;
            hairstyles = hair;
            leftLeg = limbs[0];
            rightLeg = limbs[1];
            knees = kneeJoints;
            eyes = eyePivots;
            eyebrows = browPivots;
            mouth = mouthMesh;
            neutralMouthScale = mouth.localScale;
            leftArm = limbs[2];
            rightArm = limbs[3];
            bagPaper = shoppingBagPaper;
            product = itemForCheckout;
            bag = shoppingBagPaper.transform.parent.gameObject;
            glasses = eyewear;
            satchel = canvasSatchel;
            fineDetails = detailRenderers;
        }

        internal void Dress(int variation, Material clothesColor, Material skinColor, bool visitor = false)
        {
            foreach (var part in clothes)
                part.sharedMaterial = clothesColor;
            foreach (var part in skin)
                part.sharedMaterial = skinColor;

            int style = variation % hairstyles.Length;
            for (int i = 0; i < hairstyles.Length; i++)
                hairstyles[i].SetActive(i == style);
            glasses.SetActive(variation % 5 == 1);
            satchel.SetActive(visitor && variation % 7 is 2 or 4);
            step = variation * 1.7f;
            pace = 0;
            gaze = Vector2.zero;
            ResetJoints();
            blinkOffset = variation * 0.77f;
            nextDetailCheck = 0f;
            ClearCheckoutExpression();
            Blink();
        }

        internal void GuardCap(MallArt art)
        {
            foreach (var hair in hairstyles) hair.SetActive(false);
            glasses.SetActive(false);
            var cap = MallArt.Group(skull, "Patrol cap", Vector3.down * 1.418f);
            art.Beveled(cap, "Peaked cap", new(0, 1.818f, -.01f), new(.411f, .159f, .401f), art.Navy);
            art.Beveled(cap, "Visor", new(0, 1.754f, .186f), new(.40f, .035f, .21f), art.Ink);
            MallArt.Block(cap, "Badge", new(0, 1.821f, .194f), new(.07f, .071f, .015f), art.Mustard);
        }

        internal void DressBranchCashier(string leaseId, Material[] skinTones)
        {
            // Branch staff keep their appearance when a lease moves or the mall is reloaded.
            uint value = 0;
            foreach (char letter in leaseId)
                value = unchecked(value * 31 + letter);
            int variation = (int)(value % (uint)(hairstyles.Length * skinTones.Length * 5));
            var complexion = skinTones[(variation / hairstyles.Length) % skinTones.Length];
            Dress(variation, clothes[0].sharedMaterial, complexion);
        }

        internal bool Walk(float speed, float deltaTime)
        {
            if (Down) return false;
            return Stride(speed,deltaTime);
        }

        internal void Dance(float beats,int variation)
        {
            if (Down) return;
            ResetJoints();
            float phase=(beats+.028f*(variation%3))*Mathf.PI;
            float sway=Mathf.Sin(phase);
            float kick=Mathf.Cos(phase);
            float left=Mathf.Max(0,kick), right=Mathf.Max(0,-kick);
            float bounce=kick*kick;
            torso.localRotation=Quaternion.Euler(5*bounce,12*sway,-8*sway);
            skull.localRotation=Quaternion.Euler(9*bounce-5,-8*sway,5*sway);
            leftLeg.localRotation=Quaternion.Euler(-32*left,0,-6*left);
            rightLeg.localRotation=Quaternion.Euler(-32*right,0,6*right);
            knees[0].localRotation=Quaternion.Euler(47*left,0,0);
            knees[1].localRotation=Quaternion.Euler(47*right,0,0);
            float lift=variation%3==0 ? 136 : 97;
            leftArm.localRotation=Quaternion.Euler(-lift-47*kick,12*sway,30+16*sway);
            rightArm.localRotation=bag.activeSelf ? Quaternion.Euler(14*sway,0,-12) :
                Quaternion.Euler(-lift+47*kick,-12*sway,-30+16*sway);
            Blink();
        }

        internal void EndDance()
        {
            torso.localRotation=Quaternion.identity;
            skull.localRotation=Quaternion.identity;
            Walk(0,0);
        }

        internal void Cheer()
        {
            float wave=15f*Mathf.Sin(Time.time*15+step);
            leftArm.localRotation=Quaternion.Euler(-149f+wave,0,-29f+wave*.4f);
            if (!bag.activeSelf)
                rightArm.localRotation=Quaternion.Euler(-149f-wave,0,29f+wave*.4f);
        }

        internal Vector3 CarryLunch()
        {
            RelaxElbows();
            float lift = -59f + 1.8f * Mathf.Sin(step * 2f);
            leftArm.localRotation = Quaternion.Euler(lift, 12f, 0);
            rightArm.localRotation = Quaternion.Euler(lift, -12f, 0);
            var palms = .5f * (leftArm.TransformPoint(-.013f,-.435f,.013f) +
                                rightArm.TransformPoint(.013f,-.435f,.013f));
            return palms + Vector3.up * .074f + transform.forward * .035f;
        }

        internal void CarryPurchase(Material bagColor)
        {
            bagPaper.sharedMaterial = bagColor;
            bag.SetActive(true);
        }

        internal void ClearPurchase() => bag.SetActive(false);

        internal void HoldProduct(Material color)
        {
            product.sharedMaterial = color;
            product.gameObject.SetActive(true);
        }

        internal void ClearProduct() => product.gameObject.SetActive(false);

        internal void GuardStrike(float progress)
        {
            float extend = Mathf.Sin(Mathf.Clamp01(progress * 1.6f) * Mathf.PI);
            leftArm.localRotation = Quaternion.Euler(-58f, 15f, 12f);
            rightArm.localRotation = Quaternion.Euler(-48f - 63f * extend, -18f, -6f);
        }

        internal void BrowseProduct()
        {
            float reach = Mathf.Sin(Time.time * 3f + step) * 16f;
            leftArm.localRotation = Quaternion.Euler(-28f - reach, 0f, 7f);
        }

        internal void ReturnProduct(float progress)
        {
            float gesture = Mathf.Sin(progress * Mathf.PI);
            float reach = gesture * 23f;
            leftArm.localRotation = Quaternion.Euler(-38f - reach, 0f, 8f);
            if (!bag.activeSelf)
                rightArm.localRotation = Quaternion.Euler(-11f - gesture * 26f, 0f, -gesture * 18f);
        }

        internal void WaitAtCheckout(float impatience)
        {
            if (bag.activeSelf)
                return;
            float shift = 0.5f + Mathf.Sin(Time.time * 2.4f + blinkOffset) * 0.5f;
            rightArm.localRotation = Quaternion.Euler(-6f - shift * (6f + impatience * 27f), 0f, -4f - impatience * 11f);
        }

        internal void ReactToCheckout(bool purchased)
        {
            checkoutExpressionEndsAt = Time.time + (purchased ? 1.25f : 0.95f);
            eyebrows[0].localRotation = Quaternion.Euler(0f, 0f, purchased ? -7f : 18f);
            eyebrows[1].localRotation = Quaternion.Euler(0f, 0f, purchased ? 7f : -9f);
            Vector3 expressionScale = purchased ? new(1.24f, 0.92f, 1f) : new(0.72f, 1.55f, 1f);
            mouth.localScale = Vector3.Scale(neutralMouthScale, expressionScale);
        }

        private void ClearCheckoutExpression()
        {
            checkoutExpressionEndsAt = 0f;
            eyebrows[0].localRotation = Quaternion.identity;
            eyebrows[1].localRotation = Quaternion.identity;
            mouth.localScale = neutralMouthScale;
        }

        internal void Work(float scan)
        {
            if (Down) return;
            ResetJoints();
            float idle = Mathf.Sin(Time.time * 2.15f) * 2.8f;
            float holding = product.gameObject.activeSelf ? -41f + 8f * scan : -9f;
            leftArm.localRotation = Quaternion.Euler(holding + idle, 0f, 4f);
            rightArm.localRotation = Quaternion.Euler(-11f - 53f * scan - idle, 0f, -4f);
            Blink();
        }

        private void Blink()
        {
            RefreshDetailDistance();
            if (checkoutExpressionEndsAt > 0f && Time.time >= checkoutExpressionEndsAt)
                ClearCheckoutExpression();
            bool closed = Mathf.Repeat(Time.time + blinkOffset, 4.7f) > 4.55f;
            if (closed == eyesClosed)
                return;

            eyesClosed = closed;
            Vector3 scale = new(1f, closed ? 0.16f : 1f, 1f);
            foreach (var eye in eyes)
                eye.localScale = scale;
        }

        private void RefreshDetailDistance()
        {
            if (Time.unscaledTime < nextDetailCheck)
                return;
            nextDetailCheck = Time.unscaledTime + 0.35f;

            var view = Camera.main;
            float threshold = reducedDetail ? 20f : 24f;
            bool reduce = view != null && (view.transform.position - transform.position).sqrMagnitude > threshold * threshold;
            if (reduce == reducedDetail)
                return;
            reducedDetail = reduce;
            foreach (var detail in fineDetails)
                detail.enabled = !reduce;
        }

        internal void PlayTabletop(float time)
        {
            float reach = Mathf.Sin(time * 3.2f + step) * 11f;
            leftArm.localRotation = Quaternion.Euler(-32f - reach, 0f, 9f);
            rightArm.localRotation = Quaternion.Euler(-37f + reach, 0f, -9f);
        }

        internal void Sit(bool eating = false)
        {
            var thigh = Quaternion.Euler(-84f, 0f, 0f);
            var shin = Quaternion.Euler(84f, 0f, 0f);
            leftLeg.localRotation = thigh;
            rightLeg.localRotation = thigh;
            knees[0].localRotation = shin;
            knees[1].localRotation = shin;
            ResetJoints();
            float idle = Mathf.Sin(Time.time * 1.85f + blinkOffset);
            torso.localRotation=Quaternion.Euler(eating ? 8 : -4f+idle*1.3f,0,0);
            leftArm.localRotation=Quaternion.Euler(-37f+idle*4f,0,7);
            rightArm.localRotation=Quaternion.Euler(-40f,0,-7f);
            skull.localRotation=Quaternion.Euler(eating ? 12f : idle*3f, eating ? 0f : idle*23f,0);
            if(checkoutExpressionEndsAt<=0) mouth.localScale=neutralMouthScale;
            Blink();
        }
    }
}
