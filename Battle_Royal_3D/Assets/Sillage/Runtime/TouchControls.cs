using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Sillage
{
    public sealed partial class SillageGame
    {
        static bool Mobile => Application.platform==RuntimePlatform.Android;
        readonly HashSet<string> touchDown=new(), touchHeld=new();
        readonly string[] fingers=new string[10];
        Vector2 stick,swipe,menuStart,menuPoint,menuDelta;
        bool tap,menuHeld,aimLock;
        int menuFinger=-1;
        TouchScreenKeyboard keyboard;
        string editing;

        bool Down(InputAction action)=>action.WasPressedThisFrame() || (Mobile && touchDown.Contains(action.name));
        bool Holding(InputAction action)=>action.IsPressed() || (Mobile && touchHeld.Contains(action.name));
        Vector2 ViewDelta()
        {
            var delta=Mobile?swipe:motion["Vue"].ReadValue<Vector2>();
            if(usingPad && Gamepad.current!=null)
                delta+=Gamepad.current.rightStick.ReadValue()*1440f*Mathf.Min(Time.unscaledDeltaTime,.1f);
            return delta*sensitivity;
        }

        internal static Vector2 TouchMovement(Vector2 offset)
        {
            // L'interface a son origine en haut à gauche. Le jeu avance vers +Z.
            return new Vector2(offset.x,-offset.y);
        }
        Vector2 MoveAxes()
        {
            if(usingPad && Gamepad.current!=null) return PadMovement(Gamepad.current);
            if(Mobile) return TouchMovement(stick);
            return Vector2.ClampMagnitude(new Vector2(
                motion["Droite"].ReadValue<float>()-motion["Gauche"].ReadValue<float>(),
                motion["Avant"].ReadValue<float>()-motion["Arriere"].ReadValue<float>()),1);
        }

        void ResetFingers()
        {
            System.Array.Clear(fingers,0,fingers.Length);
            touchDown.Clear();touchHeld.Clear();
            stick=swipe=Vector2.zero;
            aimLock=tap=menuHeld=false;
            menuFinger=-1;
            if(keyboard!=null) keyboard.active=false;
            keyboard=null;
        }

        void OnApplicationPause(bool paused)
        {
            if(!Mobile || !paused) return;
            ResetFingers();
            if(mode==ScreenMode.Play && !Online) SetMode(ScreenMode.Pause);
        }

        // Les coordonnées de jeu restent centrées sur la mire, même avec une encoche latérale.
        Vector2 HudLayout()
        {
            return FitHud(Screen.width,Screen.height,Mobile?Screen.safeArea:new Rect(0,0,Screen.width,Screen.height));
        }

        internal Vector2 FitHud(float screenWidth,float screenHeight,Rect safe)
        {
            float x=Mathf.Max(safe.xMin,screenWidth-safe.xMax);
            float y=Mathf.Max(safe.yMin,screenHeight-safe.yMax);
            float minWidth=mode==ScreenMode.Result?1180:mode==ScreenMode.Play?1160:1080;
            uiScale=Mathf.Min(Mathf.Max(1,screenWidth-2*x)/minWidth,Mathf.Max(1,screenHeight-2*y)/720f);
            width=(screenWidth-2*x)/uiScale;cx=width/2;
            verticalMargin=((screenHeight-2*y)/uiScale-720)*.5f;
            return new Vector2(x,y+verticalMargin*uiScale);
        }

        static readonly Vector2 Pad=new(162,461);
        void PollTouch()
        {
            touchDown.Clear();touchHeld.Clear();
            stick=swipe=menuDelta=Vector2.zero;
            tap=menuHeld=false;
            var screen=Touchscreen.current;
            if(screen==null || automation) return;
            Vector2 origin=HudLayout();
            bool play=mode==ScreenMode.Play;
            if(play && (human.Air || choice>=0 || !human.gun)) aimLock=false;
            for(int i=0;i<Mathf.Min(screen.touches.Count,fingers.Length);i++) {
                var t=screen.touches[i];
                bool start=t.press.wasPressedThisFrame;
                bool held=t.press.isPressed;
                if(!start && !held && !t.press.wasReleasedThisFrame) continue;
                var pos=t.position.ReadValue();
                pos.y=Screen.height-pos.y;
                var delta=t.delta.ReadValue()/uiScale;
                if(!play) {
                    if(start && menuFinger<0) {menuFinger=i;menuStart=pos;}
                    if(i!=menuFinger) continue;
                    menuPoint=pos;menuHeld=held;
                    menuDelta=new Vector2(delta.x,-delta.y);
                    if(!held) {
                        tap=t.phase.ReadValue()==UnityEngine.InputSystem.TouchPhase.Ended &&
                            Vector2.Distance(pos,menuStart)<22*uiScale;
                        menuFinger=-1;
                    }
                    continue;
                }
                var point=(pos-origin)/uiScale;
                if(start) {
                    string key=TouchLayout(false,point);
                    fingers[i]=key;
                    if(key=="Viser") {
                        if(preparingThrow) touchHeld.Add("Viser");
                        else aimLock=!aimLock;
                    }
                    if(key!=null) touchDown.Add(key);
                }
                string id=fingers[i];
                if(held && id!=null) {
                    if(id=="Stick") {
                        Vector2 d=(point-Pad)/96;
                        if(d.magnitude>.17f) stick=Vector2.ClampMagnitude(d,1);
                        if(d.magnitude>.84f) touchHeld.Add("Sprint");
                    } else if(id=="Vue" || id=="Feu") swipe+=delta;
                    if(id!="Viser") touchHeld.Add(id);
                }
                if(!held) fingers[i]=null;
            }
            if(aimLock) touchHeld.Add("Viser");
        }

        bool TouchClick(Rect area)
        {
            if(!tap || Event.current.type!=EventType.Repaint ||
               !area.Contains(GUIUtility.ScreenToGUIPoint(menuPoint)) ||
               !area.Contains(GUIUtility.ScreenToGUIPoint(menuStart))) return false;
            tap=false;
            return true;
        }

        string TouchField(string title,string id,string value,int limit,Rect rect)
        {
            if(PadClick(rect) || TouchClick(rect)) {
                editing=id;
                keyboard=TouchScreenKeyboard.Open(value,id=="port"?TouchScreenKeyboardType.NumberPad:
                    TouchScreenKeyboardType.Default,false,false,false,false,"",limit);
            }
            if(editing==id && keyboard!=null) {
                if(keyboard.status==TouchScreenKeyboard.Status.Done) value=keyboard.text;
                if(keyboard.status!=TouchScreenKeyboard.Status.Visible) keyboard=null;
            }
            bool active=editing==id && keyboard!=null;
            string text=active?keyboard.text:value;
            // En paysage, le clavier peut masquer même le premier champ du formulaire.
            if(active) {
                Box(cx-493,52,730,66,Night);
                Box(cx-493,52,4,66,Ice);
                Label(title,cx-474,52,195,17,Ice,TextAnchor.MiddleLeft,FontStyle.Bold,66);
                Label(text,cx-267,52,488,24,Paper,TextAnchor.MiddleLeft,FontStyle.Normal,66);
            }
            Label(text,rect.x+10,rect.y,rect.width-20,20,Paper,TextAnchor.MiddleLeft,FontStyle.Normal,rect.height);
            return value;
        }

        // Une seule définition des zones pour le dessin et la détection des doigts.
        internal string TouchLayout(bool draw,Vector2 point)
        {
            string hit=null;
            void Key(string id,string title,float x,float y,float w,float h,bool primary=false)
            {
                if(!draw) {
                    if(new Rect(x,y,w,h).Contains(point)) hit=id;
                    return;
                }
                bool active=touchHeld.Contains(id);
                Color tint=active?Ice:primary?Gold:Ink;
                Box(x,y,w,h,tint);
                if(!active && !primary) Box(x,y+h-3,w,3,Ice);
                Label(title,x+6,y,w-12,20,active||primary?Night:Paper,TextAnchor.MiddleCenter,FontStyle.Bold,h);
            }

            Key("Pause","II",24,78,82,66);
            if(!draw && new Rect(width-203,12,190,235).Contains(point)) hit="Carte";
            if(!human.onboard) {
                if(draw) {
                    Box(Pad.x-104,Pad.y-104,208,208,stick.magnitude>.84f?Gold:Paper,ring);
                    var nub=Pad+stick*78;
                    Box(nub.x-38,nub.y-38,76,76,Ink);
                    Box(nub.x-34,nub.y-34,68,68,Ice,ring);
                    Center(stick.magnitude>.84f?"SPRINT":"BOUGER",Pad.x-82,302,164,18,Paper);
                } else if(Vector2.Distance(Pad,point)<154) hit="Stick";
            }
            if(human.Air) {
                if(human.onboard || human.diving || human.CanFold)
                    Key("Saut",human.onboard?"SAUTER":human.diving?"PLANEUR":"PLONGER",width-238,467,208,100,true);
            } else {
                Key("Sac","SAC",118,78,96,66);
                Key("Expressions","EMOTES",226,78,118,66);
                Key("Saut",human.Ground?"SAUT":"PLANEUR",width-158,506,136,82);
                Key("Bas","BAS",width-158,600,136,82);
                if(rules.construction) {
                    Key("Mur","MUR",24,160,94,64);
                    Key("Sol","SOL",128,160,94,64);
                    Key("Rampe","RAMPE",232,160,112,64);
                }
                if(choice>=0) {
                    Key("Poser","POSER",width-166,380,144,110,true);
                    Key("Pivoter","PIVOTER",width-166,288,144,76);
                    Key("Sortir","SORTIR",width-304,400,126,82);
                } else {
                    Key("Feu",human.gun?"TIR":human.bag.tool?"FRAPPER":"UTILISER",width-166,380,144,110,true);
                    if(human.gun || preparingThrow)
                        Key("Viser",preparingThrow?"ANNULER":"VISER",width-166,288,144,76);
                    if(human.gun) Key("Recharger","RECHARGER",width-314,400,136,82);
                    if(nearby && !preparingThrow && human.action<=0) Key("Prendre","INTERAGIR",cx-108,531,216,68,true);
                }
                if(!draw && point.y>=606 && point.y<=708) {
                    int slot=Mathf.FloorToInt((point.x-cx+222)/74);
                    if(slot>=0 && slot<6) hit=slot==0?"Outil":numbers[slot-1];
                }
            }
            return hit??"Vue";
        }
    }
}
