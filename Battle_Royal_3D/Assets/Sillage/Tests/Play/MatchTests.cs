#if UNITY_INCLUDE_TESTS
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Sillage.Tests
{
    public sealed class MatchTests
    {
        SillageGame game;
        Scene scene;
        Random.State random;
        float scale, volume;
        int frameRate, quality;
        bool paused, visible;
        CursorLockMode cursor;

#if UNITY_EDITOR
        [UnityTest]
        public IEnumerator HuitPlacesRefusDeConnexionEtDepartEnManche()
        {
            var loop=System.Net.IPAddress.Loopback;
            var probe=new System.Net.Sockets.TcpListener(loop,0);
            probe.Start();
            int port=((System.Net.IPEndPoint)probe.LocalEndpoint).Port;
            try {
                game.OpenProbe(port);
                Assert.IsFalse(game.Online,"Port occupé");
            } finally {probe.Stop();}
            game.OpenProbe(port);
            Assert.IsTrue(game.Host);
            var peers=new System.Collections.Generic.List<System.Net.Sockets.TcpClient>();
            void Write(System.Net.Sockets.TcpClient client,byte[] data)=>client.GetStream().Write(data,0,data.Length);
            System.Net.Sockets.TcpClient Hello(int protocol)
            {
                var guest=new System.Net.Sockets.TcpClient { SendTimeout=1500,ReceiveTimeout=1500,NoDelay=true };
                peers.Add(guest);
                Assert.IsTrue(guest.ConnectAsync(loop,port).Wait(2000));
                Write(guest,Wire.Frame(Message.Hello,w=>{
                    w.Write(protocol);w.Write("Écume "+peers.Count);w.Write(0);w.Write(0);
                }));
                return guest;
            }
            IEnumerator Until(System.Func<bool> condition,string message)
            {
                float timeout=Time.realtimeSinceStartup+4;
                while(!condition()) {
                    Assert.Less(Time.realtimeSinceStartup,timeout,message);
                    yield return null;
                }
            }
            IEnumerator Rejected(int protocol,string expected)
            {
                var other=Hello(protocol);
                var stream=other.GetStream();
                yield return Until(()=>other.Available>=5,"Réponse de refus");
                using var reader=new System.IO.BinaryReader(stream);
                Assert.Greater(reader.ReadInt32(),1);
                Assert.AreEqual((byte)Message.Error,reader.ReadByte());
                StringAssert.Contains(expected,reader.ReadString());
            }
            byte[] ready=Wire.Frame(Message.Ready,w=>w.Write(true));
            try {
                for(int i=0;i<7;i++)Write(Hello(Wire.Version),ready);
                yield return Until(()=>game.OccupiedSeats==8 && game.AllReady,"Huit places");
                yield return Rejected(Wire.Version-1,"incompatible");
                yield return Rejected(Wire.Version,"complet");
                game.LaunchProbe();
                Assert.IsTrue(game.CountingDown);
                Write(peers[0],Wire.Frame(Message.Ready,w=>w.Write(false)));
                yield return Until(()=>!game.CountingDown,"Départ annulé");
                Assert.IsFalse(game.AllReady);
                Write(peers[0],ready);
                yield return Until(()=>game.AllReady,"Nouveau départ");
                game.LaunchProbe();
                game.LaunchProbe();
                yield return Until(()=>game.mode==ScreenMode.Play,"Démarrage");
                Assert.AreEqual(8,game.humans);
                Assert.AreEqual(12,game.roster.Count);
                yield return Rejected(Wire.Version,"en cours");
                Write(peers[0],Wire.Frame(Message.Quit));
                yield return Until(()=>game.OccupiedSeats==7,"Déconnexion");
                Assert.AreEqual(11,game.survivors);
                Assert.AreEqual(1,game.roster.Count(p=>game.DeathOf(p)?.cause==Cause.Disconnect));
                Assert.IsFalse(game.Finished);
            } finally {
                game.LeaveRoom();
                foreach(var guest in peers)guest.Close();
            }
        }
#endif

        int Count<T>() where T : Component => scene.GetRootGameObjects()
            .Sum(root => root.GetComponentsInChildren<T>(true).Length);

        [UnitySetUp]
        public IEnumerator OpenScene()
        {
            random = Random.state;
            scale = Time.timeScale;
            volume = AudioListener.volume;
            paused = AudioListener.pause;
            visible = Cursor.visible;
            cursor = Cursor.lockState;
            quality = QualitySettings.GetQualityLevel();
            frameRate = Application.targetFrameRate;
            yield return SceneManager.LoadSceneAsync("Sillage");
            scene = SceneManager.GetActiveScene();
            game = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<SillageGame>()).Single();
            Assert.AreEqual(ScreenMode.Home, game.mode);
            game.automation = true;
            game.speed = 4;
            game.StartRound();
        }

        [UnityTearDown]
        public IEnumerator CloseScene()
        {
            if (scene.IsValid() && scene.isLoaded)
            {
                SceneManager.SetActiveScene(SceneManager.CreateScene("Après Sillage"));
                yield return SceneManager.UnloadSceneAsync(scene);
            }
            Random.state = random;
            Time.timeScale = scale;
            AudioListener.volume = volume;
            AudioListener.pause = paused;
            Cursor.lockState = cursor;
            Cursor.visible = visible;
            QualitySettings.SetQualityLevel(quality);
            Application.targetFrameRate = frameRate;
        }

        static GameObject Block(Vector3 center, Vector3 size)
        {
            var go = new GameObject("Décor de l'essai");
            go.transform.position = center;
            go.AddComponent<BoxCollider>().size = size;
            return go;
        }

        static void Move(Pilot pilot, Vector3 point)
        {
            pilot.body.enabled = false;
            pilot.transform.SetPositionAndRotation(point, Quaternion.identity);
            pilot.body.enabled = true;
            Physics.SyncTransforms();
        }

        static IEnumerator FinishAction(Pilot pilot)
        {
            pilot.Use();
            Assert.Greater(pilot.action, 0);
            float deadline = Time.realtimeSinceStartup + 10;
            while (pilot.action > 0 && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
                pilot.TickAction();
            }
            Assert.AreEqual(0, pilot.action);
        }

        [UnityTest]
        public IEnumerator ManetteEnSituation()
        {
            var pad=InputSystem.AddDevice<Gamepad>();
            var actions=InputSystem.ListEnabledActions().Single(a =>
                a.actionMap?.name=="Menu" && a.name=="Carte").actionMap.asset;
            actions.devices=new InputDevice[]{pad};
            var oldMode=InputSystem.settings.updateMode;
            var oldFocus=InputSystem.settings.backgroundBehavior;
            #if UNITY_EDITOR
            var oldRoute=InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode=
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            #endif
            InputSystem.settings.updateMode=InputSettings.UpdateMode.ProcessEventsManually;
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            IEnumerator Button(GamepadButton button)
            {
                InputSystem.Update();
                InputState.Change(pad,new GamepadState().WithButton(button));
                if(button==GamepadButton.South)
                    Assert.IsTrue(actions["Pilotage/Saut"].WasPressedThisFrame(),"Liaison Saut de la manette virtuelle");
                yield return null;
                InputSystem.Update();
                InputState.Change(pad,new GamepadState());
                yield return null;
            }
            try {
                game.automation=false;
                game.speed=1;
                Time.timeScale=1;
                yield return new WaitForSecondsRealtime(.25f);
                yield return Button(GamepadButton.South);
                Assert.IsTrue(game.human.diving,"Sortie du transport");
                yield return Button(GamepadButton.South);
                Assert.IsTrue(game.human.gliding,"Ouverture du planeur");
                yield return Button(GamepadButton.Select);
                Assert.AreEqual(ScreenMode.Map,game.mode);
                yield return Button(GamepadButton.East);
                Assert.AreEqual(ScreenMode.Play,game.mode);
                yield return Button(GamepadButton.Start);
                Assert.AreEqual(ScreenMode.Pause,game.mode);
                yield return Button(GamepadButton.East);
                Assert.AreEqual(ScreenMode.Play,game.mode);
                yield return new WaitForSecondsRealtime(.2f);
                var heading=game.human.transform.eulerAngles.y;
                InputSystem.Update();
                InputState.Change(pad,new GamepadState{rightStick=Vector2.right});
                yield return new WaitForSecondsRealtime(.2f);
                Assert.Greater(Mathf.DeltaAngle(heading,game.human.transform.eulerAngles.y),1);
            } finally {
                game.automation=true;
                InputSystem.settings.updateMode=oldMode;
                InputSystem.settings.backgroundBehavior=oldFocus;
                #if UNITY_EDITOR
                InputSystem.settings.editorInputBehaviorInPlayMode=oldRoute;
                #endif
                InputSystem.RemoveDevice(pad);
            }
        }

        [UnityTest]
        public IEnumerator CommandesEnSituation()
        {
            // En mode batch les périphériques virtuels peuvent être désactivés.
            // Alimenter directement leur état conserve les vraies liaisons et le cycle Update.
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var mouse = InputSystem.AddDevice<Mouse>();
            var controls = InputSystem.ListEnabledActions().Single(a =>
                a.actionMap?.name == "Menu" && a.name == "Carte").actionMap.asset;
            controls.devices = new InputDevice[] { keyboard, mouse };
            Pilot p = game.human;
            var oldFocus = InputSystem.settings.backgroundBehavior;
            #if UNITY_EDITOR
            var oldRoute = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            #endif
            var oldMode = InputSystem.settings.updateMode;
            InputSystem.settings.updateMode = InputSettings.UpdateMode.ProcessEventsManually;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            IEnumerator KeyStroke(Key key)
            {
                InputSystem.Update();
                InputState.Change(keyboard, new KeyboardState(key));
                yield return null;
                InputSystem.Update();
                InputState.Change(keyboard, new KeyboardState());
                yield return null;
            }
            try
            {
                game.automation = false;
                yield return new WaitForSecondsRealtime(.25f);
                yield return KeyStroke(Key.Space);
                Assert.IsFalse(p.onboard, "Saut manuel");
                Assert.IsTrue(p.diving);
                yield return KeyStroke(Key.Space);
                Assert.IsTrue(p.gliding, "Déploiement manuel en altitude");
                yield return KeyStroke(Key.Space);
                Assert.IsTrue(p.diving, "Reprise de la chute libre");
                var terrace = Vector3.up * 78;
                Block(terrace - Vector3.up * .5f, new Vector3(30, 1, 30));
                Move(p, terrace + Vector3.up * .6f);
                yield return new WaitForSeconds(.8f);
                Assert.IsTrue(p.Ground);
                yield return KeyStroke(Key.B);
                Assert.IsTrue(p.visual.Performing);
                yield return KeyStroke(Key.Tab);
                Assert.IsFalse(p.visual.Performing);
                Assert.AreEqual(ScreenMode.Inventory,game.mode);
                Assert.IsFalse(controls["Combat/Feu"].enabled);
                Assert.AreEqual(0,Time.timeScale);
                yield return KeyStroke(Key.Tab);
                Assert.AreEqual(ScreenMode.Play,game.mode);
                yield return KeyStroke(Key.G);
                Assert.AreEqual(ScreenMode.Gestures,game.mode);
                yield return KeyStroke(Key.Escape);
                Assert.AreEqual(ScreenMode.Play,game.mode);
                yield return new WaitForSecondsRealtime(.18f);
                var pos = p.pos;
                InputSystem.Update();
                InputState.Change(keyboard, new KeyboardState(Key.W, Key.LeftShift));
                yield return new WaitForSeconds(.45f);
                InputSystem.Update();
                InputState.Change(keyboard, new KeyboardState());
                yield return null;
                Assert.Greater(Storm.Distance(p.pos, pos), 1.5f);
                game.SpawnDrop(p.pos, new Stack(0, 20));
                yield return KeyStroke(Key.E);
                Assert.AreEqual(0, p.bag.Hand);
                yield return KeyStroke(Key.Digit2);
                Assert.AreEqual(1, p.bag.selected);
                yield return KeyStroke(Key.Digit1);
                Assert.AreEqual(0, p.bag.selected);
                InputSystem.Update();
                InputState.Change(mouse, new MouseState().WithButton(MouseButton.Left));
                yield return null;
                InputSystem.Update();
                InputState.Change(mouse, new MouseState());
                yield return null;
                Assert.Less(p.rounds, 20);
                // À sec, sélectionner une autre arme sans tirer la première balle de celle-ci.
                p.bag.Put(new Stack(2,7));
                p.Select(0);
                p.bag.slots[0].count=0;
                p.bag.ammo=0;
                InputSystem.Update();
                InputState.Change(mouse, new MouseState().WithButton(MouseButton.Left));
                yield return null;
                Assert.AreEqual(2,p.bag.Hand);
                Assert.AreEqual(7,p.rounds);
                InputSystem.Update();
                InputState.Change(mouse, new MouseState());
                yield return null;
                p.bag.Put(new Stack(Items.Heal,1));
                p.bag.Put(new Stack(Items.Shield,1));
                p.bag.Put(new Stack(0,16));
                var pickup=game.SpawnDrop(p.pos,new Stack(1,4));
                yield return KeyStroke(Key.E);
                Assert.AreEqual(ScreenMode.Inventory,game.mode,"Échange à confirmer");
                yield return KeyStroke(Key.Escape);
                Assert.AreEqual(0,p.bag.Hand);
                Assert.Contains(pickup,game.drops);
                yield return new WaitForSecondsRealtime(.18f);
                int remaining = p.rounds;
                yield return KeyStroke(Key.Q);
                Assert.AreEqual(0, game.choice);
                Assert.IsTrue(controls["Atelier/Poser"].enabled);
                Assert.IsFalse(controls["Combat/Feu"].enabled);
                InputSystem.Update();
                InputState.Change(mouse, new MouseState().WithButton(MouseButton.Left));
                yield return null;
                InputSystem.Update();
                InputState.Change(mouse, new MouseState());
                yield return null;
                Assert.AreEqual(remaining, p.rounds, "Pas de tir depuis la construction");
                yield return KeyStroke(Key.Escape);
                Assert.AreEqual(ScreenMode.Pause, game.mode);
            }
            finally
            {
                game.automation = true;
                InputSystem.settings.backgroundBehavior = oldFocus;
                InputSystem.settings.updateMode = oldMode;
                #if UNITY_EDITOR
                InputSystem.settings.editorInputBehaviorInPlayMode = oldRoute;
                #endif
                InputSystem.RemoveDevice(keyboard);
                InputSystem.RemoveDevice(mouse);
            }
        }

        [UnityTest]
        public IEnumerator CasierEtVolDepuisUnToit()
        {
            var p=game.human;
            var visual=p.visual;
            var mesh=visual.GetComponent<SkinnedMeshRenderer>();
            var tenues=new System.Collections.Generic.HashSet<Mesh>();
            var ailes=new System.Collections.Generic.HashSet<Mesh>();
            p.JumpShip();
            p.ToggleGlider();
            yield return new WaitForSeconds(.65f);
            for(int i=0;i<4;i++) {
                visual.Dress(i,3-i);
                tenues.Add(mesh.sharedMesh);
                var planeur=visual.transform.Find("Voile").GetComponentsInChildren<MeshRenderer>().Single(r=>r.enabled);
                ailes.Add(planeur.GetComponent<MeshFilter>().sharedMesh);
            }
            Assert.AreEqual(4,tenues.Count);
            Assert.AreEqual(4,ailes.Count);
            Vector3 ledge=new Vector3(20,65,20);
            Block(ledge-Vector3.up*.5f,new Vector3(22,1,22));
            Move(p,ledge+Vector3.up*2);
            Assert.IsFalse(p.CanFold);
            Assert.IsFalse(p.ToggleGlider(),"Sécurité au-dessus du toit");
            yield return new WaitForSeconds(.9f);
            Assert.IsTrue(p.Ground);
            Assert.IsFalse(p.ToggleGlider(),"Pas de déploiement à l'arrêt");
            for(int id=0;id<4;id++) {
                visual.Gesture(id);
                Assert.IsTrue(visual.Performing);
                yield return new WaitForSeconds(.38f);
                p.Hurt(1,null);
                Assert.IsFalse(visual.Performing);
            }
            p.Walk(Vector3.zero,true);
            Assert.IsFalse(p.Ground);
            Assert.IsTrue(p.ToggleGlider(),"Planeur après saut sur un toit");
            Assert.IsTrue(p.gliding);
            game.Home();
            yield return null;
            Assert.AreEqual(0,Count<Pilot>());
            game.StartRound();
            Assert.AreEqual(game.rules.bots+1,game.roster.Count);
        }

        [UnityTest]
        public IEnumerator RecolteEtCourantAscendantSurIle()
        {
            var p=game.human;
            p.JumpShip();
            p.diving=false;
            var supply=game.island.harvestables.First(x=>x.name=="Crate");
            var box=supply.GetComponentInChildren<BoxCollider>().bounds;
            Move(p, box.center-Vector3.forward*2-Vector3.up*box.extents.y+Vector3.up*.03f);
            yield return new WaitForSeconds(.3f);
            Assert.IsTrue(p.Ground);
            p.Select(-1);
            int wood=p.bag.materials;
            for(int i=1;i<=3;i++)
            {
                var aim=new Ray(p.Eye, box.center-p.Eye);
                Assert.IsTrue(p.Fire(aim));
                Assert.AreEqual(wood+10*i,p.bag.materials);
                yield return new WaitForSeconds(.5f);
            }
            Assert.IsFalse(supply.activeSelf);
            var vent=game.island.vents[0];
            Move(p,vent+Vector3.up*.18f);
            yield return new WaitForSeconds(.75f);
            Assert.IsTrue(p.gliding);
            Assert.Greater(p.pos.y,vent.y+7);
            Assert.Greater(p.noiseUntil,Time.time);
            game.StartRound();
            Assert.IsTrue(supply.activeSelf);
        }

        [UnityTest]
        public IEnumerator TurbineChoixUniqueEtAscendancePartagee()
        {
            Assert.IsFalse(game.drops.First(d=>d.stack.item==Items.Crate).Turbine);
            Assert.That(game.drops.Count(d=>d.Turbine),Is.InRange(1,3));
            Vector3 point=new Vector3(12,82,0);
            Block(point-Vector3.up*.5f,new Vector3(36,1,36));
            foreach(var bot in game.roster)bot.leaveAt=SillageGame.FlightTime;
            Pilot p=game.human, enemy=game.roster[1];
            p.JumpShip();
            Move(p,point+Vector3.up*.2f);
            yield return new WaitForSeconds(.45f);
            var crate=game.SpawnDrop(point+Vector3.right,new Stack(Items.Crate,2));
            game.OpenTurbine(crate);
            Assert.AreEqual(ScreenMode.Turbine,game.mode);
            game.SetMode(ScreenMode.Play);
            Assert.AreEqual(0,game.ActiveTurbines);
            Assert.IsTrue(game.drops.Contains(crate));
            Assert.IsFalse(game.ClaimTurbine(p,crate,2));
            game.Take(p,crate);
            Assert.IsTrue(game.drops.Contains(crate),"Une ouverture ordinaire ne peut pas forcer le choix");
            enemy.JumpShip();
            enemy.diving=enemy.gliding=false;
            Move(enemy,point+Vector3.right*2+Vector3.up*.05f);
            Assert.IsTrue(game.ClaimTurbine(p,crate,0));
            Assert.IsFalse(game.ClaimTurbine(enemy,crate,1));
            Assert.AreEqual(2,p.bag.slots[p.bag.Find(Items.Smoke)].count);
            Assert.AreEqual(-1,p.bag.Find(Items.Shield));
            Assert.AreEqual(1,game.ActiveTurbines);
            yield return new WaitForSeconds(.5f);
            Assert.IsTrue(p.gliding && enemy.gliding);
            Assert.Greater(p.pos.y,point.y+4);
            Assert.Greater(enemy.pos.y,point.y+1);
            yield return new WaitForSeconds(5.8f);
            Assert.AreEqual(0,game.ActiveTurbines);
        }

        [UnityTest]
        public IEnumerator GrenadesFumeeImpulsionEtAttribution()
        {
            var origin=new Vector3(12,82,0);
            Block(origin-Vector3.up*.5f,new Vector3(36,1,36));
            foreach(var bot in game.roster) bot.leaveAt=SillageGame.FlightTime;
            Pilot p=game.human, enemy=game.roster[1];
            p.JumpShip();
            Move(p,origin+Vector3.up*.2f);
            yield return new WaitForSeconds(.45f);
            Assert.IsTrue(p.Ground);
            void Equip(Pilot pilot,int item)
            {
                pilot.bag.Put(new Stack(item,1));
                pilot.Select(pilot.bag.Find(item));
                pilot.Pose();
            }

            var wall=Block(p.Eye+Vector3.forward*.27f,new Vector3(3,3,.08f));
            Physics.SyncTransforms();
            var point=p.Eye;
            var velocity=Vector3.forward*36;
            Assert.IsTrue(SillageGame.AdvanceGrenade(ref point,ref velocity,.025f));
            Assert.Less(velocity.z,0);
            Assert.Less(point.z,p.pos.z+.27f);
            Assert.AreEqual(0,SillageGame.Exposure(p.Eye,p.Eye+Vector3.forward*2,7));
            Equip(p,Items.Smoke);
            var ahead=new Ray(p.Eye,Vector3.forward);
            Assert.IsFalse(game.Throw(p,ahead),"Le départ est obstrué");
            wall.SetActive(false);
            Assert.Greater(SillageGame.Exposure(p.Eye,p.Eye+Vector3.forward*2,7),.6f);
            game.AimGrenade(true,ahead);
            game.AimGrenade(false,ahead);
            Assert.AreEqual(1,p.rounds,"Annulation sans consommation");
            enemy.transform.position=p.pos+Vector3.right*8;
            Assert.IsTrue(enemy.brain.See(p));
            Assert.IsTrue(game.Throw(p,new Ray(p.Eye,Vector3.down)));
            Assert.IsFalse(game.Throw(p,ahead));
            Assert.AreEqual(1,game.ActiveGrenades);
            yield return new WaitForSeconds(game.rules.loot.smoke.fuse+.45f);
            enemy.transform.position=p.pos+Vector3.right*8;
            Assert.IsFalse(enemy.brain.See(p),"La fumée interrompt la vision du bot");
            Assert.IsFalse(Physics.Linecast(enemy.Eye,p.Eye,513),"Les balles traversent la fumée");

            Equip(p,Items.Impulse);
            Assert.IsTrue(game.Throw(p,new Ray(p.Eye,Vector3.down)));
            float deadline=Time.time+2;
            while(Time.time<deadline && p.vertical<=0) yield return null;
            Assert.Greater(p.vertical,0);
            Assert.AreEqual(100,p.hp,"L'impulsion ne blesse pas directement");
            game.StartRound();
            Assert.AreEqual(0,game.ActiveGrenades);
            Assert.IsFalse(game.SmokeBetween(origin,origin));
            p=game.human; enemy=game.roster[1];
            p.JumpShip();
            Move(p,origin+Vector3.up*.2f);
            yield return new WaitForSeconds(.45f);
            enemy.JumpShip();
            Move(enemy,origin+new Vector3(2,.1f,0));
            enemy.diving=enemy.gliding=false;
            enemy.body.Move(Vector3.down*.25f);
            Equip(enemy,Items.Frag);
            p.hp=10;
            Assert.IsTrue(game.Throw(enemy,new Ray(enemy.Eye,Vector3.down)));
            enemy.Hurt(250,p,weapon:0);
            float limit=Time.realtimeSinceStartup+8;
            while(p.alive && Time.realtimeSinceStartup<limit) yield return null;
            Assert.IsFalse(p.alive);
            Assert.AreEqual(Cause.Frag,game.DeathOf(p).cause);
            Assert.AreEqual(enemy.index,game.DeathOf(p).killer);
            Assert.AreEqual(1,enemy.kills,"Une seule explosion après la mort du lanceur");
        }

        [UnityTest]
        public IEnumerator VolCaisseTirProtegeRechargementEtSoins()
        {
            // Une terrasse isolée garantit la même ligne de tir si l'île est retouchée.
            Vector3 terrace = Vector3.up * 78;
            Block(terrace - Vector3.up * .5f, new Vector3(20, 1, 20));
            foreach (var bot in game.roster) bot.leaveAt = SillageGame.FlightTime;
            Pilot p = game.human;
            Assert.AreEqual(100, p.hp);
            Assert.AreEqual(0, p.shield);
            Assert.IsTrue(p.onboard);
            p.JumpShip();
            Move(p, terrace + Vector3.up * 25);
            Assert.IsTrue(p.diving);
            bool glided = false;
            float deadline = Time.realtimeSinceStartup + 15;
            while (!p.Ground && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
                glided |= p.gliding;
            }
            Assert.IsTrue(glided);
            Assert.IsTrue(p.Ground);
            Assert.AreEqual(terrace.y, p.pos.y, .1f);

            // Le mur entre la caméra et le pilote doit réduire le recul de la caméra.
            p.pitch = 0;
            yield return null;
            float Distance() => Storm.Distance(game.lens.transform.position, p.pos);
            Assert.Greater(Distance(), 2.5f);
            Vector3 back = Vector3.ProjectOnPlane(game.lens.transform.position - p.pos, Vector3.up).normalized;
            var partition = Block(p.Eye + back * 1.65f, new Vector3(.8f, 5, .8f));
            Physics.SyncTransforms();
            yield return null;
            Assert.Less(Distance(), 1.65f);
            Assert.IsFalse(Physics.Linecast(p.Eye, game.lens.transform.position, 1));
            partition.SetActive(false);
            deadline = Time.realtimeSinceStartup + 1;
            while (Distance() < 2.5f && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.GreaterOrEqual(Distance(), 2.5f);

            var crate = game.drops.First(d => d.stack.item == Items.Crate);
            crate.transform.position = terrace + Vector3.up * .06f;
            int before = game.drops.Count;
            game.Take(p, crate);
            game.Take(p, crate);
            Assert.That(game.drops.Count, Is.InRange(before + 3, before + 4), "Une ouverture et une grenade éventuelle");
            var contents = game.drops.GetRange(before - 1, game.drops.Count - before + 1);
            if(contents.Count==5) Assert.AreEqual(1,contents.Count(d=>Items.Grenade(d.stack.item)));
            game.Take(p, contents.Single(d => d.stack.item >= 0));
            game.Take(p, contents.Single(d => d.stack.item == Items.Ammo));
            Assert.IsNotNull(p.gun);
            int slot = p.bag.selected, capacity = p.gun.capacity, reserve = p.bag.ammo;
            Assert.AreEqual(capacity, p.rounds);
            Assert.AreEqual(game.rules.loot.rounds, reserve);
            p.Pose();

            // La caméra déportée voit la cible, le canon dépasse du mur.
            var target = game.roster[1];
            target.JumpShip();
            Move(target, p.pos + Vector3.forward * 2.4f);
            var wall = Block(p.pos + new Vector3(0, 1.2f, .52f), new Vector3(.86f, 2.4f, .09f));
            Physics.SyncTransforms();
            var lens = p.pos + new Vector3(1.1f, 1.24f, 0);
            var aim = new Ray(lens, target.pos + Vector3.up * 1.24f - lens);
            Assert.IsTrue(Physics.Raycast(aim, out var seen, 4, 769));
            Assert.AreSame(target.body, seen.collider);
            Assert.IsTrue(Physics.Linecast(p.Eye, p.Muzzle, 513));
            Assert.IsTrue(p.Fire(aim));
            Assert.AreEqual(100, target.hp);
            Assert.AreEqual(capacity - 1, p.rounds);
            p.Use();
            Assert.Greater(p.action, 0);
            p.Select(-1);
            Assert.AreEqual(0, p.action, "L'outil interrompt le rechargement");
            Assert.AreEqual(reserve, p.bag.ammo);
            p.Select(slot);
            wall.SetActive(false);
            p.fireAt = 0;
            Assert.IsTrue(p.Fire(aim));
            Assert.Less(target.hp, 100, "Même ligne de tir sans protection");
            target.Hurt(250, p);
            yield return FinishAction(p);
            Assert.AreEqual(capacity, p.rounds);
            Assert.AreEqual(reserve - 2, p.bag.ammo);

            int next = (p.bag.Hand + 1) % game.rules.weapons.Length;
            game.Take(p, game.SpawnDrop(p.pos, new Stack(next, game.rules.weapons[next].capacity)));
            Assert.AreSame(game.rules.weapons[next], p.gun);
            p.Select(slot);
            Assert.AreNotEqual(next, p.bag.Hand);
            p.Hurt(53, null);
            foreach (int item in new[] { Items.Heal, Items.Shield })
            {
                game.Take(p, game.SpawnDrop(p.pos, new Stack(item, 1)));
                p.Select(p.bag.Find(item));
                Assert.AreEqual(item, p.bag.Hand);
                yield return FinishAction(p);
                Assert.AreEqual(-1, p.bag.Find(item));
            }
            Assert.AreEqual(Mathf.Min(100, 47 + game.rules.loot.heal), p.hp);
            Assert.AreEqual(Mathf.Min(100, game.rules.loot.charge), p.shield);
            p.Lift();
            p.Select(slot);
            Assert.IsTrue(p.gliding);
            Assert.IsFalse(p.Fire(aim), "Tir interdit sous voile");
        }

        [UnityTest]
        public IEnumerator VictoireDefaiteEliminationsSimultaneesEtTroisRelances()
        {
            int pilots = game.rules.bots + 1, drops = game.drops.Count;
            var lens = game.lens;
            var fx = game.fx;
            var map = InputSystem.ListEnabledActions().Single(a => a.actionMap?.name == "Menu" && a.name == "Carte");
            string key = PlayerPrefs.GetInt("sillage.layout", 0) == 0 ? "<Keyboard>/semicolon" : "<Keyboard>/m";
            Assert.AreEqual(key, map.bindings[0].effectivePath);
            var controls = map.actionMap.asset;
            Assert.IsTrue(controls["Combat/Feu"].enabled);
            Assert.IsFalse(controls["Atelier/Poser"].enabled);
            game.SetMode(ScreenMode.Pause);
            Assert.IsFalse(controls["Combat/Feu"].enabled);
            Assert.IsFalse(controls["Atelier/Poser"].enabled);
            float elapsed = game.elapsed;
            yield return null;
            Assert.AreEqual(elapsed, game.elapsed);
            Assert.AreEqual(0, Time.timeScale);
            Assert.IsTrue(AudioListener.pause);
            Assert.AreEqual(CursorLockMode.None, Cursor.lockState);
            game.choice = 0;
            game.SetMode(ScreenMode.Play);
            Assert.IsFalse(controls["Combat/Feu"].enabled);
            Assert.IsTrue(controls["Atelier/Poser"].enabled);
            game.choice = -1;
            game.SetMode(ScreenMode.Play);

            for (int attempt = 0; attempt < 3; attempt++)
            {
                Pilot previous = game.human;
                if (attempt == 0)
                {
                    foreach (var bot in game.roster.Skip(1)) bot.Hurt(250, previous);
                    Assert.AreEqual(pilots - 1, previous.kills);
                }
                else if (attempt == 1)
                {
                    previous.Hurt(250, game.roster[1]);
                    int count = game.drops.Count;
                    previous.Hurt(250, game.roster[1]);
                    Assert.AreEqual(count, game.drops.Count, "Butin déposé deux fois");
                    Assert.AreEqual(1, game.roster[1].kills);
                }
                else
                {
                    foreach (var bot in game.roster.Skip(2)) bot.Hurt(250, null);
                    previous.JumpShip();
                    game.roster[1].JumpShip();
                    game.zone.radius = 0;
                    game.zone.damage = 100000;
                }
                for (int i = 0; i < 10 && game.mode == ScreenMode.Play; i++) yield return null;
                Assert.AreEqual(ScreenMode.Result, game.mode);
                Assert.AreEqual(attempt == 0 ? 1 : attempt == 1 ? pilots : 2, game.rank);
                if (attempt == 2) Assert.AreEqual(0, game.survivors);
                game.StartRound();
                Assert.AreEqual(0, game.elapsed);
                Assert.AreEqual(0, game.rank);
                Assert.AreEqual(0, game.human.kills);
                Assert.AreEqual(game.rules.seed, game.seed);
                Assert.AreEqual(pilots, game.survivors);
                Assert.AreEqual(drops, game.drops.Count);
                yield return null;
                Assert.IsTrue(previous == null, "Ancien pilote encore présent");
                Assert.AreSame(lens, game.lens);
                Assert.AreSame(fx, game.fx);
                Assert.AreEqual(1, Count<SillageGame>(), "Gestionnaire et interface");
                Assert.AreEqual(1, Count<Effects>());
                Assert.AreEqual(1, Count<Construction>());
                Assert.AreEqual(1, Count<Camera>());
                Assert.AreEqual(1, Count<AudioListener>());
                Assert.AreEqual(pilots, Count<Pilot>());
                Assert.AreEqual(drops, Count<Drop>());
            }
        }
    }
}
#endif


