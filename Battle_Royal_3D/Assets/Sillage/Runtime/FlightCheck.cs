using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
namespace Sillage
{
    // Visible diagnostic tour, launched from settings or the standalone switch.
    public sealed class FlightCheck : MonoBehaviour
    {
        SillageGame game;
        string folder;
        public bool interactive;
        public int requestedWidth=1920;
        bool showingDemo, finished;
        int originalWidth,originalHeight;
        FullScreenMode originalMode;
        float volume,speed;
        void Finish()
        {
            if(finished) return;
            finished=true;
            StopAllCoroutines();
            if(showingDemo) game.CheckRoomView(false);
            if (!interactive) { Application.Quit(); return; }
            game.automation=false;
            game.speed=speed;
            game.Home();
            AudioListener.volume=volume;
            Screen.SetResolution(originalWidth,originalHeight,originalMode);
            Destroy(this);
        }
        void Update()
        {
            if(interactive && UnityEngine.InputSystem.Keyboard.current?.escapeKey.wasPressedThisFrame==true) Finish();
        }
        IEnumerator Shot(string name)
        {
            yield return null;
            yield return new WaitForEndOfFrame();
            var tex=ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(folder,name+".png"),tex.EncodeToPNG());
            Destroy(tex);
            Debug.Log("CAPTURE "+name);
        }
        void Warp(Vector3 pos,float pitch)
        {
            var p=game.human;
            p.EndFall();
            p.body.enabled=false;
            p.transform.position=pos;
            p.body.enabled=true;
            p.vertical=0;
            game.Face(0,pitch);
            Physics.SyncTransforms();
        }
        IEnumerator Start()
        {
            game=GetComponent<SillageGame>();
            game.automation=true;
            bool uiOnly=!interactive && System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-sd-ui-only")>=0;
            game.uiCheckOnly=uiOnly;
            if(uiOnly)
                foreach(var camera in Camera.allCameras) camera.enabled=false;
            game.measurement=null;
            volume=AudioListener.volume;
            speed=game.speed;
            AudioListener.volume=0;
            if(interactive) {
                originalWidth=Screen.width; originalHeight=Screen.height;
                originalMode=Screen.fullScreenMode;
                bool small=requestedWidth==1280;
                Screen.SetResolution(small?1280:1920,small?720:1080,
                    small?FullScreenMode.Windowed:FullScreenMode.FullScreenWindow);
                yield return new WaitForSecondsRealtime(.8f);
            }
            // Attendre que le système applique le plein écran avant de nommer les captures.
            yield return new WaitForSecondsRealtime(1.2f);
            string root=Path.GetFullPath(Path.Combine(Application.dataPath,"../../../.."));
            if(!Directory.Exists(Path.Combine(root,"Assets/Sillage"))) root=Application.persistentDataPath;
            folder=Path.Combine(root,"Checks","V2-"+Screen.width);
            Directory.CreateDirectory(folder);
            Debug.Log($"ESSAI {SystemInfo.graphicsDeviceName}, {SystemInfo.processorType}, {Screen.width} x {Screen.height}");
            Debug.Log("CAPTURES "+folder);
            yield return Shot("Menu");
            game.SetMode(ScreenMode.Network);
            yield return Shot("Reseau");
            showingDemo=true;
            game.CheckRoomView(true);
            yield return Shot("Salon");
            game.CheckRoomView(false);
            showingDemo=false;
            game.EnterSalon(ScreenMode.Home);
            game.SetMode(ScreenMode.Settings);
            yield return Shot("Reglages");
            game.EnterSalon(ScreenMode.Locker);
            game.Inspect(0,1);
            yield return Shot("Casier");
            game.Inspect(1,3);
            yield return new WaitForSecondsRealtime(.85f);
            yield return Shot("Planeurs");
            game.Inspect(2,1);
            yield return new WaitForSecondsRealtime(.78f);
            yield return Shot("Emotes");
            game.EnterSalon(ScreenMode.Arsenal);
            yield return Shot("Arsenal");
            game.EnterSalon(ScreenMode.Home);
            var path=new NavMeshPath();
            var start=game.Reachable(new Vector3(0,8,0),4);
            foreach(var aim in game.island.spawns.Concat(game.island.vents)) {
                Vector3 dest=game.Reachable(aim,4);
                bool ok=NavMesh.CalculatePath(start,dest,NavMesh.AllAreas,path);
                Debug.Log($"NAV {aim} -> {dest} {ok} {path.status}");
            }
            game.StartRound();
            yield return new WaitForSecondsRealtime(1);
            yield return Shot("Plateforme");
            var p=game.human;
            p.JumpShip();
            Warp(new Vector3(-29,109,-190),42);
            yield return new WaitForSecondsRealtime(.65f);
            yield return Shot("Chute");
            p.ToggleGlider();
            Warp(new Vector3(-29,77,-190),38);
            yield return new WaitForSecondsRealtime(.66f);
            yield return Shot("Vol");
            p.gliding=false;
            Warp(new Vector3(-24,5.25f,-125),5);
            p.bag.Put(new Stack(0,28)); p.bag.ammo=60;
            yield return new WaitForSecondsRealtime(.7f);
            yield return Shot("Rue");
            p.bag.Put(new Stack(Items.Frag,2));
            p.bag.Put(new Stack(Items.Smoke,1));
            p.bag.Put(new Stack(Items.Impulse,2));
            p.bag.Put(new Stack(Items.Shield,2));
            p.Select(p.bag.Find(Items.Frag));
            game.Face(0,7);
            yield return null;
            game.CheckGrenadeView(true);
            yield return Shot("Grenade");
            game.CheckGrenadeView(false);
            p.Select(0);
            game.OpenBag();
            yield return Shot("Inventaire");
            if(uiOnly) { Finish(); yield break; }
            game.SetMode(ScreenMode.Gestures);
            yield return Shot("Roue");
            game.SetMode(ScreenMode.Play);
            var turbine=game.SpawnDrop(p.pos+p.transform.forward*1.7f,new Stack(Items.Crate,2));
            game.OpenTurbine(turbine);
            yield return Shot("Turbine");
            for(int i=1;i<5;i++) p.bag.Remove(i);
            game.SetMode(ScreenMode.Map);
            yield return Shot("Carte");
            game.SetMode(ScreenMode.Play);
            float t=Time.realtimeSinceStartup;
            int begin=Time.frameCount;
            yield return new WaitForSecondsRealtime(4);
            game.measurement=$"{Screen.width} × {Screen.height}    /    {(Time.frameCount-begin)/(Time.realtimeSinceStartup-t):F1} images/s";
            Debug.Log("MESURE "+game.measurement+" sur 4 s");
            Warp(new Vector3(0,8.2f,0),12);
            yield return new WaitForSecondsRealtime(.5f);
            game.builds.Preview(0,game.lens,p.transform,p.bag.materials);
            Debug.Log("MUR "+game.builds.Place(ref p.bag.materials));
            game.choice=2;
            game.builds.Preview(2,game.lens,p.transform,p.bag.materials);
            yield return Shot("Construction");
            game.choice=-1;
            game.builds.Preview(-1,game.lens,p.transform,0);
            Warp(new Vector3(81,3.2f,69),6);
            game.Face(90,6);
            yield return new WaitForSecondsRealtime(.42f);
            yield return Shot("Salines");
            game.speed=8;
            game.SetMode(ScreenMode.Play);
            var real=Time.realtimeSinceStartup;
            int phase=-1;
            // Keep the observer above the field and relocate to each new safe circle.
            while(game.mode==ScreenMode.Play && Time.realtimeSinceStartup-real<115) {
                if(phase!=game.zone.phase) {
                    phase=game.zone.phase;
                    Debug.Log($"ZONE {phase} {game.elapsed:F1}s / {game.survivors} en vie, {game.zone.target}");
                    if(phase==game.rules.phases.Length) {
                        // Put the observer on the ground only once the final circle
                        // closes. Take the picture before resuming the fast clock.
                        Time.timeScale=1;
                        Warp(game.zone.target+Vector3.up*.3f,3);
                        var rival=game.roster.Where(a=>a.alive && a!=p)
                            .OrderBy(a=>Vector3.Distance(p.pos,a.pos)).FirstOrDefault();
                        if(rival) {
                            Vector3 delta=rival.pos-p.pos;
                            game.Face(Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg,6);
                        }
                        yield return new WaitForSecondsRealtime(.16f);
                        yield return Shot("Refuge");
                        if(game.mode==ScreenMode.Play) Time.timeScale=game.speed;
                    }
                }
                if(game.zone.phase<game.rules.phases.Length && game.survivors>1) {
                    Warp(game.zone.target+Vector3.up*66,52);
                    p.hp=100;
                }
                yield return null;
            }
            foreach(var a in game.roster.Skip(1))
                Debug.Log($"BOT {a.index} tirs {a.brain.shots} butins {a.brain.pickups} abris {a.brain.retreats} détours {a.brain.detours} élim {a.kills} pv {a.hp} {a.pos}");
            Debug.Log($"FIN {game.mode} {game.elapsed:F1}s / {game.survivors} survivants");
            // The death camera uses unscaled time, even while the solo simulation is stopped.
            yield return new WaitForSecondsRealtime(1.35f);
            yield return Shot("Fin");
            if(game.roster.Count>1) yield return DeathExample();
            Finish();
        }

        IEnumerator DeathExample()
        {
            // Separate staged encounter to exercise the attribution and recap UI even
            // if the normal round ended in a victory or an environmental elimination.
            Debug.Log("DIAGNOSTIC V2 : échange de tirs scénarisé pour la capture du bilan.");
            game.speed=1;
            game.StartRound();
            Pilot p=game.human, bot=game.roster[1];
            p.JumpShip();
            bot.JumpShip();
            p.diving=bot.diving=false;
            Warp(new Vector3(-24,5.08f,-125),4);
            bot.body.enabled=false;
            bot.transform.position=new Vector3(-24,5.08f,-101);
            bot.body.enabled=true;
            bot.vertical=0;
            int weapon=Mathf.Min(2,game.rules.weapons.Length-1);
            bot.bag.Put(new Stack(weapon,game.rules.weapons[weapon].capacity));
            p.bag.Put(new Stack(0,game.rules.weapons[0].capacity));
            yield return new WaitForSecondsRealtime(.28f);
            bot.Hurt(37,p,false,Cause.Shot,0);
            p.Hurt(42,bot,false,Cause.Shot,weapon);
            p.Hurt(90,bot,false,Cause.Shot,weapon,true);
            yield return new WaitForSecondsRealtime(.36f);
            yield return Shot("Impact");
            yield return new WaitForSecondsRealtime(1.1f);
            yield return Shot("Elimination");
        }
    }
    public sealed partial class SillageGame
    {
        internal string measurement;
        internal void CheckRoomView(bool show) => ShowDemoRoom(show);
        internal void CheckGrenadeView(bool show)
        {
            preparingThrow=show;
            AimGrenade(show,lens.ViewportPointToRay(new Vector2(.5f,.5f)));
        }
        internal void Face(float heading,float pitch)
        {
            yaw=heading;human.pitch=pitch;human.transform.rotation=Quaternion.Euler(0,heading,0);
        }
    }
}
