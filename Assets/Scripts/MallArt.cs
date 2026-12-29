using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Westline
{
    internal sealed class MallArt
    {
        private readonly Shader lit;
        private readonly Font font;
        private readonly Material textMaterial;
        private readonly Texture2D floorTexture, carpetTexture;
        private readonly List<Material> paintMaterials = new();
        private readonly List<Mesh> combinedFixtures = new();
        private Mesh bevelMesh;
        private Mesh fittedMesh;
        private Mesh arrowPaint;
        private readonly Dictionary<string, Mesh> characterMeshes = new();

        public readonly Material Ink, Teal, Mint, Coral, Mustard, Cream, Plaster, Wood, Floor, Glass, Lamp, Leaf, Soil;
        internal readonly Material Carpet, Wool, Walnut, Stone, Navy, Bronze, Linen, Frost, Window;
        internal readonly Material BannerPurple, BannerGold, BannerIce, Signal, Black, Charcoal;
        public readonly Material[] Packaging;
        public readonly Material[] Jackets;
        public readonly Material[] Skin;

        public MallArt(Shader shader, Shader worldTextShader)
        {
            lit = shader;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            textMaterial = new Material(worldTextShader != null ? worldTextShader : Shader.Find("Westline/World Text"))
            {
                name = "Depth-tested lettering",
                mainTexture = font.material.mainTexture
            };
            // The world text shader also draws depth-tested, unlit instrument lights with vertex colors.
            Signal = new Material(textMaterial.shader) { name = "Instrument lights", mainTexture = Texture2D.whiteTexture };
            paintMaterials.Add(Signal);
            Font.textureRebuilt += RefreshFontAtlas;
            Carpet = Paint("Herringbone blue", 0x566878);
            Wool = Paint("Woven blue grey", 0x7D939E);
            Walnut = Paint("American walnut", 0x86523D);
            Stone = Paint("Warm limestone", 0xE4DFD3);
            Navy = Paint("Office steel", 0x23334C);
            Bronze = Paint("Satin brass", 0xE4B570, 0.32f);
            Linen = Paint("Woven linen", 0xCBBEAA);
            Frost = Paint("Window film", 0xBCD7D9);
            Ink = Paint("Midnight teal", 0x233D42);
            Black = Paint("Black canvas", 0x14151A);
            Charcoal = Paint("Charcoal knit", 0x2C2C33);
            BannerPurple = Paint("Aubergine enamel", 0x452459);
            BannerGold = Paint("Golden enamel", 0xF4BE49, 0.22f);
            BannerIce = Paint("Glacier enamel", 0x69D8FF, 0.22f);
            BannerIce.EnableKeyword("_EMISSION");
            BannerIce.SetColor("_EmissionColor", new Color(0.065f, 0.28f, 0.42f));
            BannerGold.EnableKeyword("_EMISSION");
            BannerGold.SetColor("_EmissionColor", new Color(0.39f, 0.25f, 0.026f));
            Teal = Paint("Deep lagoon", 0x26766E);
            Mint = Paint("Sea glass", 0x83C9AF);
            Coral = Paint("Peach enamel", 0xDB7F66);
            Mustard = Paint("Marigold", 0xDFAD55);
            Cream = Paint("Vanilla", 0xF9EBD1);
            Plaster = Paint("Oat plaster", 0xE2D4BA);
            Wood = Paint("Honey oak", 0xAD7545);
            Leaf = Paint("Bay leaf", 0x478568);
            Soil = Paint("Potting soil", 0x514033);
            Lamp = Paint("Light diffuser", 0xFFF1CA);
            Lamp.EnableKeyword("_EMISSION");
            Lamp.SetColor("_EmissionColor", new Color(0.55f, 0.43f, 0.23f));

            Floor = Paint("Mall terrazzo", 0xFFFFFF, 0.14f);
            floorTexture = Terrazzo();
            Floor.mainTexture = floorTexture;
            Floor.mainTextureScale = Vector2.one * (MallLayout.SectionSize / 4f);

            // A dedicated transparent pass also survives player shader variant stripping.
            Glass = new Material(Resources.Load<Shader>("Westline/Glazing"))
            {
                name = "Storefront glass", color = new Color(.66f,.86f,.82f,.19f)
            };
            paintMaterials.Add(Glass);

            Window = new Material(Glass) { name = "Office glazing", color = new Color(0.69f, 0.8f, 0.94f, 0.12f) };
            paintMaterials.Add(Window);
            carpetTexture = new Texture2D(128, 128) { name = "Loop pile", wrapMode = TextureWrapMode.Repeat };
            var weave = new Color32[128 * 128];
            var random = new System.Random(14);
            for (int i = 0; i < weave.Length; i++)
            {
                int x = i % 128, y = i / 128;
                int bias = ((x / 32 + y / 32) % 2 == 0 ? x : y) % 4;
                byte value = (byte)(219 + bias * 4 + random.Next(22));
                weave[i] = new Color32(value, value, value, 255);
            }
            carpetTexture.SetPixels32(weave);
            carpetTexture.Apply(true, true);
            Carpet.mainTexture = carpetTexture;
            Carpet.mainTextureScale = new Vector2(12, 8);

            Packaging = new[] { Coral, Mint, Mustard, Paint("Blue foil", 0x617DC1), Paint("Lilac foil", 0x9B78B4) };
            Jackets = new[] { Coral, Teal, Mustard, Packaging[3], Packaging[4], Paint("Denim", 0x415E7A) };
            Skin = new[] { Paint("Sand", 0xDFA784), Paint("Umber", 0x93634E), Paint("Rose beige", 0xF1BFA0),
                Paint("Copper", 0xBC845D), Paint("Chestnut", 0x794E3B) };
        }

        private void RefreshFontAtlas(Font changedFont)
        {
            if (changedFont == font)
                textMaterial.mainTexture = font.material.mainTexture;
        }

        // One flat, downward-facing stencil shared by every block.
        internal void PaintArrow(Transform root, Material paint, float scale, float offset)
        {
            if (arrowPaint == null)
            {
                arrowPaint = new Mesh { name = "Office arrow stencil" };
                arrowPaint.vertices = new Vector3[]
                {
                    new(-0.91f, 0, -1.8f), new(0.91f, 0, -1.8f), new(0.91f, 0, 0.2f),
                    new(1.96f, 0, 0.2f), new(0, 0, 2.42f), new(-1.96f, 0, 0.2f), new(-0.91f, 0, 0.2f)
                };
                arrowPaint.triangles = new[] { 0, 1, 2, 0, 2, 6, 3, 4, 5 };
                arrowPaint.RecalculateNormals();
                arrowPaint.UploadMeshData(true);
            }
            var layer = Group(root, "Paint", Vector3.down * offset);
            layer.localScale = Vector3.one * scale;
            layer.gameObject.AddComponent<MeshFilter>().sharedMesh = arrowPaint;
            var renderer = layer.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = paint;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        public void Dispose()
        {
            Font.textureRebuilt -= RefreshFontAtlas;
            Object.Destroy(textMaterial);
            Object.Destroy(floorTexture);
            Object.Destroy(carpetTexture);
            foreach (var material in paintMaterials)
                Object.Destroy(material);
            foreach (var mesh in combinedFixtures)
                Object.Destroy(mesh);
            if (bevelMesh != null)
                Object.Destroy(bevelMesh);
            if (fittedMesh != null)
                Object.Destroy(fittedMesh);
            if (arrowPaint != null) Object.Destroy(arrowPaint);
        }

        internal void BatchFixtures(Transform root, Transform movingPart = null, bool releaseWithScope = false)
        {
            var groups = new Dictionary<(Material, ShadowCastingMode, bool), List<MeshFilter>>();
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh == null || !filter.sharedMesh.isReadable || filter.sharedMesh.subMeshCount != 1 ||
                    !ActiveInside(filter.transform, root) ||
                    movingPart != null && filter.transform.IsChildOf(movingPart) ||
                    !filter.TryGetComponent<MeshRenderer>(out var renderer) || !renderer.enabled || renderer.sharedMaterial == null)
                    continue;
                if (renderer.sharedMaterial.renderQueue >= (int)RenderQueue.Transparent)
                    continue;

                var key = (renderer.sharedMaterial, renderer.shadowCastingMode, renderer.receiveShadows);
                if (!groups.TryGetValue(key, out var parts))
                {
                    parts = new List<MeshFilter>();
                    groups.Add(key, parts);
                }
                parts.Add(filter);
            }

            Matrix4x4 toLocal = root.worldToLocalMatrix;
            foreach (var ((material, shadowMode, receiveShadows), parts) in groups)
            {
                if (parts.Count < 2)
                    continue;

                var pieces = new CombineInstance[parts.Count];
                for (int i = 0; i < parts.Count; i++)
                {
                    var part = parts[i];
                    pieces[i] = new CombineInstance
                    {
                        mesh = part.sharedMesh,
                        transform = toLocal * part.transform.localToWorldMatrix
                    };
                }

                var mesh = new Mesh { name = $"{root.name} / {material.name}", indexFormat = IndexFormat.UInt32 };
                mesh.CombineMeshes(pieces);
                if (mesh.vertexCount == 0)
                {
                    Object.Destroy(mesh);
                    continue;
                }
                mesh.UploadMeshData(true);
                var batch = Group(root, $"Combined {material.name} fixtures", Vector3.zero).gameObject;
                batch.AddComponent<MeshFilter>().sharedMesh = mesh;
                if (releaseWithScope)
                    batch.AddComponent<MallFixtureBatch>().Own(mesh);
                else
                    combinedFixtures.Add(mesh);
                var combined = batch.AddComponent<MeshRenderer>();
                combined.sharedMaterial = material;
                combined.shadowCastingMode = shadowMode;
                combined.receiveShadows = receiveShadows;
                foreach (var part in parts)
                    part.GetComponent<MeshRenderer>().enabled = false;
            }
        }

        private static bool ActiveInside(Transform part, Transform root)
        {
            for (var current = part; current != root; current = current.parent)
                if (!current.gameObject.activeSelf)
                    return false;
            return true;
        }

        private Material Paint(string name, int rgb, float gloss = 0.05f)
        {
            var material = new Material(lit)
            {
                name = name,
                color = new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255)
            };
            material.SetFloat("_Glossiness", gloss);
            paintMaterials.Add(material);
            return material;
        }

        private static Texture2D Terrazzo()
        {
            const int size = 128;
            var pixels = new Color32[size * size];
            var random = new System.Random(44);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int baseValue = ((x / 32 + y / 32) % 2 == 0) ? 227 : 217;
                if (x % 32 == 0 || y % 32 == 0)
                    baseValue -= 28;
                int chip = random.Next(100) < 11 ? random.Next(-47, 12) : random.Next(-3, 4);
                pixels[y * size + x] = new Color32((byte)(baseValue + chip), (byte)(baseValue + chip - 13),
                    (byte)(baseValue + chip - 27), 255);
            }

            var texture = new Texture2D(size, size) { name = "Terrazzo tiles", wrapMode = TextureWrapMode.Repeat };
            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }

        public TextMesh Lettering(Transform parent, string text, Vector3 position, float size, Color color,
            TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            var root = Group(parent, text.Replace('\n', ' '), position);
            var label = root.gameObject.AddComponent<TextMesh>();
            label.text = text;
            label.font = font;
            label.fontSize = 64;
            label.characterSize = size;
            label.fontStyle = FontStyle.Bold;
            label.anchor = anchor;
            label.alignment = anchor == TextAnchor.MiddleLeft ? TextAlignment.Left : TextAlignment.Center;
            label.color = color;
            if (!root.TryGetComponent<MeshRenderer>(out var renderer))
                renderer = root.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = textMaterial;
            return label;
        }

        public static Transform Group(Transform parent, string name, Vector3 position, float yaw = 0f)
        {
            var group = new GameObject(name).transform;
            group.SetParent(parent, false);
            group.SetLocalPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            return group;
        }

        public static GameObject Block(Transform parent, string name, Vector3 position, Vector3 size,
            Material material, bool solid = false) => Shape(PrimitiveType.Cube, parent, name, position, size, material, solid);

        public static GameObject Shape(PrimitiveType type, Transform parent, string name, Vector3 position,
            Vector3 size, Material material, bool solid = false)
        {
            var shape = GameObject.CreatePrimitive(type);
            shape.name = name;
            shape.transform.SetParent(parent, false);
            shape.transform.localPosition = position;
            shape.transform.localScale = size;
            shape.GetComponent<Renderer>().sharedMaterial = material;
            if (!solid)
            {
                var collider = shape.GetComponent<Collider>();
                collider.enabled = false;
                if (Application.isPlaying)
                    UnityEngine.Object.Destroy(collider);
                else
                    UnityEngine.Object.DestroyImmediate(collider);
            }
            return shape;
        }

        public Renderer Beveled(Transform parent, string name, Vector3 position, Vector3 size, Material material, bool tapered = false)
        {
            var mesh = tapered ? (fittedMesh ??= BeveledMesh(0.79f)) : (bevelMesh ??= BeveledMesh());

            var part = Group(parent, name, position);
            part.localScale = size;
            part.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = part.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            return renderer;
        }

        internal Renderer CompoundBeveled(Transform parent, string name, Material material,
            params (Vector3 Position, Vector3 Size)[] parts)
        {
            if (!characterMeshes.TryGetValue(name, out var mesh))
            {
                bevelMesh ??= BeveledMesh();
                var pieces = new CombineInstance[parts.Length];
                for (int i = 0; i < parts.Length; i++)
                    pieces[i] = new CombineInstance
                    {
                        mesh = bevelMesh,
                        transform = Matrix4x4.TRS(parts[i].Position, Quaternion.identity, parts[i].Size)
                    };
                mesh = new Mesh { name = name };
                mesh.CombineMeshes(pieces);
                mesh.UploadMeshData(true);
                characterMeshes.Add(name, mesh);
                combinedFixtures.Add(mesh);
            }

            var display = Group(parent, name, Vector3.zero).gameObject;
            display.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = display.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            return renderer;
        }

        private static Mesh BeveledMesh(float hemWidth = 1f)
        {
            var outline = new Vector2[]
            {
                new(-0.34f, -0.5f), new(0.34f, -0.5f), new(0.5f, -0.34f), new(0.5f, 0.34f),
                new(0.34f, 0.5f), new(-0.34f, 0.5f), new(-0.5f, 0.34f), new(-0.5f, -0.34f)
            };
            float[] heights = { -0.5f, -0.36f, 0.36f, 0.5f };
            float[] widths = { 0.76f, 1f, 1f, 0.76f };
            var vertices = new List<Vector3>();
            var triangles = new List<int>();

            Vector3 Point(int ring, int index)
            {
                var corner = outline[index] * (widths[ring] * Mathf.Lerp(hemWidth, 1f, heights[ring] + 0.5f));
                return new Vector3(corner.x, heights[ring], corner.y);
            }

            for (int i = 0; i < outline.Length; i++)
            {
                int next = (i + 1) % outline.Length;
                for (int ring = 0; ring < heights.Length - 1; ring++)
                {
                    int start = vertices.Count;
                    vertices.Add(Point(ring, i));
                    vertices.Add(Point(ring + 1, i));
                    vertices.Add(Point(ring + 1, next));
                    vertices.Add(Point(ring, next));
                    triangles.AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
                }

                int cap = vertices.Count;
                int top = heights.Length - 1;
                vertices.AddRange(new[] { new Vector3(0, heights[0], 0), Point(0, i), Point(0, next),
                    new Vector3(0, heights[top], 0), Point(top, next), Point(top, i) });
                triangles.AddRange(new[] { cap, cap + 1, cap + 2, cap + 3, cap + 4, cap + 5 });
            }

            var mesh = new Mesh { name = "Faceted character shape" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            return mesh;
        }
    }

}
