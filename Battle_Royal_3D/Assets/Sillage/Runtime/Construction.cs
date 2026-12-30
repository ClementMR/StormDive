using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Sillage
{
    public sealed partial class Construction : MonoBehaviour
    {
        public const int Cost = 10;
        const int World = 1;
        const int Actors = 1 << 8;
        const int Built = 1 << 9;
        const float Reach = 7.5f;
        static readonly string[] Names = { "Mur", "Sol", "Rampe" };
        public bool Valid { get; private set; }
        public string Reason { get; private set; } = "";
        public Vector3 Position => pending.Center;

        readonly List<Piece> pieces = new();
        readonly Queue<Piece> frontier = new();
        readonly Mesh[] panels = new Mesh[3], outlines = new Mesh[3];
        Material[] solid, allowed, denied;
        GameObject ghost;
        MeshFilter previewFilter;
        MeshRenderer previewRenderer;
        Transform pilot;
        Panel pending;
        int turns;
        float nextReview;

        void Prepare()
        {
            solid = new[] { Palette.Solid(new Color(.82f, .51f, .24f)), Palette.Solid(new Color(.13f, .27f, .31f)),
                Palette.Solid(new Color(1f, .94f, .73f)) };
            allowed = new[] { Palette.Glass(new Color(.06f, 1, .84f, .28f)), Palette.Solid(new Color(.11f, .98f, .85f)), solid[2] };
            denied = new[] { Palette.Glass(new Color(1, .08f, .09f, .28f)), Palette.Solid(new Color(1f, .14f, .13f)), solid[2] };
            ghost = new GameObject("Gabarit");
            ghost.transform.SetParent(transform, false);
            previewFilter = ghost.AddComponent<MeshFilter>();
            previewRenderer = ghost.AddComponent<MeshRenderer>();
            previewRenderer.shadowCastingMode = ShadowCastingMode.Off;
            previewRenderer.receiveShadows = false;
        }

        void OnDestroy()
        {
            if (solid == null) return;
            foreach (var mesh in panels) if (mesh) Destroy(mesh);
            foreach (var mesh in outlines) if (mesh) Destroy(mesh);
            foreach (var mat in solid) Destroy(mat);
            for (int i = 0; i < 2; i++) { Destroy(allowed[i]); Destroy(denied[i]); }
        }

        public void Rotate() => turns = (turns + 1) % 4;

        public void Preview(int type, Camera cam, Transform actor, int materials)
        {
            if (type < 0 || type >= Names.Length || !cam || !actor)
            {
                Valid = false;
                Reason = "";
                turns = 0;
                if (ghost) ghost.SetActive(false);
                return;
            }

            if (!ghost) Prepare();
            pilot = actor;
            pending = Aim(type, cam.transform.rotation);
            if (!outlines[type]) outlines[type] = Piece.MakeMesh(type, true);
            previewFilter.sharedMesh = outlines[type];
            ghost.transform.SetPositionAndRotation(Position, pending.Rotation);
            ghost.SetActive(true);
            Check(materials);
        }

        Panel Aim(int type, Quaternion view)
        {
            var forward = Vector3.ProjectOnPlane(view*Vector3.forward, Vector3.up).normalized;
            var yaw = Quaternion.Euler(0, (Mathf.Round(view.eulerAngles.y / 90) + turns) * 90, 0);
            // Leave room for a ramp on the near side of a freshly placed wall.
            float pitch = (view*Vector3.forward).y;
            float distance = (type == 0 ? 5 : 3) + 8 * (Mathf.Max(0, pitch - .18f) + Mathf.Min(0, pitch + .5f));
            Vector3 center = pilot.position + forward * Mathf.Max(1.25f, distance);
            center.x = Mathf.Round(2 * center.x) / 2;
            center.z = Mathf.Round(2 * center.z) / 2;
            if (type != 1) center.y += 1.5f;

            var proposed = new Panel(type, center, yaw);
            float nearest = 1.7f * 1.7f;
            Vector3 adjustment = Vector3.zero;
            bool snapped = false;
            foreach (var piece in pieces)
            {
                var existing = piece.Shape;
                if ((existing.Center - center).sqrMagnitude > 49) continue;
                for (int i = 0; i < 4; i++)
                {
                    for (int j = 0; j < 4; j++)
                    {
                        Vector3 delta = existing.Edge(j) - proposed.Edge(i);
                        if (delta.sqrMagnitude >= nearest || !proposed.Parallel(i, existing, j)) continue;
                        nearest = delta.sqrMagnitude;
                        adjustment = delta;
                        snapped = true;
                    }
                }
            }
            if (snapped) return new Panel(type, center + adjustment, yaw);

            float highest = float.NegativeInfinity;
            for (int i = 0; i < proposed.SampleCount; i++)
            {
                var point = proposed.Sample(i);
                if (Physics.Raycast(point + Vector3.up * 1.2f, Vector3.down, out var hit, 3.8f, World, QueryTriggerInteraction.Ignore)
                    && hit.normal.y > .65f)
                    highest = Mathf.Max(highest, hit.point.y);
            }
            if (!float.IsNegativeInfinity(highest))
                center.y = highest + (type == 1 ? .08f : 1.5f);
            return new Panel(type, center, yaw);
        }

        static bool Grounded(Panel shape)
        {
            for (int i = 0; i < shape.SampleCount; i++)
            {
                if (Physics.Raycast(shape.Sample(i) + Vector3.up * .05f, Vector3.down, out var hit,
                    .16f, World, QueryTriggerInteraction.Ignore) && hit.normal.y > .65f)
                    return true;
            }
            return false;
        }

        string Validate(int materials)
        {
            if (materials < Cost) return "Matériaux insuffisants";
            if (!pilot || (Position - pilot.position).sqrMagnitude > Reach * Reach) return "Hors de portée";
            var half = pending.Size * .5f;
            var rotation = pending.Rotation;
            if (Physics.CheckBox(Position, half, rotation, Actors, QueryTriggerInteraction.Ignore)) return "Pilote trop proche";
            // Trim the seam where two thick panels meet. At 36.87 degrees the
            // contact between a ramp and the next deck can extend by 24 cm.
            if (Physics.CheckBox(Position, half - new Vector3(.12f, .001f, .25f), rotation, Built, QueryTriggerInteraction.Ignore))
                return "Déjà occupé";
            // The slanted underside of the ramp sinks a few centimetres into its footing.
            float foot = pending.Type == 2 ? .26f : .055f;
            if (Physics.CheckBox(Position, half - new Vector3(.03f, .012f, foot), rotation, World, QueryTriggerInteraction.Ignore))
                return "Obstacle";
            Vector3 eye = pilot.position + Vector3.up * 1.32f;
            if (Physics.Linecast(eye, Position, World | Built, QueryTriggerInteraction.Ignore))
                return "Vue bloquée";
            if (Grounded(pending)) return "";
            foreach (var piece in pieces)
                if (pending.Connected(piece.Shape)) return "";
            return "Appui manquant";
        }

        void Check(int materials)
        {
            Reason = Validate(materials);
            Valid = Reason.Length == 0;
            previewRenderer.sharedMaterials = Valid ? allowed : denied;
        }

        public bool Place(ref int materials)
        {
            if (!Valid) return false;
            // A pilot may have entered the volume since Preview, even in this frame.
            Physics.SyncTransforms();
            ReviewSupport();
            Check(materials);
            if (!Valid) return false;
            int type = pending.Type;
            if (!panels[type]) panels[type] = Piece.MakeMesh(type, false);
            var piece = new GameObject(Names[type]).AddComponent<Piece>();
            piece.transform.SetParent(transform, false);
            piece.Install(pending, panels[type], solid);
            piece.netId=++lastPanel;
            pieces.Add(piece);
            materials -= Cost;
            ghost.SetActive(false);
            Valid = false;
            return true;
        }

        public void Hit(Piece piece, float damage)
        {
            if (!piece || damage <= 0 || !pieces.Contains(piece)) return;
            piece.Damage(damage);
            if (piece.Health > 0) return;
            Remove(piece);
            ReviewSupport();
        }

        void Remove(Piece piece)
        {
            pieces.Remove(piece);
            piece.gameObject.SetActive(false);
            Destroy(piece.gameObject);
        }

        void Update()
        {
            // Harvesting a prop can remove a foundation without damaging a panel.
            if (replicated || pieces.Count == 0 || Time.time < nextReview) return;
            nextReview = Time.time + .5f;
            ReviewSupport();
        }

        void ReviewSupport()
        {
            foreach (var piece in pieces)
            {
                piece.Supported = Grounded(piece.Shape);
                if (piece.Supported) frontier.Enqueue(piece);
            }
            while (frontier.Count > 0)
            {
                var anchor = frontier.Dequeue();
                foreach (var piece in pieces)
                {
                    if (piece.Supported || !anchor.Shape.Connected(piece.Shape)) continue;
                    piece.Supported = true;
                    frontier.Enqueue(piece);
                }
            }
            for (int i = pieces.Count - 1; i >= 0; i--)
                if (!pieces[i].Supported) Remove(pieces[i]);
        }
    }
}
