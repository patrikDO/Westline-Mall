using System.Collections.Generic;
using UnityEngine;
using static Westline.MallArt;

namespace Westline
{
    internal static class MallPeople
    {
        internal static MallPersonVisual Build(Transform person, MallArt art, bool cashier, bool thief = false)
        {
            // Keep physical bodies independent from larger conversation triggers.
            // This layer is excluded from static NavMesh bakes.
            var body = Group(person, "Personal space", Vector3.zero);
            body.gameObject.layer = 2;
            var capsule = body.gameObject.AddComponent<CapsuleCollider>();
            capsule.radius = 0.26f;
            capsule.height = 1.79f;
            capsule.center = new Vector3(0, 0.915f, 0);
            var torso = Group(person, "Spine", Vector3.zero);
            var skull = Group(torso, "Neck", Vector3.zero);
            var clothing = new List<Renderer>();
            var skin = new List<Renderer>();
            var details = new List<Renderer>();
            var limbs = new Transform[4];
            var knees = new Transform[2];
            var ankles = new Transform[2];
            var elbows = new Transform[2];
            var eyes = new Transform[2];
            var eyebrows = new Transform[2];
            var jacket = cashier ? art.Teal : art.Coral;
            var trousers = thief ? art.Black : art.Ink;
            var trim = thief ? art.Charcoal : art.Cream;

            clothing.Add(art.Beveled(torso, "Jacket", new(0, 1.13f, 0), new(0.51f, 0.55f, 0.29f), jacket, tapered: true));
            art.Beveled(torso, "Shirt front", new(0, 1.249f, 0.148f), new(0.148f, 0.248f, 0.027f), trim);
            art.Beveled(torso, "Belt", new(0, 0.875f, 0), new(0.415f, 0.058f, 0.28f), trousers);
            skin.Add(art.CompoundBeveled(skull, "Head and neck", art.Skin[0],
                (new(0, 1.436f, 0), new(0.152f, 0.15f, 0.16f)),
                (new(0, 1.65f, 0), new(0.336f, 0.385f, 0.324f)),
                (new(-0.168f, 1.653f, -0.005f), new(0.051f, 0.085f, 0.064f)),
                (new(0.168f, 1.653f, -0.005f), new(0.051f, 0.085f, 0.064f))));
            var nose = art.Beveled(skull, "Nose", new(0, 1.635f, 0.161f), new(0.067f, 0.071f, 0.075f), art.Skin[0]);
            skin.Add(nose);
            details.Add(nose);
            var mouth = art.Beveled(skull, "Mouth", new(0, 1.567f, 0.156f), new(0.064f, 0.015f, 0.019f), art.Wood);
            details.Add(mouth);

            for (int i = 0; i < 2; i++)
            {
                int side = i == 0 ? -1 : 1;
                var eye = eyes[i] = Group(skull, "Eye", new(side * 0.081f, 1.679f, 0.161f));
                details.Add(art.Beveled(eye, "Eye white", Vector3.zero, new(0.061f, 0.038f, 0.018f), art.Cream));
                details.Add(art.Beveled(eye, "Pupil", new(0, -0.003f, 0.012f), new(0.032f, 0.037f, 0.015f), art.Ink));
                var brow = art.Beveled(skull, "Eyebrow", new(side * 0.081f, 1.724f, 0.152f), new(0.068f, 0.016f, 0.022f), art.Ink);
                eyebrows[i] = brow.transform;
                details.Add(brow);

                limbs[i] = Group(torso, "Hip", new(side * 0.115f, 0.855f, 0));
                art.Beveled(limbs[i], "Upper trouser leg", new(0, -0.176f, 0), new(0.2f, 0.382f, 0.209f), trousers, tapered: true);
                var knee = knees[i] = Group(limbs[i], "Knee", new(0, -0.342f, 0));
                art.Beveled(knee, "Lower trouser leg", new(0, -0.174f, 0), new(0.18f, 0.393f, 0.192f), trousers, tapered: true);
                var ankle = ankles[i] = Group(knee, "Ankle", Vector3.zero);
                art.Beveled(ankle, "Sneaker upper", new(0, -0.401f, 0.056f), new(0.21f, 0.148f, 0.328f), thief ? art.Black : art.Cream);
                art.Beveled(ankle, "Sneaker sole", new(0, -0.473f, 0.058f), new(0.213f, 0.057f, 0.338f), thief ? art.Charcoal : art.Plaster);
                details.Add(Block(ankle, "Sneaker lace", new(0, -0.347f, 0.094f), new(0.134f, 0.028f, 0.033f), thief ? art.Black : art.Teal)
                    .GetComponent<Renderer>());

                OffsetPivot(ankle, -.352f);
                var arm = limbs[i + 2] = Group(torso, "Shoulder", new(side * 0.265f, 1.365f, 0));
                clothing.Add(art.Beveled(arm, "Sleeve", new(side * 0.009f, -0.112f, 0), new(0.182f, 0.304f, 0.191f), jacket, tapered: true));
                var elbow=elbows[i]=Group(arm, "Elbow",new(0,-.246f,0));
                clothing.Add(art.Beveled(elbow, "Rolled cuff",new(.009f*side,-.027f,0),new(.149f,.109f,.154f),jacket));
                details.Add(art.Beveled(elbow,"Cuff piping",new(.009f*side,-.074f,0),new(.15f,.019f,.155f),trim));
                skin.Add(art.CompoundBeveled(elbow, side < 0 ? "Left hand" : "Right hand", art.Skin[0],
                    (new(side * 0.013f, -0.114f, 0), new(0.105f, 0.133f, 0.114f)),
                    (new(side * 0.013f, -0.189f, 0.013f), new(0.122f, 0.126f, 0.142f))));
            }

            var hairstyles = thief ? new[] { BuildMask(skull, torso, art) } : Hair(skull, art);
            var product = art.Beveled(elbows[0], "Item for checkout", new(-0.014f, -0.218f, 0.083f),
                new(0.18f, 0.13f, 0.19f), art.Cream);
            product.gameObject.SetActive(false);
            var bag = Group(limbs[3], "Shopping bag", new(0.055f, -0.655f, 0));
            var paper = art.Beveled(bag, "Paper bag", Vector3.zero, new(0.255f, 0.29f, 0.152f), art.Mint);
            Block(bag, "Bag handle", new(0, 0.167f, 0), new(0.135f, 0.071f, 0.026f), art.Wood);
            var logo = Block(bag, "Bag label", new(0, 0, -0.078f), new(0.075f, 0.075f, 0.013f), art.Cream);
            logo.transform.localRotation = Quaternion.Euler(0, 0, 45f);
            bag.gameObject.SetActive(false);

            var glasses = Group(skull, "Glasses", new(0, 1.683f, 0.184f));
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 0.079f;
                Block(glasses, "Upper rim", new(x, 0.034f, 0), new(0.113f, 0.016f, 0.019f), art.Ink);
                Block(glasses, "Lower rim", new(x, -0.035f, 0), new(0.113f, 0.014f, 0.019f), art.Ink);
                Block(glasses, "Outer rim", new(x + side * 0.056f, 0, 0), new(0.014f, 0.082f, 0.019f), art.Ink);
                Block(glasses, "Inner rim", new(x - side * 0.052f, 0, 0), new(0.014f, 0.082f, 0.019f), art.Ink);
            }
            Block(glasses, "Bridge", new(0, 0.005f, 0.013f), new(0.044f, 0.016f, 0.024f), art.Ink);
            details.AddRange(glasses.GetComponentsInChildren<Renderer>(true));
            glasses.gameObject.SetActive(false);

            var satchel = Group(torso, "Canvas satchel", Vector3.zero);
            var strap = art.Beveled(satchel, "Shoulder strap", new(0.018f, 1.166f, 0.166f),
                new(0.052f, 0.52f, 0.025f), art.Soil);
            strap.transform.localRotation = Quaternion.Euler(0, 0, -28f);
            art.Beveled(satchel, "Canvas bag", new(0.193f, 0.913f, 0.09f), new(0.166f, 0.203f, 0.235f), art.Mustard);
            art.Beveled(satchel, "Bag flap", new(0.196f, 0.963f, 0.214f), new(0.161f, 0.104f, 0.025f), art.Soil);
            satchel.gameObject.SetActive(false);

            if (cashier)
            {
                art.Beveled(torso, "Store apron", new(0, 1.05f, 0.159f), new(0.324f, 0.53f, 0.046f), art.Ink);
                Block(torso, "Apron pocket", new(0, 0.93f, 0.189f), new(0.172f, 0.11f, 0.016f), art.Teal);
                Block(torso, "Name badge", new(-0.094f, 1.244f, 0.19f), new(0.11f, 0.049f, 0.021f), art.Mustard);
            }

            // Move each pivot to its anatomical joint without shifting the existing meshes.
            OffsetPivot(skull, 1.418f);
            OffsetPivot(torso, .855f);
            var visual = person.gameObject.AddComponent<MallPersonVisual>();
            visual.ConfigureSkeleton(capsule, torso, skull);
            visual.ConfigureJoints(elbows, ankles);
            visual.Configure(clothing.ToArray(), skin.ToArray(), hairstyles, limbs, knees, eyes, eyebrows, mouth.transform,
                paper, product, glasses.gameObject, satchel.gameObject, details.ToArray());
            return visual;
        }

        private static GameObject BuildMask(Transform skull, Transform torso, MallArt art)
        {
            var mask = Group(skull, "Knit mask", Vector3.zero);
            art.Beveled(mask, "Crown", new(0, 1.803f, -0.013f), new(.414f, .21f, .41f), art.Black);
            art.Beveled(mask, "Folded brim", new(0, 1.757f, 0), new(.431f, .08f, .426f), art.Charcoal);
            art.Beveled(mask, "Face wrap", new(0, 1.545f, .012f), new(.387f, .189f, .402f), art.Black);
            art.Beveled(mask, "Seam", new(0, 1.594f, .212f), new(.285f, .017f, .012f), art.Charcoal);
            art.Beveled(torso, "Bunched hood", new(0, 1.41f, -.069f), new(.54f, .16f, .39f), art.Charcoal);
            art.Beveled(torso, "Black pack", new(0, 1.13f, -.224f), new(.396f, .448f, .21f), art.Charcoal);
            art.Beveled(torso, "Outer pocket", new(0, 1.06f, -.329f), new(.308f, .204f, .054f), art.Black);
            foreach (int side in new[] { -1, 1 })
                Block(torso, "Webbing", new(side * .159f, 1.205f, .146f), new(.048f, .394f, .027f), art.Charcoal);
            return mask.gameObject;
        }

        private static void OffsetPivot(Transform bone, float height)
        {
            var offset = Vector3.up * height;
            bone.localPosition += offset;
            foreach (Transform part in bone) part.localPosition -= offset;
        }

        private static GameObject[] Hair(Transform person, MallArt art)
        {
            var swept = Group(person, "Swept hair", Vector3.zero);
            art.Beveled(swept, "Parted cap", new(0, 1.807f, -0.025f), new(0.379f, 0.177f, 0.351f), art.Ink);
            var fringe = art.Beveled(swept, "Swept fringe", new(-0.065f, 1.785f, 0.126f), new(0.24f, 0.105f, 0.116f), art.Ink);
            fringe.transform.localRotation = Quaternion.Euler(0, 0, -13f);

            var bun = Group(person, "Hair bun", Vector3.zero);
            art.Beveled(bun, "Tied hair", new(0, 1.808f, -0.033f), new(0.354f, 0.165f, 0.317f), art.Soil);
            art.Beveled(bun, "Pulled-back sides", new(0, 1.702f, -0.085f), new(0.347f, 0.232f, 0.188f), art.Soil);
            art.Beveled(bun, "Bun", new(0, 1.825f, -0.189f), new(0.185f, 0.177f, 0.176f), art.Soil);
            Block(bun, "Hair tie", new(0, 1.831f, -0.127f), new(0.113f, 0.109f, 0.049f), art.Coral);

            var cropped = Group(person, "Cropped hair", Vector3.zero);
            art.Beveled(cropped, "Short textured cap", new(0, 1.824f, -0.025f), new(0.359f, 0.118f, 0.33f), art.Ink);
            for (int i = 0; i < 4; i++)
                art.Beveled(cropped, "Crop detail", new(-0.111f + i * 0.076f, 1.872f - i % 2 * 0.01f, 0.026f),
                    new(0.093f, 0.067f, 0.18f), art.Ink);

            var bob = Group(person, "Shoulder-length hair", Vector3.zero);
            art.Beveled(bob, "Crown", new(0, 1.818f, -0.025f), new(0.397f, 0.138f, 0.359f), art.Soil);
            art.Beveled(bob, "Back and ends", new(0, 1.653f, -0.129f), new(0.356f, 0.34f, 0.145f), art.Soil);
            art.Beveled(bob, "Side part", new(0.168f, 1.662f, -0.021f), new(0.096f, 0.33f, 0.23f), art.Soil);

            var cap = Group(person, "Knit beanie", Vector3.zero);
            art.Beveled(cap, "Knit crown", new(0, 1.857f, -0.016f), new(0.374f, 0.173f, 0.337f), art.Packaging[4]);
            art.Beveled(cap, "Folded cuff", new(0, 1.785f, -0.011f), new(0.394f, 0.078f, 0.352f), art.Ink);
            art.Beveled(cap, "Woven patch", new(-0.091f, 1.785f, 0.161f), new(0.058f, 0.043f, 0.018f), art.Mustard);

            var curls = Group(person, "Short curls", Vector3.zero);
            art.CompoundBeveled(curls, "Curled crown", art.Ink,
                (new(0, 1.816f, -0.024f), new(0.371f, 0.143f, 0.338f)),
                (new(-0.111f, 1.882f, 0.051f), new(0.13f, 0.112f, 0.176f)),
                (new(0.005f, 1.901f, 0.068f), new(0.144f, 0.116f, 0.153f)),
                (new(0.112f, 1.873f, 0.053f), new(0.123f, 0.107f, 0.164f)),
                (new(0, 1.873f, -0.082f), new(0.316f, 0.112f, 0.151f)));

            var ponytail = Group(person, "Low ponytail", Vector3.zero);
            art.CompoundBeveled(ponytail, "Hair and side part", art.Soil,
                (new(0, 1.806f, -0.023f), new(0.361f, 0.155f, 0.332f)),
                (new(-0.092f, 1.765f, 0.124f), new(0.165f, 0.107f, 0.091f)),
                (new(0, 1.708f, -0.109f), new(0.345f, 0.152f, 0.141f)));
            art.Beveled(ponytail, "Ponytail tie", new(0, 1.712f, -0.184f), new(0.111f, 0.061f, 0.089f), art.Coral);
            var tail = art.Beveled(ponytail, "Ponytail", new(0, 1.622f, -0.207f), new(0.134f, 0.23f, 0.114f), art.Soil, tapered: true);
            tail.transform.localRotation = Quaternion.Euler(-12f, 0, 0);

            return new[] { swept.gameObject, bun.gameObject, cropped.gameObject, bob.gameObject, cap.gameObject,
                curls.gameObject, ponytail.gameObject };
        }
    }
}
