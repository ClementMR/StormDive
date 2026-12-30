using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Sillage
{
    // The local Z axis runs from the foot of the panel to its far/top edge.
    // The 3-4-5 ramp and the wall therefore share exactly the same top seam.
    internal readonly struct Panel
    {
        public readonly int Type;
        public readonly Vector3 Center;
        public readonly Quaternion Rotation;
        public readonly Vector3 Size;
        public readonly Vector3 Right;
        readonly Vector3 along;

        public Panel(int type, Vector3 center, Quaternion yaw)
        {
            Type = type;
            Center = center;
            Rotation = yaw * Quaternion.Euler(type == 0 ? -90 : type == 1 ? 0 : -Mathf.Atan2(3, 4) * Mathf.Rad2Deg, 0, 0);
            Size = new Vector3(4, .16f, 3 + type);
            Right = Rotation * Vector3.right;
            along = Rotation * Vector3.forward;
        }

        public Vector3 Edge(int index) => index < 2
            ? Center + along * (index == 0 ? -.5f : .5f) * Size.z
            : Center + Right * (index == 2 ? -2 : 2);

        public bool Parallel(int i, Panel other, int j)
        {
            return Mathf.Abs(Vector3.Dot(i < 2 ? Right : along, j < 2 ? other.Right : other.along)) > .999f;
        }

        public bool Connected(Panel other)
        {
            if ((other.Center - Center).sqrMagnitude > 26) return false;
            for (int i = 0; i < 4; i++)
                for (int j = 0; j < 4; j++)
                    if ((Edge(i) - other.Edge(j)).sqrMagnitude < .0001f && Parallel(i, other, j))
                        return true;
            return false;
        }

        // Sample a wall or ramp at its foot and a floor across its full footprint.
        public int SampleCount => Type == 1 ? 9 : 3;
        public Vector3 Sample(int i)
        {
            Vector3 line = i < 3 ? Edge(0) : i < 6 ? Center : Edge(1);
            return line + Right * ((i % 3 - 1) * 1.98f);
        }
    }

    public sealed class Piece : MonoBehaviour
    {
        public float Health { get; private set; }
        internal int netId;
        public int Type => Shape.Type;
        internal Panel Shape { get; private set; }
        internal bool Supported;

        internal void Install(Panel panel, Mesh mesh, Material[] materials)
        {
            Shape = panel;
            Health = Type == 0 ? 180 : 130;
            gameObject.layer = 9;
            transform.SetPositionAndRotation(panel.Center, panel.Rotation);
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            gameObject.AddComponent<MeshRenderer>().sharedMaterials = materials;
            gameObject.AddComponent<BoxCollider>().size = panel.Size;

            if (Type == 1) return;
            // Carving requires a vertical obstacle. The ramp itself is tilted.
            var barrier = new GameObject("Obstacle");
            barrier.transform.SetParent(transform, false);
            barrier.transform.rotation = Quaternion.LookRotation(Vector3.Cross(panel.Right, Vector3.up));
            var obstacle = barrier.AddComponent<NavMeshObstacle>();
            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.size = new Vector3(4, 3, Type == 0 ? .25f : 4);
            obstacle.carveOnlyStationary = false;
            obstacle.carving = true;
        }

        internal void Damage(float damage) => Health = Mathf.Max(0, Health - damage);

        // One reusable mesh per shape, including mirrored braces and painted chevrons.
        internal static Mesh MakeMesh(int type, bool preview)
        {
            float length = 3 + type;
            var vertices = new List<Vector3>();
            var uv = new List<Vector2>();
            var faces = new[] { new List<int>(), new List<int>(), new List<int>() };
            void Box(int surface, Vector3 center, Vector3 size, float angle = 0)
            {
                Quaternion rotation = Quaternion.Euler(0, angle, 0);
                var indices = faces[surface];
                Vector3 x = rotation * Vector3.right * (size.x * .5f);
                Vector3 y = rotation * Vector3.up * (size.y * .5f);
                Vector3 z = rotation * Vector3.forward * (size.z * .5f);
                void Face(Vector3 normal, Vector3 a, Vector3 b)
                {
                    int start = vertices.Count;
                    Vector3 middle = center + normal;
                    vertices.Add(middle - a - b);
                    vertices.Add(middle + a - b);
                    vertices.Add(middle + a + b);
                    vertices.Add(middle - a + b);
                    uv.Add(Vector2.zero);
                    uv.Add(Vector2.right);
                    uv.Add(Vector2.one);
                    uv.Add(Vector2.up);
                    indices.Add(start); indices.Add(start + 1); indices.Add(start + 2);
                    indices.Add(start); indices.Add(start + 2); indices.Add(start + 3);
                }
                Face(x, y, z); Face(-x, z, y);
                Face(y, z, x); Face(-y, x, z);
                Face(z, x, y); Face(-z, y, x);
            }

            int boards = 3 * (int)length;
            float step = (length - .34f) / boards;
            if (preview)
                Box(0, Vector3.zero, new Vector3(3.66f, .05f, length - .34f));
            else
                for (int i = 0; i < boards; i++)
                    Box(0, Vector3.forward * (i + .5f - boards / 2f) * step,
                        new Vector3(3.72f, .094f + .006f * (i % 2), step - .012f));

            for (int side = -1; side <= 1; side += 2)
            {
                Box(1, Vector3.right * side * 1.91f, new Vector3(.18f, .16f, length));
                Box(1, Vector3.forward * side * (length / 2 - .09f), new Vector3(3.64f, .16f, .18f));
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    if (!preview)
                        Box(1, new Vector3(sign * 1.04f, side * .06f, 0),
                            new Vector3(.14f, .026f, length - .28f), sign * 12);
                    Box(2, new Vector3(sign * .23f, side * .063f, 0), new Vector3(.6f, .016f, .14f), sign * 34);
                    Box(2, new Vector3(sign * 1.6f, side * .062f, length * .5f - .43f), new Vector3(.42f, .025f, .48f));
                }
            }
            var mesh = new Mesh { name = "Panneau " + type };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            mesh.subMeshCount = 3;
            for (int i = 0; i < 3; i++) mesh.SetTriangles(faces[i], i);
            mesh.RecalculateNormals();
            return mesh;
        }
    }
}
