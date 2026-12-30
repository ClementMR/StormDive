#if UNITY_INCLUDE_TESTS
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Sillage.Tests
{
    public sealed class AttributionTests
    {
        SillageGame game;
        Scene scene;
        float volume, scale;
        int targetFps, quality;
        bool paused, visible;
        CursorLockMode cursor;
        Random.State rng;

        [UnitySetUp]
        public IEnumerator Open()
        {
            rng = Random.state;
            volume = AudioListener.volume;
            paused = AudioListener.pause;
            scale = Time.timeScale;
            cursor = Cursor.lockState;
            visible = Cursor.visible;
            targetFps = Application.targetFrameRate;
            quality = QualitySettings.GetQualityLevel();
            yield return SceneManager.LoadSceneAsync("Sillage");
            scene = SceneManager.GetActiveScene();
            game = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<SillageGame>()).Single();
            game.automation = true;
            game.StartRound();
            // Le test commande seul la chronologie et les déplacements.
            game.enabled = false;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator Close()
        {
            if (scene.IsValid() && scene.isLoaded)
            {
                SceneManager.SetActiveScene(SceneManager.CreateScene("Après attribution"));
                yield return SceneManager.UnloadSceneAsync(scene);
            }
            Random.state = rng;
            AudioListener.volume = volume;
            AudioListener.pause = paused;
            Time.timeScale = scale;
            Cursor.lockState = cursor;
            Cursor.visible = visible;
            Application.targetFrameRate = targetFps;
            QualitySettings.SetQualityLevel(quality);
        }

        [UnityTest]
        public IEnumerator TirFatalBilanDixSecondesEtRelecture()
        {
            Pilot a = game.human, b = game.roster[1];
            a.JumpShip();
            b.JumpShip();
            b.transform.position = a.pos + Vector3.right * 46;
            game.elapsed = 1;
            a.Hurt(14,b);
            b.shield = 26;
            game.elapsed = 11.1f;
            a.Hurt(21,b);
            b.Hurt(40,a,false,Cause.Shot,0);
            b.Hurt(280,a,false,Cause.Shot,2,true);
            var outcome = game.DeathOf(b);
            Assert.AreEqual(a.index,outcome.killer);
            Assert.AreEqual(2,outcome.weapon);
            Assert.IsTrue(outcome.head);
            Assert.AreEqual(46,outcome.distance,.01f);
            Assert.AreEqual(21,outcome.dealt);
            Assert.AreEqual(126,outcome.received);
            Assert.AreEqual(126,game.DamageDealt(a));
            Assert.AreEqual(46,game.BestShot(a),.01f);
            int items = game.drops.Count;
            b.Hurt(500,a);
            Assert.IsFalse(b.body.enabled);
            Assert.AreEqual(1,a.kills);
            Assert.AreEqual(game.roster.Count-1,game.survivors);
            using var memory = new MemoryStream();
            using var writer = new BinaryWriter(memory);
            game.WriteDeaths(writer);
            writer.Flush();
            using var reader = new BinaryReader(memory);
            for (int i=0;i<2;i++)
            {
                memory.Position = 0;
                game.ReadDeaths(reader);
                Assert.AreEqual(memory.Length,memory.Position);
                Assert.AreSame(outcome,game.DeathOf(b));
                Assert.AreEqual(items,game.drops.Count);
                Assert.AreEqual(1,a.kills);
            }
            yield return new WaitForSecondsRealtime(1.3f);
            b.Pose();
            Assert.IsFalse(b.visual.gameObject.activeSelf);
            game.StartRound();
            Assert.IsNull(game.DeathOf(game.human));
            Assert.AreEqual(0,game.DamageDealt(game.human));
            Assert.AreEqual(0,game.human.kills);
            Assert.AreEqual(game.roster.Count,game.survivors);
            game.human.JumpShip();
            game.human.Pose();
            Assert.IsTrue(game.human.visual.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator GrenadePosthumeAutodestructionEtEnvironnement()
        {
            var a = game.human;
            var bot = game.roster[1];
            bot.Hurt(300,a,false,Cause.Frag,origin:bot.pos);
            a.Hurt(300,bot,false,Cause.Shot,1);
            Assert.AreEqual(bot.index,game.DeathOf(a).killer);
            Assert.AreEqual(1,bot.kills);
            Assert.AreEqual(game.Placement(a),game.Placement(bot),"Éliminations dans la même image");
            var other = game.roster[2];
            other.Hurt(500,bot,false,Cause.Frag,origin:other.pos+Vector3.left);
            Assert.AreEqual(2,bot.kills);
            Assert.AreEqual(bot.index,game.DeathOf(other).killer);
            Assert.AreEqual(Cause.Frag,game.DeathOf(other).cause);
            var self = game.roster[3];
            self.Hurt(500,self,false,Cause.Frag,origin:self.pos);
            Assert.AreEqual(self.index,game.DeathOf(self).killer);
            Assert.AreEqual(0,self.kills);

            int i = 4;
            foreach (var why in new[] {Cause.Storm,Cause.Sea,Cause.Fall,Cause.Disconnect})
            {
                var p = game.roster[i++];
                p.Hurt(4,bot);
                p.Hurt(200,null,true,why);
                Assert.AreEqual(-1,game.DeathOf(p).killer);
                Assert.AreEqual(why,game.DeathOf(p).cause);
            }
            Assert.AreEqual(2,bot.kills);
            yield return null;
        }

        [UnityTest]
        public IEnumerator ImpulsionJusquaLaPremiereReceptionEtProtectionDuPlaneur()
        {
            var slab = new GameObject("Terrasse de réception");
            slab.transform.position = new Vector3(0,68,0);
            slab.AddComponent<BoxCollider>().size = new Vector3(40,2,40);
            Physics.SyncTransforms();
            var thrower = game.roster[1];
            var p = game.human;
            p.JumpShip();
            p.diving = false;
            void Move(Vector3 position)
            {
                p.body.enabled = false;
                p.transform.position = position;
                p.body.enabled = true;
                p.vertical = 0;
                Physics.SyncTransforms();
            }
            void Land()
            {
                for (int n=0;n<20000;n++)
                {
                    if (p.gliding) p.Fly(Vector3.zero);
                    else p.Walk(Vector3.zero,false);
                    if (!p.alive || p.Ground) return;
                }
                Assert.Fail("Pas de réception sur la terrasse");
            }
            Assert.AreEqual(0,Pilot.FallDamage(6));
            Move(Vector3.up * 91);
            p.Impulse(thrower,Vector3.up * 4,p.pos);
            Assert.IsTrue(p.ToggleGlider());
            Land();
            Assert.AreEqual(100,p.hp,"La voile annule les dégâts et le crédit");
            p.Impulse(thrower,Vector3.up * 4,p.pos);
            Land();
            Assert.AreEqual(100,p.hp);
            Move(Vector3.up * 91);
            Land();
            Assert.AreEqual(Cause.Fall,game.DeathOf(p).cause);
            Assert.AreEqual(-1,game.DeathOf(p).killer);
            Assert.AreEqual(0,thrower.kills);

            p = game.roster[2];
            p.JumpShip();
            p.diving = false;
            Move(Vector3.up * 91);
            p.Impulse(thrower,new Vector3(2,5,0),p.pos+Vector3.back);
            thrower.Hurt(250,null,true,Cause.Storm);
            Land();
            var death = game.DeathOf(p);
            Assert.AreEqual(Cause.Impulse,death.cause);
            Assert.AreEqual(thrower.index,death.killer);
            Assert.AreEqual(1,thrower.kills);
            yield return null;
        }
    }
}
#endif
