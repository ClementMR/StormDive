using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace Sillage
{
    /// <summary>One metre per unit. Positive Z is north. All generated children use layer 0.</summary>
    public sealed class Island : MonoBehaviour
    {
        public static readonly string[] Names = { "Le Phare des Dunes", "Les Salines", "Port Safran" };
        public static readonly Vector3[] Landmarks =
        {
            new(-128, 23, 87), new(114, 3, 69), new(-24, 5, -125)
        };
        public readonly List<Vector3> loot = new(), chests = new(), vents = new(), spawns = new();
        public readonly List<GameObject> harvestables = new();
        readonly List<Transform> rotors = new();
        readonly List<Object> owned = new();
        readonly List<Vector3> occupied = new(); // XZ centre, Y footprint radius
        readonly Dictionary<string, Module> modules = new();
        readonly Dictionary<Vector2Int, List<CombineInstance>> batches = new();
        System.Random random;
        Material paint;

        struct Solid
        {
            public Vector3 center, size, rotation;
        }
        struct Module
        {
            public Mesh mesh;
            public Solid[] solids;
        }

        public void Generate(int seed)
        {
            if (paint) return;
            random = new System.Random(seed);
            paint = new Material(Resources.Load<Shader>("Scenery/Mistral")) { enableInstancing = true };
            owned.Add(paint);
            LoadModules();
            Surface(false);
            Surface(true);
            Village();
            Salines();
            Dunes();
            Crossroads();
            Countryside();
            foreach (var group in batches)
            {
                Mesh mesh = NewMesh("Décor de secteur");
                mesh.indexFormat = IndexFormat.UInt32;
                mesh.CombineMeshes(group.Value.ToArray());
                Render(Child("Secteur " + group.Key), mesh);
            }
            batches.Clear();
            occupied.Clear();
            Physics.SyncTransforms();
        }

        void Update()
        {
            foreach (Transform rotor in rotors)
                rotor.Rotate(0, 0, -57 * Time.deltaTime);
        }

        void OnDestroy()
        {
            foreach (var asset in owned)
                if (asset) Destroy(asset);
        }

        float Range(float a, float b) => Mathf.Lerp(a, b, (float)random.NextDouble());

        // Signed distance to the shoreline. The salt pans and harbour have level foundations.
        static float Coast(float x, float z)
        {
            float a = Mathf.Atan2(z, x);
            float cove = 32 * Blend(.46f,.09f,Mathf.Abs(a-2.54f));
            float distance = 208 - cove + 12 * Mathf.Sin(a * 3 + .6f) + 10 * Mathf.Cos(a * 5 + .52f)
                 + 7 * Mathf.Sin(a * 9) + 3 * Mathf.Sin(a * 17) - Mathf.Sqrt(x*x + z*z);
            float inlet = z + 185 + Mathf.Max(0, Mathf.Abs(x + 24) - 36) * .82f;
            return Mathf.Min(inlet,distance);
        }

        static float Blend(float a, float b, float v) =>
            Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, v));

        static float District(float x, float z, int index, float w, float d)
        {
            var c = Landmarks[index];
            return Mathf.Max(Mathf.Abs(x - c.x) - w, Mathf.Abs(z - c.z) - d);
        }

        static float Summit(float x, float z)
        {
            x -= Landmarks[0].x;
            z -= Landmarks[0].z;
            return Mathf.Sqrt(x*x + z*z);
        }

        public static float Height(float x, float z)
        {
            float distance = Coast(x,z);
            if (distance <= 0) return .42f * distance;
            float hill = 4.65f + 6.2f * Mathf.PerlinNoise(x*.018f + 35, z*.018f + 82)
                        + 1.2f * Mathf.Sin(.064f*x) * Mathf.Cos(.081f*z);
            hill += 6 * Blend(64, 10, Vector2.Distance(new Vector2(x,z), new(-60,-31)));
            hill += 5 * Blend(67, 10, Vector2.Distance(new Vector2(x,z), new(17,114)));
            hill = Mathf.Lerp(hill, 5, Blend(19, 0, District(x,z,2,52,43)));
            hill = Mathf.Lerp(hill, 3, Blend(22, 0, District(x,z,1,51,43)));
            hill = Mathf.Lerp(hill, 8, Blend(15, 0, Mathf.Max(Mathf.Abs(x)-20, Mathf.Abs(z)-18)));
            float summit = Summit(x,z);
            hill = Mathf.Lerp(hill, 23, Blend(85, 35, summit));
            // Narrow outcrop at the northern cape, shallow beaches everywhere else.
            float ledge = Blend(71, 37, summit);
            float shelf = Mathf.Lerp(18, 7, ledge);
            float sand = Mathf.Min(.23f*distance, 3.25f);
            return Mathf.Lerp(sand, hill, Blend(1, shelf, distance));
        }

        static Vector3 Ground(float x, float z) => new(x, Height(x,z), z);

        static readonly Vector2[][] Roads =
        {
            new Vector2[] { new(-128,87), new(-86,53), new(-38,42), new(0,0), new(41,35), new(70,44), new(114,69) },
            new Vector2[] { new(-128,87), new(-86,126), new(-29,142), new(36,120), new(114,69) },
            new Vector2[] { new(-128,87), new(-124,19), new(-91,-47), new(-73,-79), new(-24,-125) },
            new Vector2[] { new(-24,-125), new(-24,-77), new(-8,-36), new(0,0) },
            new Vector2[] { new(-24,-125), new(46,-101), new(93,-50), new(114,69) },
            new Vector2[] { new(-124,19), new(-72,6), new(0,0), new(53,-17), new(93,-50) }
        };

        public static float PathDistance(float x, float z)
        {
            float d = 100000;
            Vector2 p = new(x,z);
            foreach (var path in Roads)
                for (int i=1; i<path.Length; i++)
                {
                    Vector2 v = path[i] - path[i-1], w = p - path[i-1];
                    float t = Mathf.Clamp01(Vector2.Dot(v,w) / v.sqrMagnitude);
                    d = Mathf.Min(d, (w-t*v).sqrMagnitude);
                }
            return Mathf.Sqrt(d);
        }

        static Color Hue(byte r, byte g, byte b) => new Color32(r,g,b,255);

        static Color Soil(float x, float z, float y)
        {
            float grass = Mathf.PerlinNoise(43+x*.045f, 19+z*.045f);
            float spots = Mathf.PerlinNoise(11+x*.15f, 92+z*.15f);
            Color field = Color.Lerp(Hue(104,156,78), Hue(220,192,103), Blend(.18f,.76f,grass));
            Color sand = Hue(242,211,154);
            float path = PathDistance(x,z);
            float road = Blend(4.0f+spots, 1.8f, path);
            field = Color.Lerp(field, sand, road*.93f);
            field = Color.Lerp(field, Hue(239,197,143), Blend(7, -3, District(x,z,2,49,39)));
            field = Color.Lerp(field, Hue(238,212,176), Blend(6, -2, District(x,z,1,49,42)));
            field = Color.Lerp(field, Hue(246,219,168), Blend(13, 2, Summit(x,z)));
            float shore = Blend(24,5,Coast(x,z));
            field = Color.Lerp(field, Summit(x,z) < 70 ? Hue(237,213,181) : sand, shore);
            if (y < 1.1f) field = Color.Lerp(Hue(197,171,125),field,Blend(0, 1.1f, y));
            return Color.Lerp(field * .88f, field, spots).linear;
        }

        // Land mesh is sampled at 2 m. The outer water ring extends beyond the camera's far plane.
        void Surface(bool sea)
        {
            int side = sea ? 125 : 245;
            var pts = new Vector3[side * side];
            var colors = new Color32[pts.Length];
            var uv = new Vector2[pts.Length];
            var indices = new List<int>(pts.Length*6);
            float Coord(int i)
            {
                if (sea && (i==0 || i==side-1)) return i==0 ? -1700 : 1700;
                return (i-side/2) * (sea ? 4 : 2);
            }
            for (int j=0; j<side; j++)
            for (int i=0; i<side; i++)
            {
                int k = j * side + i;
                float x = Coord(i), z = Coord(j);
                if (sea)
                {
                    pts[k] = new(x, 0, z);
                    float depth = -Coast(x,z);
                    Color c = Color.Lerp(Hue(93,232,210), Hue(16,173,191), Blend(0,32,depth));
                    c = Color.Lerp(c, Hue(20,88,150), Blend(24,150,depth)).linear;
                    c.a = 0;
                    colors[k] = c;
                    uv[k] = new(depth, 0);
                }
                else
                {
                    pts[k] = Ground(x,z);
                    colors[k] = Soil(x,z,pts[k].y);
                    uv[k] = new(x,z);
                }
                if (i==0 || j==0) continue;
                if (!sea && pts[k].y<-.5f && pts[k-1].y<-.5f
                    && pts[k-side].y<-.5f && pts[k-side-1].y<-.5f) continue;
                indices.Add(k-side-1); indices.Add(k-1); indices.Add(k);
                indices.Add(k); indices.Add(k-side); indices.Add(k-side-1);
            }
            Mesh surface = NewMesh(sea ? "Mer" : "Relief");
            surface.vertices = pts;
            surface.colors32 = colors;
            surface.uv = uv;
            surface.SetTriangles(indices, 0);
            surface.RecalculateNormals();
            GameObject go = Child(surface.name);
            Render(go,surface);
            if (!sea) go.AddComponent<MeshCollider>().sharedMesh = surface;
            else go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        GameObject Child(string label)
        {
            var go = new GameObject(label);
            go.transform.SetParent(transform,false);
            return go;
        }

        Mesh NewMesh(string label)
        {
            var mesh = new Mesh { name = label };
            owned.Add(mesh);
            return mesh;
        }

        void Render(GameObject go, Mesh mesh)
        {
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = paint;
        }

        // Modules.bytes is the lossless local-space mesh and proxy export from Tools/Scenery.py.
        void LoadModules()
        {
            using var stream = new MemoryStream(Resources.Load<TextAsset>("Scenery/Modules").bytes);
            using var reader = new BinaryReader(stream);
            Vector3 Read3() => new(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
            int count = reader.ReadInt32();
            for (int k=0; k<count; k++)
            {
                string key = reader.ReadString();
                int n = reader.ReadInt32();
                int[] tris = new int[reader.ReadInt32()];
                Solid[] boxes = new Solid[reader.ReadInt32()];
                var vertices = new Vector3[n];
                var normals = new Vector3[n];
                var colors = new Color32[n];
                var uv = new Vector2[n];
                for (int i=0; i<n; i++)
                {
                    vertices[i] = Read3(); normals[i] = Read3();
                    uv[i] = new(reader.ReadSingle(),reader.ReadSingle());
                    colors[i] = new(reader.ReadByte(),reader.ReadByte(),reader.ReadByte(),reader.ReadByte());
                }
                for (int i=0; i<tris.Length; i++) tris[i] = reader.ReadInt32();
                for (int i=0; i<boxes.Length; i++)
                    boxes[i] = new Solid { center = Read3(), size = Read3(), rotation = Read3() };
                Mesh mesh = NewMesh(key);
                mesh.vertices = vertices;
                mesh.normals = normals;
                mesh.colors32 = colors;
                mesh.uv = uv;
                mesh.triangles = tris;
                modules.Add(key,new Module { mesh = mesh, solids = boxes });
            }
        }

        // Static meshes batched per 58 m sector. Pickable resources and rotors stay independent.
        GameObject Place(string key, Vector3 p, float yaw=0, float scale=1, bool individual=false)
        {
            Module module = modules[key];
            Quaternion orientation = Quaternion.Euler(0,yaw,0);
            GameObject go = null;
            if (individual || module.solids.Length > 0)
            {
                go = Child(key);
                go.transform.SetLocalPositionAndRotation(p,orientation);
                go.transform.localScale = Vector3.one * scale;
                foreach (var box in module.solids)
                {
                    GameObject parent = go;
                    if (box.rotation != Vector3.zero)
                    {
                        parent = new GameObject("Plan incliné");
                        parent.transform.SetParent(go.transform,false);
                        parent.transform.SetLocalPositionAndRotation(box.center,Quaternion.Euler(box.rotation));
                    }
                    var collider = parent.AddComponent<BoxCollider>();
                    collider.center = parent == go ? box.center : Vector3.zero;
                    collider.size = box.size;
                }
            }
            if (individual) Render(go,module.mesh);
            else
            {
                var cell = new Vector2Int(Mathf.FloorToInt(p.x / 58),Mathf.FloorToInt(p.z / 58));
                if (!batches.TryGetValue(cell,out var group)) batches.Add(cell,group=new());
                group.Add(new CombineInstance
                {
                    mesh = module.mesh, transform = Matrix4x4.TRS(p,orientation,Vector3.one*scale)
                });
            }
            return go;
        }

        void Reserve(Vector3 p, float radius) => occupied.Add(new Vector3(p.x,radius,p.z));
        bool Clear(Vector3 p, float radius)
        {
            foreach (var v in occupied)
            {
                float dx = p.x-v.x, dz = p.z-v.z, size = radius+v.y;
                if (dx*dx + dz*dz < size*size) return false;
            }
            return true;
        }

        void Supply(string key, Vector3 p, float yaw=0, float size=1)
        {
            harvestables.Add(Place(key,p,yaw,size,true));
            Reserve(p, 1.4f*size);
        }
        void Drop(float x, float z, bool chest=false)
        {
            var p = Ground(x,z);
            (chest ? chests : loot).Add(p);
            Reserve(p, 1.25f);
        }
        void Arrival(float x, float z, float dx=3, float dz=0)
        {
            var p = Ground(x,z);
            spawns.Add(p);
            Reserve(p,2);
            Drop(x+dx,z+dz);
        }
        void Vent(float x, float z, int sign=1)
        {
            var p = Ground(x,z);
            vents.Add(p);
            Reserve(p,6);
            var mast = Ground(x+sign*8,z+2);
            Place("Mast",mast);
            Reserve(mast,2.5f);
            var rotor = Place("Rotor",mast + new Vector3(0,12,-1.64f),0,1,true);
            rotor.transform.Rotate(0,0,Range(0,120));
            rotors.Add(rotor.transform);
        }


        void Villa(float x, float z, int variant, float yaw)
        {
            Vector3 p = Ground(x,z);
            string key = variant==0 ? "Maison" : variant==1 ? "Villa" : "Patio";
            Place(key,p,yaw);
            Reserve(p,10);
            Quaternion r = Quaternion.Euler(0,yaw,0);
            loot.Add(p + r*new Vector3(-2.8f,.11f,-2.62f));
            chests.Add(p + r*new Vector3(3.21f,.11f,2.4f));
            if (variant != 0) loot.Add(p + new Vector3(0,4.14f,0));
        }

        void Village()
        {
            // Alternating patios, through-houses and covered market on the central promenade.
            int[,] blocks =
            {
                {0, 1, 0, 2},
                {2, 0,-1, 1},
                {0,-1, 1, 0},
                {1, 2, 0, 1},
            };
            for (int row=0; row<4; row++)
            for (int col=0; col<4; col++)
            {
                int variant = blocks[row,col];
                if (variant<0) continue;
                float x = -60 + 24*col, z = -155 + 20*row;
                Villa(x,z,variant, col%2==0 ? 0 : 180);
                Supply("Crate",Ground(x+4,z+7),15*row,.83f);
                if (col==0 || col==3)
                    Place("Cypress",Ground(x+(col==0 ? -9 : 9),z),0,Range(.85f,1.31f));
            }
            foreach (int z in new [] { -145, -125, -105 })
                Place("Garland",Ground(-24,z));
            for (int i=0; i<3; i++)
            {
                Place("Stall",Ground(-12,-142+7*i),90);
                Place("Stall",Ground(-36,-122+7*i),-90);
            }
            Place("Wall",Ground(-5,-136),90);
            Place("Wall",Ground(-43,-114),90);
            Place("Wall",Ground(-52,-125));
            Place("Wall",Ground(4,-124));
            Place("Pine",Ground(-45,-126));
            Place("Pine",Ground(-3,-119));
            Supply("Crate",Ground(-17,-140),22);
            Supply("Crate",Ground(-31,-112),14);
            Vent(23,-126,1);
            Drop(-8,-132,true);
            Drop(-39,-118,true);
            Drop(-26,-142);
            Drop(-21,-97);
            foreach (int x in new[] { -48, -24, 0 })
            {
                Place("Jetty",new Vector3(x,.22f,-190.32f));
                Place("Jetty",new Vector3(x,.22f,-200.41f),90);
                Place("Lateen",new Vector3(x+3.16f,0,-191.4f),x==0 ? 180 : 0);
                Place("Lateen",new Vector3(x-4,0,-203.57f),90,.86f);
                Supply("Crate",new Vector3(x+5,.55f,-200.41f),0,.87f);
                loot.Add(new Vector3(x-3,.55f,-200.41f));
                Place("Wall",Ground(x+6,-168));
                Supply("Crate",Ground(x-5,-166),0,.85f);
            }
            chests.Add(new Vector3(-24,.55f,-191));
        }

        void WaterPan(float x, float z, bool pink)
        {
            var p = Ground(x,z);
            Color tint = (pink ? Hue(250,156,135) : Hue(93,201,193)).linear;
            tint.a = 0;
            Mesh water = NewMesh("Bassin");
            water.vertices = new Vector3[] { new(-9,0,-13), new(-9,0,13), new(9,0,13), new(9,0,-13) };
            water.triangles = new[] { 0,1,2,2,3,0 };
            water.uv = new[] { Vector2.right*6, Vector2.right*6, Vector2.right*6, Vector2.right*6 };
            water.colors = new[] { tint,tint,tint,tint };
            water.RecalculateNormals();
            GameObject go = Child("Salin");
            go.transform.localPosition = p + Vector3.up*.074f;
            Render(go,water);
            go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            Place("Jetty",p,90);
            foreach (int sign in new [] { -1, 1 })
            {
                for (int j=-1; j<=1; j++)
                    Place("Wall",p + new Vector3(j*6,-.99f,sign*13));
                for (int j=-2; j<=2; j++)
                    if (j!=0)
                        Place("Wall",p + new Vector3(sign*9,-.99f,j*5.2f),90,.88f);
            }
        }

        void Salines()
        {
            foreach (int x in new[] { 81,147 })
            foreach (int z in new[] { 49,89 })
            {
                var p = Ground(x,z);
                Place("Hangar",p);
                Supply("Crate",p + new Vector3(-4,0,-6),12,1.31f);
                Supply("Crate",p + new Vector3(3,0,-3),0,1.4f);
                Supply("Crate",p + new Vector3(5,0,-3));
                Supply("Crate",p + new Vector3(-2,0,6),40);
                Supply("Crate",p + new Vector3(4,0,8),17);
                Drop(x-5,z+3,true);
                Drop(x+4,z+3);
                Drop(x-1,z-8);
                WaterPan(x==81 ? 103 : 125,z,(x==81)==(z==49));
            }
            Vent(114,69);
            Place("Wall",Ground(94,71),15);
            Place("Wall",Ground(133,67),-15);
            Supply("Crate",Ground(86,68));
            Supply("Crate",Ground(141,72));
            Drop(92,49,true);
            Drop(136,89,true);
            Drop(88,66);
            Drop(138,72);
            Drop(114,54);
            Drop(114,83);
        }

        void Dunes()
        {
            Place("Phare",Landmarks[0]);
            Villa(-109,80,0,0);
            Villa(-123,65,2,180);
            Place("Stall",Ground(-113,101),90);
            Place("Wall",Ground(-133,100),-12);
            Place("Wall",Ground(-139,94),82);
            Place("Wall",Ground(-129,77),-30);
            Place("Cypress",Ground(-115,92));
            Place("Pine",Ground(-124,102));
            Place("Pine",Ground(-137,71));
            Supply("Crate",Ground(-114,73));
            Supply("Crate",Ground(-132,94));
            Supply("Crate",Ground(-120,83));
            Drop(-123,93,true);
            Drop(-141,87,true);
            Drop(-132,80);
            Drop(-120,100);
            Drop(-105,70);
            Vent(-101,96,1);
        }

        void Crossroads()
        {
            Villa(-10,9,1,180);
            Place("Stall",Ground(11,-8),90);
            Place("Stall",Ground(11,8),90);
            Place("Wall",Ground(-12,-7),-20);
            Place("Wall",Ground(9,2),80);
            Supply("Crate",Ground(-6,-11),17);
            Supply("Crate",Ground(14,-5));
            Supply("Crate",Ground(16,6),30);
            Place("Pine",Ground(-17,-13));
            Place("Cypress",Ground(6,14));
            Vent(-41,40,-1);
            Vent(62,-39);
            Vent(-99,-43,-1);
            Vent(13,113);
            Drop(6,-5,true);
            Drop(-9,-12);
            Drop(-1,5);
            Drop(15,9);
            Reserve(Ground(0,0),24);

            Arrival(-24,-125, 3, 0);
            Arrival(81,69, -3, 0);
            Arrival(-128,95, -2,-1);
            Arrival(-48,-142,0,-3);
            Arrival(147,69, 3,0);
            Arrival(-110,92, 0,3);
            Arrival(0,0, 3,0);
            Arrival(0,-106, -3,0);
            Arrival(114,100,0,3);
            Arrival(-137,83, -3,-1);
            Arrival(-78,5);
            Arrival(85,-56);

            foreach (var vent in vents)
                if (Clear(vent + Vector3.forward*8,1.4f))
                    Drop(vent.x,vent.z+8);
        }

        bool Wild(Vector3 p, float radius)
        {
            return Coast(p.x,p.z)>13 && District(p.x,p.z,1,48,38)>radius
                && District(p.x,p.z,2,48,38)>radius && Summit(p.x,p.z)>34+radius
                && PathDistance(p.x,p.z)>2.7f+radius && Clear(p,radius);
        }

        void Countryside()
        {
            // Sheltered roadside caches, then groves. Footprints protect loot and landing strips.
            for (int j=0; j<38; j++)
            {
                for (int i=0; i<75; i++)
                {
                    Vector3 p = Ground(Range(-176,176),Range(-174,178));
                    if (!Wild(p,6)) continue;
                    bool wall = j%2==0;
                    Place(wall ? "Wall" : "Rock",p,Range(-15,15),wall ? 1 : 1.33f);
                    Supply("Crate",Ground(p.x+3.7f,p.z+1.6f),18,.88f);
                    Drop(p.x,p.z+3.1f,j%3==0);
                    Reserve(p,7);
                    break;
                }
            }
            for (int i=0; i<1550; i++)
            {
                Vector3 p = Ground(Range(-215,215),Range(-215,215));
                if (!Wild(p,2)) continue;
                float scale = Range(.72f,1.44f);
                bool stone = i%4==0;
                if (stone) Place("Rock",p,Range(0,360),scale);
                else if (i%7==1) Place("Cypress",p,0,scale);
                else if (harvestables.Count < 170) Supply("Pine",p,Range(-45,45),scale);
                else Place("Pine",p,Range(-45,45),scale);
                Reserve(p,stone ? 2*scale : 4.25f*scale);
                if (i%2==0) Place("Agave",Ground(p.x+1.6f,p.z+.4f),0,scale);
                if (occupied.Count > 630) break;
            }
            // Low grasses, small agaves and limestone coastline silhouettes.
            for (int i=0; i<2750; i++)
            {
                var p = Ground(Range(-214,214),Range(-214,214));
                if (p.y<.85f || District(p.x,p.z,1,48,39)<0 || District(p.x,p.z,2,48,38)<0
                    || Summit(p.x,p.z)<28 || PathDistance(p.x,p.z)<3 || Coast(p.x,p.z)<18) continue;
                Place(i%14==0 ? "Agave" : "Grass",p,Range(0,360),Range(.59f,1.4f));
            }
            for (int i=0; i<125; i++)
            {
                float a = Range(-Mathf.PI,Mathf.PI);
                float r = Coast(200*Mathf.Sin(a),200*Mathf.Cos(a)) + 200;
                float size = Range(1.0f,4.2f);
                var p = Ground(Mathf.Sin(a)*(r+2),Mathf.Cos(a)*(r+2));
                if (p.z < -158 && Mathf.Abs(p.x+24)<49) continue;
                Place("Rock",p,Range(0,360),size);
            }
        }
    }
}

