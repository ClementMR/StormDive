#if UNITY_INCLUDE_TESTS
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.TestTools;

namespace Sillage.Tests
{
    public sealed class ConstructionTests
    {
        static readonly Vector3 Origin = new Vector3(900, 40, 900);
        GameObject root, ground;
        Camera camera;
        CharacterController body;
        Construction build;
        int materials;

        GameObject Block(Vector3 position, Vector3 size, int layer = 0)
        {
            var go = new GameObject("Bloc du test");
            go.transform.SetParent(root.transform, false);
            go.transform.position = Origin + position;
            go.layer = layer;
            go.AddComponent<BoxCollider>().size = size;
            return go;
        }

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("Essai de chantier");
            build = root.AddComponent<Construction>();
            ground = Block(Vector3.down * .5f, new Vector3(40, 1, 40));
            camera = new GameObject("Vue").AddComponent<Camera>();
            camera.transform.SetParent(root.transform, false);
            camera.enabled = false;
            var actor = new GameObject("Pilote");
            actor.transform.SetParent(root.transform, false);
            actor.layer = 8;
            actor.transform.position = Origin + Vector3.up * .03f;
            body = actor.AddComponent<CharacterController>();
            body.height = 1.8f; body.radius = .34f; body.center = Vector3.up * .9f;
            body.skinWidth = .035f; body.stepOffset = .35f; body.slopeLimit = 50;
            body.minMoveDistance = 0;
            materials = 30;
            Physics.SyncTransforms();
        }

        [TearDown]
        public void TearDown()
        {
            root.SetActive(false);
            Object.Destroy(root);
        }

        void Preview(int type)
        {
            Physics.SyncTransforms();
            build.Preview(type, camera, body.transform, materials);
        }

        Piece Construct(int type)
        {
            int before = materials;
            Preview(type);
            Assert.IsTrue(build.Valid, build.Reason);
            Assert.IsTrue(build.Place(ref materials), build.Reason);
            Assert.IsFalse(build.Place(ref materials), "Double validation");
            Assert.AreEqual(before - 10, materials);
            foreach (var piece in root.GetComponentsInChildren<Piece>())
                if (piece.Type == type) return piece;
            Assert.Fail("Pièce absente");
            return null;
        }

        void Reject(string expected)
        {
            int before = materials;
            Preview(0);
            Assert.IsFalse(build.Valid);
            Assert.IsFalse(build.Place(ref materials));
            Assert.AreEqual(before, materials);
            Assert.AreEqual(expected, build.Reason);
        }

        [Test]
        public void RejetsSansFrais()
        {
            materials = 9;
            Reject("Matériaux insuffisants");
            materials = 30;
            ground.SetActive(false);
            Reject("Appui manquant");
            ground.SetActive(true);
            camera.transform.rotation = Quaternion.Euler(-65, 0, 0);
            Reject("Hors de portée");
            camera.transform.rotation = Quaternion.identity;
            var wall = Block(new Vector3(0, 1.5f, 2), new Vector3(3, 3, .2f));
            Reject("Vue bloquée");
            wall.SetActive(false);
            Preview(0);
            Assert.IsTrue(build.Valid, build.Reason);
            var bot = Block(new Vector3(0, 1, 5), Vector3.one, 8);
            Assert.IsFalse(build.Place(ref materials), "Un bot entre après la prévisualisation");
            Assert.AreEqual(30, materials);
            bot.SetActive(false);
            Construct(0);
            Reject("Déjà occupé");
            Assert.AreEqual(20, materials);
        }

        [Test]
        public void RotationEtAnnulation()
        {
            Preview(0);
            build.Rotate();
            Preview(0);
            Preview(-1);
            Assert.IsFalse(build.Place(ref materials));
            Assert.AreEqual(30, materials);
            build.Rotate();
            var wall = Construct(0);
            Assert.That(Mathf.Abs(wall.transform.right.z), Is.EqualTo(1).Within(.001f));
        }

        [Test]
        public void MurRampeSolEtEffondrement()
        {
            Piece wall = Construct(0);
            Piece ramp = Construct(2);
            Physics.SyncTransforms();
            for (int i = 0; i < 220 && body.transform.position.z < Origin.z + 4.3f; i++)
                body.Move(new Vector3(0, -.035f, .08f));
            Assert.Greater(body.transform.position.y, Origin.y + 2.4f, "Montée de rampe");
            Piece deck = Construct(1);
            Assert.AreEqual(0, materials);
            Physics.SyncTransforms();
            for (int i = 0; i < 80 && body.transform.position.z < Origin.z + 6; i++)
                body.Move(new Vector3(0, -.035f, .08f));
            Assert.Greater(body.transform.position.z, Origin.z + 5.9f);
            Assert.AreEqual(Origin.y + 3, body.transform.position.y, .16f, "Traversée de la jonction");
            build.Hit(wall, 60);
            Assert.Greater(wall.Health, 0);
            build.Hit(wall, 200);
            Assert.IsTrue(deck.gameObject.activeSelf, "La rampe reste un appui");
            build.Hit(ramp, 200);
            Assert.IsFalse(deck.gameObject.activeSelf, "Le dernier appui est détruit");
            Assert.AreEqual(0, root.GetComponentsInChildren<Piece>().Length);
        }

        [UnityTest]
        public IEnumerator MurInterromptPuisLibereLeChemin()
        {
            var sources = new List<NavMeshBuildSource>
            {
                new NavMeshBuildSource
                {
                    shape = NavMeshBuildSourceShape.Box,
                    size = new Vector3(4, 1, 20),
                    transform = Matrix4x4.Translate(Origin + new Vector3(0, -.5f, 4))
                }
            };
            var nav = NavMeshBuilder.BuildNavMeshData(NavMesh.GetSettingsByIndex(0), sources,
                new Bounds(Origin + Vector3.forward * 4, new Vector3(6, 6, 22)), Vector3.zero, Quaternion.identity);
            Assert.IsNotNull(nav);
            var handle = NavMesh.AddNavMeshData(nav);
            var path = new NavMeshPath();
            bool Passable() => NavMesh.CalculatePath(Origin, Origin + Vector3.forward * 9, NavMesh.AllAreas, path)
                               && path.status == NavMeshPathStatus.PathComplete;
            try
            {
                Assert.IsTrue(Passable(), "Couloir initial");
                var wall = Construct(0);
                for (int i = 0; i < 20 && Passable(); i++) yield return null;
                Assert.IsFalse(Passable(), "Obstacle dynamique ignoré");
                build.Hit(wall, 200);
                for (int i = 0; i < 20 && !Passable(); i++) yield return null;
                Assert.IsTrue(Passable(), "Couloir encore bloqué");
            }
            finally
            {
                handle.Remove();
                Object.Destroy(nav);
            }
        }
    }
}
#endif
