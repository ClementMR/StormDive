using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.InputSystem.XInput;

namespace Sillage.Tests
{
    public sealed class GamepadTests : InputTestFixture
    {
        [TestCase(false)]
        [TestCase(true)]
        public void CommandesXboxEtPlayStation(bool sony)
        {
            Gamepad pad=sony?(Gamepad)InputSystem.AddDevice<DualShockGamepad>():InputSystem.AddDevice<XInputController>();
            var actions=Object.Instantiate(AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/Sillage/Commandes.inputactions"));
            try {
                actions.devices=new InputDevice[]{pad};
                var movement=actions.FindActionMap("Pilotage",true);
                var menu=actions.FindActionMap("Menu",true);
                var fight=actions.FindActionMap("Combat",true);
                var build=actions.FindActionMap("Atelier",true);
                movement.Enable();menu.Enable();fight.Enable();
                void Check(UnityEngine.InputSystem.Controls.ButtonControl button,InputAction action) {
                    Press(button);
                    Assert.IsTrue(action.IsPressed(),action.name);
                    Release(button);
                    Assert.IsFalse(action.IsPressed(),action.name);
                }
                Set(pad.leftStick,Vector2.up);
                Assert.AreEqual(Vector2.up,SillageGame.PadMovement(pad));
                Set(pad.leftStick,Vector2.down);
                Assert.AreEqual(Vector2.down,SillageGame.PadMovement(pad));
                Set(pad.leftStick,Vector2.zero);
                Press(pad.dpad.up);
                Assert.AreEqual(Vector2.up,SillageGame.PadMovement(pad));
                Release(pad.dpad.up);
                Press(pad.dpad.down);
                Assert.AreEqual(Vector2.down,SillageGame.PadMovement(pad));
                Release(pad.dpad.down);
                Check(pad.buttonSouth,movement["Saut"]);
                Check(pad.buttonEast,movement["Bas"]);
                Check(pad.rightStickButton,movement["Construction"]);
                Check(pad.leftStickButton,movement["Sprint"]);
                Check(pad.leftShoulder,movement["Precedent"]);
                Check(pad.rightShoulder,movement["Suivant"]);
                Check(pad.dpad.left,movement["Outil"]);
                Check(pad.dpad.right,menu["Expressions"]);
                Check(pad.startButton,menu["Pause"]);
                menu["Carte"].ApplyBindingOverride(0,"<Keyboard>/semicolon");
                Check(pad.selectButton,menu["Carte"]);
                Check(pad.buttonNorth,menu["Sac"]);
                Check(pad.rightTrigger,fight["Feu"]);
                Check(pad.leftTrigger,fight["Viser"]);
                Check(pad.buttonWest,fight["Prendre"]);
                Check(pad.buttonWest,fight["Recharger"]);
                fight.Disable();build.Enable();
                Check(pad.rightTrigger,build["Poser"]);
                Check(pad.buttonWest,build["Pivoter"]);
                Check(pad.leftTrigger,build["Sortir"]);
            } finally {actions.Disable();Object.DestroyImmediate(actions);}
        }

        [Test]
        public void NavigationDirectionnelle()
        {
            var a=new Vector2(260,358);
            var b=new Vector2(260,440);
            var points=new List<Vector2>{a,b,new Vector2(330,33),new Vector2(455,33)};
            Assert.AreEqual(b,SillageGame.NextPadTarget(points,a,Vector2.up));
            Assert.AreEqual(a,SillageGame.NextPadTarget(points,b,Vector2.down));
            Assert.AreEqual(points[3],SillageGame.NextPadTarget(points,points[2],Vector2.right));
        }
    }
}
