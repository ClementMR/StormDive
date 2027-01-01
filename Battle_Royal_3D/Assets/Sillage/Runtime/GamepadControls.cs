using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;

namespace Sillage
{
    public sealed partial class SillageGame
    {
        bool usingPad, sonyPad, submitPad;
        Gamepad lastPad;
        readonly List<Vector2> padTargets=new();
        Vector2 focusPoint, previousDirection;
        float nextRepeat;
        int adjustSlider;
        bool sliderSelected;
        string PadKey(string xbox,string sony)=>sonyPad?sony:xbox;

        internal static Vector2 PadMovement(Gamepad pad)
        {
            var axes=pad.leftStick.ReadValue();
            float vertical=pad.dpad.y.ReadValue();
            if(Mathf.Abs(vertical)>.5f) axes.y=vertical;
            return Vector2.ClampMagnitude(axes,1);
        }

        void ResetPadMenu()
        {
            padTargets.Clear();
            focusPoint=Vector2.negativeInfinity;
            previousDirection=Vector2.zero;
            sliderSelected=submitPad=false;
            adjustSlider=0;
        }

        void PollGamepad()
        {
            Gamepad pad=Gamepad.current;
            if(pad!=lastPad) {
                lastPad=pad;
                usingPad=pad!=null;
                sonyPad=pad is DualShockGamepad || (pad!=null &&
                    (pad.displayName.Contains("DualSense") || pad.description.manufacturer?.Contains("Sony")==true));
                ResetPadMenu();
            }
            if(pad==null) {usingPad=false;return;}
            var left=pad.leftStick.ReadValue();
            var right=pad.rightStick.ReadValue();
            bool padActive=left.sqrMagnitude>.01f || right.sqrMagnitude>.01f || pad.dpad.IsPressed()
                || pad.leftTrigger.isPressed || pad.rightTrigger.isPressed || pad.leftShoulder.isPressed
                || pad.rightShoulder.isPressed || pad.startButton.wasPressedThisFrame
                || pad.selectButton.wasPressedThisFrame || pad.leftStickButton.wasPressedThisFrame
                || pad.rightStickButton.wasPressedThisFrame || pad.buttonSouth.wasPressedThisFrame
                || pad.buttonEast.wasPressedThisFrame || pad.buttonWest.wasPressedThisFrame
                || pad.buttonNorth.wasPressedThisFrame;
            if(Touchscreen.current?.primaryTouch.press.isPressed==true ||
               Keyboard.current?.anyKey.wasPressedThisFrame==true ||
               (Mouse.current!=null && (Mouse.current.leftButton.wasPressedThisFrame ||
                Mouse.current.delta.ReadValue().sqrMagnitude>4))) usingPad=false;
            else if(padActive) usingPad=true;
            submitPad=false;adjustSlider=0;
            if(!usingPad) return;
            aimLock=false;
            if(mode==ScreenMode.Play || keyboard!=null) return;
            if(mode==ScreenMode.Home || mode==ScreenMode.Locker || mode==ScreenMode.Arsenal)
                turn-=right.x*150*Time.unscaledDeltaTime;
            if(mode==ScreenMode.Network && !setupHost)
                scrollRooms.y=Mathf.Clamp(scrollRooms.y-right.y*500*Time.unscaledDeltaTime,0,
                    Mathf.Max(0,foundRooms.Count*70-365));
            if(padTargets.Count==0) return;
            if(!padTargets.Contains(focusPoint)) focusPoint=padTargets[0];
            var nav=pad.dpad.IsPressed()?pad.dpad.ReadValue():left;
            Vector2 dir=nav.sqrMagnitude<.25f?Vector2.zero:
                Mathf.Abs(nav.x)>Mathf.Abs(nav.y)?new Vector2(Mathf.Sign(nav.x),0):new Vector2(0,-Mathf.Sign(nav.y));
            if(dir!=Vector2.zero && (dir!=previousDirection || Time.unscaledTime>=nextRepeat)) {
                nextRepeat=Time.unscaledTime+(dir==previousDirection?.16f:.36f);
                if(sliderSelected && dir.x!=0) adjustSlider=(int)dir.x;
                else focusPoint=NextPadTarget(padTargets,focusPoint,dir);
            }
            previousDirection=dir;
            submitPad=pad.buttonSouth.wasPressedThisFrame;
        }

        // Les menus IMGUI ont des colonnes de largeurs différentes. Naviguer d'après
        // leurs positions réelles permet de réutiliser les zones de clic après redimensionnement.
        internal static Vector2 NextPadTarget(List<Vector2> points,Vector2 from,Vector2 direction)
        {
            float best=float.PositiveInfinity;
            Vector2 result=from;
            foreach(var point in points) {
                Vector2 delta=point-from;
                float along=Vector2.Dot(delta,direction);
                if(along<1) continue;
                float across=Mathf.Abs(delta.x*direction.y-delta.y*direction.x);
                float score=along+across*2+across*across/along;
                if(score<best) {best=score;result=point;}
            }
            return result;
        }

        void BeginPadMenu()
        {
            if(Event.current.type!=EventType.Repaint) return;
            padTargets.Clear();
            sliderSelected=false;
        }

        bool PadClick(Rect area,bool slider=false,bool primary=false)
        {
            if(automation || Gamepad.current==null || Event.current.type!=EventType.Repaint) return false;
            var center=GUIUtility.GUIToScreenPoint(area.center);
            if(primary) padTargets.Insert(0,center);
            else padTargets.Add(center);
            if(!usingPad || center!=focusPoint) return false;
            sliderSelected=slider;
            Box(area.x,area.y,area.width,3,Ice);
            Box(area.x,area.yMax-3,area.width,3,Ice);
            Box(area.x,area.y,3,area.height,Ice);
            Box(area.xMax-3,area.y,3,area.height,Ice);
            if(slider || !submitPad) return false;
            submitPad=false;
            return true;
        }

        void ControllerHelp()
        {
            string jump=PadKey("A","Croix"),low=PadKey("B","Rond"),use=PadKey("X","Carré"),bag=PadKey("Y","Triangle");
            Center($"L3   Sprint    •    {jump}   Saut / planeur    •    {low}   Glissade    •    {bag}   Sac",cx-439,513,878,17,Paper);
            Center($"{PadKey("LT / RT","L2 / R2")}   Viser / tirer    •    {use}   Prendre / recharger    •    {PadKey("LB / RB","L1 / R1")}   Équipement",cx-439,548,878,17,Paper);
            Center($"R3   Construire    •    ←   Piolet    •    →   Emotes    •    {PadKey("View","Create / Share")}   Carte",cx-439,583,878,17,Ice);
        }
    }
}
