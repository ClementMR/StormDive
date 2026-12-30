using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace Sillage
{
    public sealed partial class PilotVisual
    {
        // Trois jeux de géométrie Blender partagés par le vestiaire, le salon et la partie.
        // La tenue et la voile peuvent être sélectionnées indépendamment.
        sealed class Look
        {
            public Mesh clothing, wing;
            public Material cloth;
        }
        static readonly Look[] Wardrobe = new Look[4];

        SkinnedMeshRenderer dressedPilot;
        MeshRenderer originalWing, alternateWing;
        MeshFilter wingFilter;
        int worn = -1, flying = -1;

        public void Dress(int skin, int glider)
        {
            if (!sail) Setup(0);
            skin = Mathf.Clamp(skin, 0, Wardrobe.Length - 1);
            glider = Mathf.Clamp(glider, 0, Wardrobe.Length - 1);

            if (worn != skin)
            {
                if (!dressedPilot) dressedPilot = GetComponent<SkinnedMeshRenderer>();
                var outfit = Collection(skin);
                dressedPilot.sharedMesh = outfit.clothing;
                dressedPilot.sharedMaterial = outfit.cloth;
                dressedPilot.localBounds = new Bounds(Vector3.up * .94f, new Vector3(2.2f, 2.45f, 2.8f));
                worn = skin;
            }

            if (flying == glider) return;
            if (!originalWing) originalWing = sail.GetComponent<MeshRenderer>();
            originalWing.enabled = glider == 0;
            if (glider != 0)
            {
                var look = Collection(glider);
                // Ce seul enfant hérite de l'animation et de l'ouverture de la voile
                // standard. Les poignées restent à (+/-0,46; -0,39; 0,16) en local.
                if (!wingFilter)
                {
                    wingFilter = RenderPart(sail, "Planeur", look.wing, look.cloth);
                    alternateWing = wingFilter.GetComponent<MeshRenderer>();
                }
                wingFilter.sharedMesh = look.wing;
                alternateWing.sharedMaterial = look.cloth;
            }
            if (alternateWing) alternateWing.enabled = glider != 0;
            flying = glider;
        }

        static Look Collection(int id)
        {
            var cached = Wardrobe[id];
            if (cached != null && cached.clothing && cached.cloth && cached.wing) return cached;
            if (id == 0)
                return Wardrobe[0] = new Look { clothing = suit, cloth = Fabric(0), wing = Parts["Sail"] };

            var file = Resources.Load<TextAsset>("Pilot/Tenue" + id);
            using var input = new BinaryReader(new MemoryStream(file.bytes));
            var colors = new Color32[input.ReadByte()];
            for (int i = 0; i < colors.Length; i++)
                colors[i] = new Color32(input.ReadByte(), input.ReadByte(), input.ReadByte(), 255);

            var tint = new Texture2D(colors.Length, 1, TextureFormat.RGBA32, false)
            {
                name = "Pigments " + id, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Point
            };
            tint.SetPixels32(colors);
            tint.Apply(false, true);
            var cloth = new Material(Fabric(0)) { name = "Tenue " + id };
            cloth.SetTexture("_BaseMap", tint);

            var extras = new Dictionary<string, Mesh>();
            int count = input.ReadByte();
            for (int i = 0; i < count; i++)
            {
                var label = input.ReadString();
                extras.Add(label, ReadAccessory(input, label, colors.Length));
            }

            // Chaque pièce est exprimée dans l'espace de l'os visé, comme le modèle
            // principal. La fusion évite un rendu distinct par accessoire.
            var group = new List<CombineInstance>();
            var weights = new List<BoneWeight>();
            void Attach(Mesh mesh, int bone)
            {
                group.Add(new CombineInstance { mesh = mesh, transform = Matrix4x4.identity });
                var weight = new BoneWeight { boneIndex0 = bone, weight0 = 1 };
                for (int j = 0; j < mesh.vertexCount; j++) weights.Add(weight);
            }
            for (int i = 0; i < Segments.Length; i++)
                Attach(Parts[Segments[i]], i);

            Attach(extras["Coat"], 1);
            Attach(extras["Mask"], 2);
            foreach (int side in new[] { 0, 6 })
            {
                Attach(extras["Cuff"], 5 + side);
                Attach(extras["Pauldron"], 7 + side);
            }
            var model = new Mesh
            {
                name = "Combinaison " + id,
                indexFormat = weights.Count < 65535 ? IndexFormat.UInt16 : IndexFormat.UInt32
            };
            model.CombineMeshes(group.ToArray());
            model.bindposes = suit.bindposes;
            model.boneWeights = weights.ToArray();
            foreach (var pair in extras)
                if (pair.Key != "Wing") Destroy(pair.Value);
            return Wardrobe[id] = new Look { clothing = model, wing = extras["Wing"], cloth = cloth };
        }

        static Mesh ReadAccessory(BinaryReader input, string label, int paletteSize)
        {
            Vector3 Read3() => new(input.ReadSingle(), input.ReadSingle(), input.ReadSingle());
            int count = input.ReadInt32();
            var triangles = new int[input.ReadInt32()];
            var points = new Vector3[count];
            var normals = new Vector3[count];
            var uv = new Vector2[count];
            for (int i = 0; i < count; i++)
            {
                points[i] = Read3();
                normals[i] = Read3();
                uv[i] = new Vector2((input.ReadByte() + .5f) / paletteSize, .5f);
            }
            for (int i = 0; i < triangles.Length; i++) triangles[i] = input.ReadUInt16();
            return new Mesh { name = label, vertices = points, normals = normals, uv = uv, triangles = triangles };
        }
    }
}
