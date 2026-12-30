using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Sillage
{
    /// <summary>
    /// Articulations rigides, un seul rendu de peau par combinaison. Les axes et les
    /// longueurs correspondent aux pivots de Tools/Pilot.py. Tout est local aux pieds.
    /// </summary>
    public sealed partial class PilotVisual : MonoBehaviour
    {
        static readonly string[] Segments = {
            "Hips", "Body", "Head", "Ribbon",
            "Thigh", "Shin", "Boot", "Upper", "Lower", "Hand",
            "ThighL", "ShinL", "BootL", "UpperL", "LowerL", "HandL"
        };
        static readonly float[] Barrels = { .515f, .591f, .724f };
        static readonly Dictionary<string, Mesh> Parts = new();
        static readonly Material[] Paint = new Material[12];
        static Color32[] palette;
        static Mesh suit;

        readonly Transform[] bones = new Transform[Segments.Length];
        Transform sail, equipment;
        MeshFilter held;
        int previous = -2;
        float step, run, duck, skid, focus, flight, jump, breath, swing, lastKick;
        Vector3 lastPosition, strideAxis = Vector3.forward;
        bool fitFeet;

        public Vector3 Muzzle => previous >= 0 && previous < Barrels.Length
            ? equipment.TransformPoint(new Vector3(0, .006f, Barrels[previous]))
            : transform.TransformPoint(new Vector3(.21f, 1.34f, .65f));

        // Le fichier binaire contient les maillages Blender déjà exprimés dans
        // le repère Unity. Les sommets partagent une texture de 24 échantillons.
        static void Load()
        {
            if (suit) return;
            Parts.Clear();
            ReadParts("Pilot/Atelier");
            ReadParts("Pilot/Grenades");
            BuildSuit();
        }

        static void ReadParts(string path)
        {
            var asset = Resources.Load<TextAsset>(path);
            using var input = new BinaryReader(new MemoryStream(asset.bytes));
            palette = new Color32[input.ReadByte()];
            for (int i = 0; i < palette.Length; i++)
                palette[i] = new Color32(input.ReadByte(), input.ReadByte(), input.ReadByte(), 255);

            int count = input.ReadByte();
            for (int k = 0; k < count; k++)
            {
                string key = input.ReadString();
                int n = input.ReadInt32();
                int[] triangles = new int[input.ReadInt32()];
                var xyz = new Vector3[n];
                var normals = new Vector3[n];
                var uv = new Vector2[n];
                for (int i = 0; i < n; i++)
                {
                    xyz[i] = new Vector3(input.ReadSingle(), input.ReadSingle(), input.ReadSingle());
                    normals[i] = new Vector3(input.ReadSingle(), input.ReadSingle(), input.ReadSingle());
                    uv[i] = new Vector2((input.ReadByte() + .5f) / palette.Length, .5f);
                }
                for (int i = 0; i < triangles.Length; i++) triangles[i] = input.ReadUInt16();
                Parts[key] = new Mesh { name = key, vertices = xyz, normals = normals, uv = uv, triangles = triangles };
            }

        }

        static void BuildSuit()
        {
            // Chaque sommet est exprimé dans le repère de son os. La matrice
            // inverse de la pose de référence est donc l'identité.
            var group = new CombineInstance[Segments.Length];
            var bind = new Matrix4x4[group.Length];
            var weights = new List<BoneWeight>();
            for (int i = 0; i < group.Length; i++)
            {
                var part = Parts[Segments[i]];
                group[i] = new CombineInstance { mesh = part, transform = Matrix4x4.identity };
                bind[i] = Matrix4x4.identity;
                var weight = new BoneWeight { boneIndex0 = i, weight0 = 1 };
                for (int j = 0; j < part.vertexCount; j++) weights.Add(weight);
            }
            suit = new Mesh { name = "Tenue du pilote" };
            suit.CombineMeshes(group);
            suit.bindposes = bind;
            suit.boneWeights = weights.ToArray();
        }

        static Material Fabric(int index)
        {
            int id = index % Paint.Length;
            if (Paint[id]) return Paint[id];
            var colors = (Color32[])palette.Clone();
            if (id > 0)
            {
                float hue = Mathf.Repeat(id * .618034f, 1f);
                colors[8] = Color.HSVToRGB(hue, .83f, .98f);
                colors[9] = Color.HSVToRGB(Mathf.Repeat(hue - .055f, 1), .92f, .65f);
                colors[10] = Color.HSVToRGB(hue, .52f, 1);
            }
            var tint = new Texture2D(colors.Length, 1, TextureFormat.RGBA32, false)
            {
                name = "Nuancier " + id, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
            };
            tint.SetPixels32(colors);
            tint.Apply(false, true);
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"))
            {
                name = "Pilote " + id, enableInstancing = true
            };
            material.SetTexture("_BaseMap", tint);
            material.SetFloat("_Smoothness", .23f);
            return Paint[id] = material;
        }

        static MeshFilter RenderPart(Transform parent, string label, Mesh mesh, Material material)
        {
            var obj = new GameObject(label);
            obj.transform.SetParent(parent, false);
            var filter = obj.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            obj.AddComponent<MeshRenderer>().sharedMaterial = material;
            return filter;
        }

        public static GameObject Prop(int item)
        {
            Load();
            var root = new GameObject("Objet " + item);
            if (!Parts.TryGetValue("Prop" + item, out var mesh)) return root;
            var model = RenderPart(root.transform, mesh.name, mesh, Fabric(0));
            var bounds = mesh.bounds;
            model.transform.localPosition = new Vector3(-bounds.center.x, -bounds.min.y, -bounds.center.z);
            return root;
        }

        public void Setup(int index)
        {
            if (sail) return;
            Load();
            breath = index * .92f;
            fitFeet = index == 0;
            lastPosition = transform.position;
            heading = transform.eulerAngles.y;
            for (int i = 0; i < bones.Length; i++)
            {
                bones[i] = new GameObject(Segments[i]).transform;
                bones[i].SetParent(transform, false);
            }
            var renderer = gameObject.AddComponent<SkinnedMeshRenderer>();
            renderer.sharedMesh = suit;
            renderer.bones = bones;
            renderer.rootBone = transform;
            renderer.localBounds = new Bounds(Vector3.up * .94f, new Vector3(2.2f, 2.45f, 2.8f));
            renderer.quality = SkinQuality.Bone1;
            renderer.sharedMaterial = Fabric(index);
            sail = RenderPart(transform, "Voile", Parts["Sail"], Fabric(index)).transform;
            held = RenderPart(transform, "Équipement", null, Fabric(0));
            equipment = held.transform;
            Pose(0, true, false, false, false, false, false, 0, -1, 0, 0, 0);
        }

        static float Follow(float start, bool state, float dt, float rate = 10)
            => Mathf.MoveTowards(start, state ? 1 : 0, dt * rate);

        public void Pose(float speed, bool grounded, bool crouch, bool slide, bool aiming,
            bool gliding, bool diving, float pitch, int item, float recoil, float reload, float land)
        {
            float dt = Time.deltaTime;
            breath += dt * 2.8f;
            var delta = transform.InverseTransformDirection(transform.position - lastPosition);
            lastPosition = transform.position;
            delta.y = 0;
            if (grounded && speed > .1f && delta.sqrMagnitude > .000001f)
                strideAxis = Vector3.MoveTowards(strideAxis, delta.normalized, dt * 16);
            step += dt * Mathf.Min(speed * 2.35f, 16);
            duck = Follow(duck, crouch, dt);
            skid = Follow(skid, slide, dt);
            focus = Follow(focus, aiming, dt);
            AdvanceAir(delta, diving, gliding, dt);
            AdvanceGesture(diving || gliding, dt);
            jump = Follow(jump, !grounded && !diving && !gliding, dt, 7);
            run = Mathf.MoveTowards(run, grounded && !slide ? Mathf.Clamp01(speed / 5) : 0, dt * 8);
            float wave = Mathf.Sin(step);
            float idle = Mathf.Sin(breath);
            float bob = run * (.035f * Mathf.Cos(step * 2) - .051f);
            float travel = .16f * run * (1 - .63f * duck);
            float prepare = Mathf.Sin(Mathf.Clamp01(reload) * Mathf.PI);
            float aim = Mathf.Clamp(pitch, -72, 72);
            if (diving || gliding || Performing) item = -1;
            bool armed = item >= 0 && item < 3;
            if (previous != item)
            {
                previous = item;
                held.sharedMesh = Parts.TryGetValue("Prop" + item, out var model) ? model : null;
                equipment.gameObject.SetActive(held.sharedMesh != null);
            }

            // La respiration, la marche et l'impact à la réception s'additionnent.
            Vector3 hips = new(.027f * run * wave, .896f + bob - .53f * duck - .153f * land,
                -.136f * duck);
            Quaternion pelvis = Quaternion.Euler(6 * duck, -11 * run * wave, 2 * run * wave);
            var torso = Quaternion.Euler(4 + 30 * duck - 52 * skid + travel * 57 +
                9 * land - 4 * recoil, (armed ? 18 : 0) + 7 * wave * run, 2 * wave * run + 2 * idle);
            var gaze = Quaternion.Euler(.46f * aim + 6 * duck - 4 * recoil, -5 * focus, -4 * focus);
            if (Performing) GestureBody(ref hips, ref pelvis, ref torso, ref gaze);
            if (flight > 0 || opening > 0) AirBody(ref hips, ref pelvis, ref torso, ref gaze);
            bones[0].SetLocalPositionAndRotation(hips, pelvis);
            var chest = hips + new Vector3(0, .039f + .007f * idle, 0);
            bones[1].SetLocalPositionAndRotation(chest, torso);
            var neck = chest + torso * (Vector3.up * .544f);
            bones[2].SetLocalPositionAndRotation(neck, gaze);
            bones[3].SetLocalPositionAndRotation(chest + torso * new Vector3(-.097f, .523f, -.115f),
                Quaternion.Euler(-22 + 39 * run + 41 * flight + 10 * Mathf.Sin(breath * 3),
                    9 * idle - 25 * steering.x, -6 * idle));

            Deploy(chest, torso);
            if (armed)
            {
                // La crosse reste à l'épaule pendant la visée, le canon suit
                // l'inclinaison de la caméra et se relève pendant le recul.
                var rot = Quaternion.Euler(aim - 8 * recoil - 22 * prepare, -4 * prepare, 38 * prepare);
                var stock = chest + torso * new Vector3(.181f, .412f + .065f * focus, .112f);
                equipment.SetLocalPositionAndRotation(stock + rot * new Vector3(0, 0, .244f - .071f * recoil), rot);
            }
            else if (item >= 9 && item <= 11)
            {
                var pos=chest+new Vector3(.34f,.275f+.13f*focus,.34f-.18f*focus);
                equipment.SetLocalPositionAndRotation(pos, Quaternion.Euler(10,0,-12));
            }
            else if (item == 5)
            {
                swing = recoil > lastKick ? 1 : Mathf.MoveTowards(swing, 0, dt * 2.5f);
                float strike = Mathf.Sin(swing * Mathf.PI);
                equipment.SetLocalPositionAndRotation(chest + new Vector3(.23f, .192f + .154f * strike, .325f + .2f * strike),
                    Quaternion.Euler(16 - 40 * swing + 111 * strike, 3, -15));
            }
            else if (item == 3 || item == 4)
            {
                var pos = chest + new Vector3(.09f, .124f + .207f * prepare, .317f + .17f * duck);
                equipment.SetLocalPositionAndRotation(pos, Quaternion.Euler(-24 * prepare, 0, 0));
            }

            lastKick = recoil;
            for (int side = 0; side < 2; side++)
            {
                int i = 4 + side * 6;
                float sign = side == 0 ? 1 : -1;
                float stride = sign * wave * run;
                float lift = Mathf.Max(0, sign * Mathf.Cos(step)) * run;
                var hip = hips + pelvis * new Vector3(.103f * sign, 0, 0);
                var foot = new Vector3(sign * (.128f + .069f * duck),
                    .09f + lift * .181f + jump * (.22f + sign * .081f),
                    strideAxis.z * stride * (.308f - .13f * duck) + .055f * sign + .56f * skid -
                    .184f * jump * sign);
                foot.x += strideAxis.x * stride * .113f;
                if (Performing) GestureStep(ref foot, sign);
                if (flight > 0 || opening > 0) AirLeg(ref foot, hip, sign);
                Quaternion slope = Quaternion.identity;
                if (fitFeet && grounded && !slide)
                {
                    // Sol et pièces de construction seulement, sans le pilote.
                    var probe = transform.TransformPoint(new Vector3(foot.x, .39f, foot.z));
                    if (Physics.Raycast(probe, Vector3.down, out var hit, .71f, 513,
                        QueryTriggerInteraction.Ignore) && hit.normal.y > .55f)
                    {
                        foot.y += .39f - hit.distance;
                        slope = Quaternion.FromToRotation(Vector3.up, transform.InverseTransformDirection(hit.normal));
                    }
                }
                var knee = new Vector3(.19f * sign, .18f - .92f * flight, 1 - .88f * flight);
                var ankle = Bend(i, hip, foot, knee, .41f, .41f);
                bones[i + 2].SetLocalPositionAndRotation(ankle,
                    slope * Quaternion.Euler(21 * lift + 62 * flight + 18 * opening - 31 * skid, sign * 8, 0));

                var shoulder = chest + torso * new Vector3(sign * .225f, .415f, 0);
                Vector3 grip;
                if (armed)
                {
                    var fore = new Vector3(-.039f, -.086f, item == 1 ? .268f : .223f);
                    var magazine = new Vector3(-.039f, -.155f - .175f * prepare, .112f);
                    var handle = side == 0 ? new Vector3(.008f, -.069f, -.016f)
                                             : Vector3.Lerp(fore, magazine, prepare);
                    grip = equipment.localPosition + equipment.localRotation * handle;
                }
                else if (item >= 9 && item <= 11 && side == 0)
                    grip = equipment.localPosition + new Vector3(.035f,0,-.045f);
                else if (item == 5 && side == 0)
                    grip = equipment.localPosition;
                else if (item == 3 || item == 4)
                    grip = equipment.localPosition + new Vector3(sign * (item == 3 ? .218f : .111f), .122f, .036f);
                else
                    grip = shoulder + new Vector3(.103f * sign, -.562f + .196f * run + .17f * duck,
                        .08f - .31f * stride + .16f * duck);
                Vector3 elbowPole = new(.63f * sign, -1, -.73f);
                var glove = Quaternion.Euler(armed || item >= 0 ? -73 : -18, 12 * sign, 0);
                if (Performing) GestureArm(ref grip, ref elbowPole, ref glove, sign, shoulder, neck, gaze);
                if (flight > 0 || gliding) AirArm(ref grip, ref elbowPole, ref glove, sign, shoulder);
                var wrist = Bend(i + 3, shoulder, Vector3.Lerp(shoulder, grip, .94f), elbowPole, .306f, .287f);
                bones[i + 5].SetLocalPositionAndRotation(wrist, glove);
            }
        }

        // Intersection de deux sphères. Le pôle choisit de quel côté de la
        // ligne épaule-poignet ou hanche-cheville l'articulation doit plier.
        Vector3 Bend(int index, Vector3 root, Vector3 target, Vector3 pole, float a, float b)
        {
            Vector3 direction = (target - root).normalized;
            float d = Mathf.Clamp(Vector3.Distance(root, target), Mathf.Abs(a - b) + .005f, a + b - .001f);
            Vector3 end = root + d * direction;
            float along = (a * a + d * d - b * b) / (2 * d);
            float height = Mathf.Sqrt(Mathf.Max(0, a * a - along * along));
            Vector3 joint = root + along * direction + height * Vector3.ProjectOnPlane(pole, direction).normalized;
            bones[index].SetLocalPositionAndRotation(root, Quaternion.FromToRotation(Vector3.down, joint - root));
            bones[index + 1].SetLocalPositionAndRotation(joint, Quaternion.FromToRotation(Vector3.down, end - joint));
            return end;
        }
    }
}
