using UnityEngine;
using UnityEngine.InputSystem;
namespace Sillage
{
    public sealed partial class SillageGame
    {
        InputActionAsset input;
        InputActionMap motion,combat,work,menus;
        float sensitivity,volume,yaw,distance,lift;
        bool qwerty;
        int graphics;
        static readonly string[] numbers={"Case1","Case2","Case3","Case4","Case5"};
        void InitInput()
        {
            ProfileMigration.Import();
            reducedMotion=ProfileMigration.Int("stormdive.reduce",0)==1;
            hudScale=Mathf.Clamp(ProfileMigration.Number("stormdive.hud",1),.85f,1.2f);
            input=Instantiate(controls);
            motion=input.FindActionMap("Pilotage",true);
            combat=input.FindActionMap("Combat",true);
            work=input.FindActionMap("Atelier",true);
            menus=input.FindActionMap("Menu",true);
            sensitivity=ProfileMigration.Number("sillage.sens",.125f);
            volume=AudioListener.volume=ProfileMigration.Number("sillage.sound",.72f);
            qwerty=ProfileMigration.Int("sillage.layout",0)!=0;
            graphics=ProfileMigration.Int("sillage.graphics",1);
            QualitySettings.SetQualityLevel(graphics);
            SetLayout();
            if(Keyboard.current!=null)
                Debug.Log($"Profil clavier {Keyboard.current.keyboardLayout}, {Keyboard.current.enabled}, saut {motion["Saut"].controls.Count}, interface {menus["Pause"].controls.Count}");
        }
        void ApplySettings()
        {
            PlayerPrefs.SetInt("stormdive.reduce",reducedMotion?1:0);
            PlayerPrefs.SetFloat("stormdive.hud",hudScale);
            PlayerPrefs.SetFloat("sillage.sens",sensitivity);
            PlayerPrefs.SetFloat("sillage.sound",volume);
            PlayerPrefs.SetInt("sillage.layout",qwerty?1:0);
            PlayerPrefs.SetInt("sillage.graphics",graphics);
            PlayerPrefs.Save();
            QualitySettings.SetQualityLevel(graphics);
            SetLayout();
        }
        void SetLayout()
        {
            // Les touches de déplacement et de construction partagent les mêmes positions physiques.
            // La lettre M est à droite de L sur un clavier français.
            var map=menus["Carte"];
            if(qwerty) map.RemoveBindingOverride(0);
            else map.ApplyBindingOverride("<Keyboard>/semicolon");
        }
        void ConfigureMaps()
        {
            menus.Enable();
            bool play=mode==ScreenMode.Play;
            if(play) motion.Enable(); else motion.Disable();
            if(play && choice<0) combat.Enable(); else combat.Disable();
            if(play && choice>=0) work.Enable(); else work.Disable();
        }
        void MenuKeys()
        {
            if(menus["Pause"].WasPressedThisFrame()) {
                if(mode==ScreenMode.Network){LeaveRoom();return;}
                if(mode==ScreenMode.Settings) {ApplySettings();SetMode(back);}
                else if(mode==ScreenMode.Locker || mode==ScreenMode.Arsenal) EnterSalon(ScreenMode.Home);
                else if(mode==ScreenMode.Map || mode==ScreenMode.Pause ||
                        mode==ScreenMode.Inventory || mode==ScreenMode.Gestures || mode==ScreenMode.Turbine) SetMode(ScreenMode.Play);
                else if(mode==ScreenMode.Play) SetMode(ScreenMode.Pause);
            } else if(menus["Sac"].WasPressedThisFrame()) {
                if(mode==ScreenMode.Inventory) SetMode(ScreenMode.Play);
                else if(mode==ScreenMode.Play && !human.Air) { EndGesture(); OpenBag(); }
            } else if(menus["Expressions"].WasPressedThisFrame()) {
                if(mode==ScreenMode.Gestures) SetMode(ScreenMode.Play);
                else if(mode==ScreenMode.Play && human.Ground && !human.sliding) SetMode(ScreenMode.Gestures);
            } else if(menus["Emote"].WasPressedThisFrame()) {
                if(mode==ScreenMode.Home) mannequin.Gesture(emote);
                else if(mode==ScreenMode.Play) {
                    if(human.visual.Performing) EndGesture(); else PlayGesture(emote);
                }
            } else if(menus["Carte"].WasPressedThisFrame()) {
                if(mode==ScreenMode.Map) SetMode(ScreenMode.Play);
                else if(mode==ScreenMode.Play) SetMode(ScreenMode.Map);
            }
        }
        void Choose(int kind)
        {
            if(preparingThrow)CancelThrow();
            if(Replica && human.action>0)Send(Order.Cancel);
            choice=kind;
            human.action=0; human.aiming=false;
            ConfigureMaps();
            if(choice<0) builds.Preview(-1,lens,human.transform,0);
        }
        void Control()
        {
            Pilot p=human;
            var bag=p.bag;
            bool accept=Time.unscaledTime>=ignoreInput;
            Vector2 mouse=accept?motion["Vue"].ReadValue<Vector2>()*sensitivity:Vector2.zero;
            if(p.aiming) mouse*=.56f;
            yaw+=mouse.x;
            p.pitch=Mathf.Clamp(p.pitch-mouse.y,-68,81);
            p.transform.rotation=Quaternion.Euler(0,yaw,0);
            bool jump=motion["Saut"].WasPressedThisFrame();
            if(p.onboard) {if(jump) p.JumpShip();return;}
            float Read(string id)=>motion[id].ReadValue<float>();
            Vector3 local=new(Read("Droite")-Read("Gauche"),0,Read("Avant")-Read("Arriere"));
            Vector3 direction=p.transform.rotation*local.normalized;
            // Espace pendant un saut depuis un toit déploie aussi le planeur.
            if(jump && !p.Air && !p.Ground && p.ToggleGlider()) jump=false;
            if(p.Air) {
                if(preparingThrow)CancelThrow();
                if(choice>=0) Choose(-1);
                if(jump) p.ToggleGlider();
                p.aiming=false; p.Fly(direction); nearby=null;
                return;
            }
            if(p.visual.Performing && (direction.sqrMagnitude>0 || jump || !p.Ground ||
                motion["Bas"].IsPressed() || motion["Mur"].IsPressed() || motion["Sol"].IsPressed() ||
                motion["Rampe"].IsPressed() || (accept && (combat["Feu"].IsPressed() || combat["Viser"].IsPressed()
                || combat["Prendre"].IsPressed() || combat["Recharger"].IsPressed())))) EndGesture();
            p.TickAction();
            bool sprint=motion["Sprint"].IsPressed() && !p.aiming;
            p.Walk(direction*(sprint?8.7f:p.aiming?3.5f:5.7f),jump,motion["Bas"].IsPressed(),
                sprint&&motion["Bas"].WasPressedThisFrame());
            if(!p.alive || !accept) return;
            SelectLoadout(Read("Molette"));
            if(rules.construction) {
                if(motion["Mur"].WasPressedThisFrame()) Choose(0);
                if(motion["Sol"].WasPressedThisFrame()) Choose(1);
                if(motion["Rampe"].WasPressedThisFrame()) Choose(2);
            }
            if(choice>=0) {
                nearby=null;
                if(work["Sortir"].WasPressedThisFrame()) { Choose(-1);return; }
                if(work["Pivoter"].WasPressedThisFrame()) builds.Rotate();
                builds.Preview(choice,lens,p.transform,bag.materials);
                if(work["Poser"].WasPressedThisFrame() && builds.Place(ref bag.materials))
                    fx.Play(Cue.Build,builds.Position);
                return;
            }
            FindNearby(p);
            if(nearby && combat["Prendre"].WasPressedThisFrame()) {CollectNearby();return;}
            p.aiming=p.gun && combat["Viser"].IsPressed() && !p.sliding;
            UseLoadout();
        }
        void FindNearby(Pilot p)
        {
            nearby=null;
            float best=99;
            foreach(var d in drops) {
                if(!CanTake(p,d)) continue;
                var to=d.pos+Vector3.up*.4f-p.Eye;
                float score=to.magnitude-Vector3.Dot(lens.transform.forward,to.normalized)*3;
                if(score<best) {best=score;nearby=d;}
            }
        }
        void Follow()
        {
            var p=human;
            float dt=Time.unscaledDeltaTime;
            var rot=Quaternion.Euler(p.pitch,yaw,0);
            bool air=p.Air;
            float wanted=air?p.onboard?13:p.diving?5.4f:7.6f:p.visual.Performing?4.7f:p.aiming?1.66f:3.34f;
            float fov=p.aiming?(p.gun&&p.gun.model==2?32:48):p.diving?82:air?74:65;
            lens.fieldOfView=Mathf.Lerp(lens.fieldOfView,fov,1-Mathf.Exp(-13*dt));
            lift=Mathf.Lerp(lift,air?1.1f:p.crouch?-.57f:0,1-Mathf.Exp(-14*dt));
            Vector3 pivot=p.pos+Vector3.up*(1.55f+lift-p.land*.13f);
            Vector3 offset=rot*new Vector3(air?0:p.aiming?.61f:.72f,air?.55f:.18f,-wanted);
            float max=offset.magnitude;
            if(Physics.SphereCast(pivot,.18f,offset.normalized,out var wall,max,513))
                max=Mathf.Max(.08f,wall.distance-.06f);
            distance=Mathf.Min(max,Mathf.Lerp(distance,max,1-Mathf.Exp(-12*dt)));
            lens.transform.SetPositionAndRotation(pivot+offset.normalized*distance,rot);
            p.visual.gameObject.SetActive(!p.onboard && distance>.75f);
        }
    }
}
