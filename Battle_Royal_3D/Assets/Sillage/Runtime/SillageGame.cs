using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using Unity.AI.Navigation;

namespace Sillage
{
    public enum ScreenMode { Home, Play, Pause, Settings, Map, Result, Locker, Arsenal, Inventory, Gestures, Network, Spectate, Turbine }

    public sealed partial class SillageGame : MonoBehaviour
    {
        public MatchRules rules;
        public Camera lens;
        public Pilot prefab;
        public InputActionAsset controls;
        public Island island;
        public Effects fx;
        public Storm zone;
        public Construction builds;
        public Pilot human;
        public readonly List<Pilot> roster=new();
        public readonly List<Drop> drops=new();
        readonly Dictionary<Collider,GameObject> trees=new();
        readonly Dictionary<GameObject,int> wood=new();
        readonly List<UnityEngine.Object> owned=new();
        readonly List<Transform> motors=new();
        NavMeshPath retreatPath;
        public int survivors, rank, seed;
        public float elapsed;
        public ScreenMode mode;
        ScreenMode back;
        Transform round,ship,haze;
        NavMeshSurface surface;
        public int choice=-1;
        public Drop nearby;
        public bool automation;
        public float speed=1;
        public string notice;
        float notifyUntil,ignoreInput;
        int before;
        public const float FlightTime=21;
        static readonly string[] callsigns={"Vous","Iris","Zéphyr","Orso","Solal","Luce","Maï","Nacre","Ulysse","Milo","Zora","Anis"};
        public static string Callsign(Pilot p)=>p.index<callsigns.Length?callsigns[p.index]:"Pilote "+p.index;
        public static Transform Node(string name,Transform parent)
        {
            var t=new GameObject(name).transform;
            t.SetParent(parent,false); return t;
        }
        void Awake()
        {
            Application.targetFrameRate=Mobile?30:144;
            speed=rules.simulationSpeed;
            InitInput();
            fx=gameObject.AddComponent<Effects>();
            island=Node("Île du Levant",transform).gameObject.AddComponent<Island>();
            island.Generate(rules.seed);
            foreach(var tree in island.harvestables)
                foreach(var c in tree.GetComponentsInChildren<Collider>()) trees[c]=tree;
            surface=island.gameObject.AddComponent<NavMeshSurface>();
            surface.collectObjects=CollectObjects.Children;
            surface.useGeometry=NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask=1; surface.overrideVoxelSize=true; surface.voxelSize=.19f;
            surface.BuildNavMesh();
            retreatPath=new NavMeshPath();
            PrepareSky();
            BuildMap();
            CreateShowcase();
            SetMode(ScreenMode.Home);
            OrbitV2();
            CheckSessionArguments();
#if STORMDIVE_COMPACT
            // Respecter les dimensions demandées par le lanceur ou les tests.
            if(!testMode && !Application.isBatchMode &&
               !System.Array.Exists(System.Environment.GetCommandLineArgs(),
                    a=>a.StartsWith("-screen-",System.StringComparison.OrdinalIgnoreCase)))
                SetDisplayMode(true);
#endif
            if (!testMode && System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-sd-check")>=0)
                gameObject.AddComponent<FlightCheck>();
        }
        public Vector3 Reachable(Vector3 p,float distance)
        {
            if(NavMesh.SamplePosition(p,out var hit,distance,NavMesh.AllAreas)) return hit.position;
            return new Vector3(float.NaN,0,0);
        }
        public Vector3 Safe(Vector3 p)
        {
            p.y=Island.Height(p.x,p.z);
            Vector3 spot=Reachable(p,5);
            if(float.IsNaN(spot.x)|| spot.y<1 || !NavMesh.FindClosestEdge(spot,out var edge,NavMesh.AllAreas) || edge.distance<1
                || Physics.CheckCapsule(spot+Vector3.up*.45f,spot+Vector3.up*1.6f,.37f,1)) return Vector3.one*float.NaN;
            Vector3 crossroad=Reachable(new Vector3(0,8,0),4);
            if(float.IsNaN(crossroad.x) || !NavMesh.CalculatePath(crossroad,spot,NavMesh.AllAreas,retreatPath)
                || retreatPath.status!=NavMeshPathStatus.PathComplete) return Vector3.one*float.NaN;
            return spot;
        }
        public void SetMode(ScreenMode next)
        {
            if(next!=mode) ResetPadMenu();
            if(Mobile && next!=mode) ResetFingers();
            mode=next;
            if(next!=ScreenMode.Turbine)pendingTurbine=null;
            if (showcase) showcase.gameObject.SetActive(!round);
            bool live=next==ScreenMode.Play;
            if(!live && preparingThrow)CancelThrow();
            bool freeze=!Online && next!=ScreenMode.Home && !live && round!=null;
            Time.timeScale=freeze?0:live?speed:1;
            AudioListener.pause=freeze;
            Cursor.lockState=live&&!Mobile&&!automation?CursorLockMode.Locked:CursorLockMode.None;
            Cursor.visible=!live||automation;
            ignoreInput=Time.unscaledTime+.16f;
            ConfigureMaps();
        }
        void ClearRound()
        {
            ResetDeaths();
            ResetGrenades();
            turbines.Clear();
            ResetWorld();
            Finished=false;
            if(round) {round.gameObject.SetActive(false);Destroy(round.gameObject);round=null;}
            foreach(var tree in island.harvestables) tree.SetActive(true);
            wood.Clear(); drops.Clear(); roster.Clear(); motors.Clear(); fx.Clear();
            nearby=null; choice=-1; notifyUntil=confirmUntil=warnUntil=0;
            releaseTrigger=movingItem=false;exchange=null;
            distance=5; lift=0; rank=0; elapsed=0;
        }
        public void Home()
        {
            ClearRound(); EnterSalon(ScreenMode.Home);
        }
        public void StartRound()
        {
            ClearRound();
            seed=rules.fixedSeed||automation?rules.seed:unchecked(System.Environment.TickCount);
            Random.InitState(seed);
            round=Node("Manche",transform);
            builds=Node("Constructions",round).gameObject.AddComponent<Construction>();
            zone=new Storm(rules,seed,Safe);
            haze=CreateFront(round);
            ship=Platform(round);
            ship.position=Route(0);
            survivors=rules.bots+humans;
            int local=Online?LocalIndex:0;
            for(int i=0;i<survivors;i++) {
                Pilot p=Instantiate(prefab,round);
                p.name="Pilote "+i; roster.Add(p);
                p.Join(this,i,ship.position);
                if(i==local) human=p;
                if(i<humans) {
                    p.visual.Dress(Online?players[i].skin:skin,Online?players[i].wing:glider);
                    continue;
                }
                p.destination=island.spawns[(i-humans)%island.spawns.Count];
                p.leaveAt=Mathf.Clamp((p.destination.x+218)/436*FlightTime+Random.Range(-1.2f,1.2f),1,FlightTime);
            }
            if(!Replica && !DuelMode) GenerateLoot();
            yaw=118; human.pitch=30;
            if(DuelMode) Arena();
            SetMode(ScreenMode.Play);
            Follow();
            Debug.Log($"Manche {seed} · {survivors} pilotes, {drops.Count} objets, cible {zone.target}");
        }
        void GenerateLoot()
        {
            GenerateChests();
            int order=0;
            foreach(Vector3 pos in island.loot) {
                SpawnDrop(pos,RandomGun());
                Stack bonus=(order++%3) switch {
                    0=>new Stack(Items.Shield,1), 1=>new Stack(Items.Heal,1), _=>new Stack(Items.Ammo,rules.loot.rounds)
                };
                Scatter(pos,bonus);
                var grenade=rules.loot.RollGrenade(false);
                if(!grenade.Empty) Scatter(pos,grenade);
            }
        }
        Stack RandomGun()
        {
            int id=rules.loot.Roll(rules.weapons.Length);
            return new Stack(id,rules.weapons[id].capacity);
        }
        public Drop SpawnDrop(Vector3 p,Stack item)
        {
            var d=Node(Items.Name(item.item,rules.weapons),round).gameObject.AddComponent<Drop>();
            if(Physics.Raycast(p+Vector3.up*.42f,Vector3.down,out var support,1.3f,513)) {
                p=support.point;
                d.transform.rotation=Quaternion.FromToRotation(Vector3.up,support.normal);
            }
            d.transform.position=p+Vector3.up*.016f;
            d.Init(item,rules.weapons);
            if(d.Turbine)MarkTurbine(d);
            drops.Add(d); Register(d);return d;
        }
        void Scatter(Vector3 origin,Stack item)
        {
            Vector3 point=origin;
            for(int i=0;i<6;i++) {
                var off=Random.insideUnitCircle.normalized*Random.Range(.84f,1.84f);
                Vector3 dst=origin+new Vector3(off.x,0,off.y)+Vector3.up*.55f;
                if(Physics.Linecast(origin+Vector3.up*.55f,dst,513)) continue;
                if(Physics.Raycast(dst,Vector3.down,out var h,240,513)) {point=h.point;break;}
            }
            SpawnDrop(point,item);
        }
        public bool CanTake(Pilot p,Drop d)=>p.alive && !p.Air && !p.bag.Full(d.stack.item) && (d.pos-p.pos).sqrMagnitude<7.84f &&
            !Physics.Linecast(p.Eye,d.pos+Vector3.up*.38f,513);
        public void Take(Pilot p,Drop d)
        {
            if(d && d.Turbine) {
                if(p.index>=humans)ClaimTurbine(p,d,p.shield<50 || p.bag.Full(Items.Smoke)?1:0);
                return;
            }
            if(Replica || !d || !CanTake(p,d) || !drops.Remove(d)) return;
            Unregister(d);
            p.action=0;
            var l=rules.loot;
            if(d.stack.item==Items.Crate) {
                Scatter(d.pos,RandomGun());
                Scatter(d.pos,new Stack(Items.Ammo,l.rounds));
                Scatter(d.pos,new Stack(Random.value<.5f?Items.Heal:Items.Shield,1));
                Scatter(d.pos,new Stack(Items.Wood,l.materials));
                var grenade=l.RollGrenade(true);
                if(!grenade.Empty) Scatter(d.pos,grenade);
            } else {
                var old=p.bag.Put(d.stack);
                if(!old.Empty) Scatter(p.pos,old);
            }
            fx.Play(Cue.Box,d.pos);
            if(nearby==d) nearby=null;
            d.gameObject.SetActive(false); Destroy(d.gameObject);
        }
        public void Impact(Pilot p,RaycastHit hit,float amount,bool tool)
        {
            var piece=hit.collider.GetComponentInParent<Piece>();
            if(piece) { builds.Hit(piece,tool?70:amount); fx.Play(Cue.Crack,hit.point); }
            else if(tool && trees.TryGetValue(hit.collider,out var tree)) {
                wood.TryGetValue(tree,out int cuts);
                wood[tree]=cuts+1;
                p.bag.materials+=10;
                if(cuts>=2) tree.SetActive(false);
                if(p==human)Notify("+10 BOIS"); fx.Play(Cue.Crack,hit.point);
            }
        }
        public void Eliminated(Pilot p,Pilot source)
        {
            survivors--;
            foreach(var v in p.bag.slots) if(!v.Empty) Scatter(p.pos,v);
            if(p.bag.ammo>0) Scatter(p.pos,new Stack(Items.Ammo,p.bag.ammo));
            if(p.bag.materials>0) Scatter(p.pos,new Stack(Items.Wood,p.bag.materials));
        }
        public void Notify(string msg) {notice=msg;notifyUntil=Time.time+2.6f;}
        static Vector3 Route(float t)=>new(Mathf.Lerp(-218,218,t/FlightTime),124,0);
        void Update()
        {
            if(!automation && !testMode && Keyboard.current?.f11Key.wasPressedThisFrame==true)
                SetDisplayMode(!Screen.fullScreen);
            TickNetwork();
            if(testMode && round)CompeteForLoot();
            if(!automation) PollGamepad();
            if(Mobile) PollTouch();
            if(!automation) MenuKeys();
            if(!round) {OrbitV2();UpdateShowcase();return;}
            if(mode==ScreenMode.Turbine && (!pendingTurbine || !pendingTurbine.gameObject.activeSelf || !CanTake(human,pendingTurbine)))
                SetMode(ScreenMode.Play);
            TickTurbines();
            if(Replica) {AnimateReplica();return;}
            if(Finished || (!Online && mode!=ScreenMode.Play)) return;
            float dt=Time.deltaTime; elapsed+=dt;
            before=survivors;
            TickGrenades();
            if(zone.Tick(dt)) {
                fx.Play(Cue.Alarm,human.pos);
                Notify(zone.moving?"LA BRUME AVANCE":"NOUVEAU REFUGE");
            }
            haze.position=zone.center; haze.localScale=new Vector3(zone.radius,1,zone.radius);
            ship.position=Route(elapsed);
            ship.gameObject.SetActive(!DuelMode && elapsed<=FlightTime);
            if(ship.gameObject.activeSelf)
                foreach(var motor in motors) motor.Rotate(0,dt*710,0);
            foreach(var p in roster) {
                if(!p.alive) continue;
                if(p.onboard) {
                    p.transform.position=ship.position;
                    if(elapsed>=FlightTime || (p.index>=humans && elapsed>=p.leaveAt)) p.JumpShip();
                }
                if(p==human) {
                    if(!automation && mode==ScreenMode.Play) Control();
                    else if(!p.onboard) {if(p.Air) p.Fly(Vector3.zero); else {p.Walk(Vector3.zero,false);if(Online)p.TickAction();}}
                }
                else if(p.index<humans) SimulateInput(p);
                else if(!p.onboard) p.brain.Tick(Time.time);
                if(p.onboard || !p.alive) continue;
                p.Pose();
                if(p.pos.y<.15f) {p.Hurt(250,null,true,Cause.Sea);continue;}
                if(zone.Outside(p.pos)) p.Hurt(zone.damage*dt,null,true,Cause.Storm);
                if(!p.alive) continue;
                LiftAtTurbine(p);
                foreach(var v in island.vents)
                    if(p.pos.y>v.y-.6f && p.pos.y<v.y+30 && Storm.Distance(v,p.pos)<3.8f) {p.Lift();break;}
            }
            Finished=survivors<2 || !Online && !human.alive;
            if(Finished && DuelMode && survivors==1)wins[roster[0].alive?0:1]++;
            UpdateOutcome();
        }
        void UpdateOutcome()
        {
            if(Finished || !human.alive && rank==0) {
                rank=human.alive?1:Placement(human);
                if(mode==ScreenMode.Result)return;
                SetMode(ScreenMode.Result);
            }
        }
        void LateUpdate()
        {
            if(mode==ScreenMode.Play) Follow();
            else if(mode==ScreenMode.Result || mode==ScreenMode.Spectate) DeathCamera();
            if(Host && round) Publish();
        }
        void OnApplicationFocus(bool focus)
        {
            if(!focus && !automation && mode==ScreenMode.Play) SetMode(ScreenMode.Pause);
        }
        void OnDestroy()
        {
            StopRoom();RestoreSolo();
            Time.timeScale=1; AudioListener.pause=false;
            Cursor.lockState=CursorLockMode.None; Cursor.visible=true;
            if(input) {input.Disable();Destroy(input);}
            foreach(var a in owned) if(a) Destroy(a);
            if(surface && surface.navMeshData) Destroy(surface.navMeshData);
        }
    }
}
