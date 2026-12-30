#if UNITY_INCLUDE_TESTS
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Sillage.Tests
{
    public sealed class RulesTests : InputTestFixture
    {
        [Test]
        public void InventairePleinEmpileEtProposeUnEchange()
        {
            var bag = new Bag();
            Assert.AreEqual(5, bag.slots.Length);
            Assert.AreEqual(Items.Empty, bag.Hand);
            Assert.AreEqual(3 * Construction.Cost, bag.materials);
            bag.Put(new Stack(0, 17));
            bag.Put(new Stack(1, 4));
            bag.Put(new Stack(2, 6));
            bag.Put(new Stack(Items.Heal, 1));
            bag.Put(new Stack(Items.Shield, 1));
            Assert.AreEqual(-1, bag.Find(Items.Empty));
            Assert.AreEqual(2, bag.Hand);

            foreach (int id in new[] { Items.Heal, Items.Shield, Items.Wood, Items.Ammo })
            {
                Assert.IsFalse(bag.SwapRequired(id));
                Assert.IsTrue(bag.Put(new Stack(id, 3)).Empty);
            }
            Assert.AreEqual(4, bag.slots[bag.Find(Items.Heal)].count);
            Assert.AreEqual(4, bag.slots[bag.Find(Items.Shield)].count);
            Assert.AreEqual(3, bag.ammo);
            Assert.AreEqual(33, bag.materials);
            Assert.IsFalse(bag.SwapRequired(Items.Crate));
            Assert.IsTrue(bag.SwapRequired(0));
            Stack released = bag.Put(new Stack(0, 11));
            Assert.AreEqual(2, released.item);
            Assert.AreEqual(6, released.count);
            Assert.AreEqual(11, bag.slots[bag.selected].count);
            Assert.AreEqual(17, bag.slots[0].count, "Les deux chargeurs restent indépendants");
        }

        [Test]
        public void LesCerclesRestentEmboitesEtSeReferment()
        {
            var rules = ScriptableObject.CreateInstance<MatchRules>();
            try
            {
                Assert.AreEqual(4, rules.phases.Length);
                Vector3 Walkable(Vector3 p) => new Vector3(p.x, 6, p.z);
                for (int seed = 0; seed < 24; seed++)
                {
                    var storm = new Storm(rules, seed, Walkable);
                    var same = new Storm(rules, seed, Walkable);
                    float lastDamage = 0;
                    foreach (var phase in rules.phases)
                    {
                        Vector3 start = storm.center, end = storm.target;
                        float radius = storm.radius;
                        Assert.AreEqual(same.target, end);
                        Assert.AreEqual(6f, end.y);
                        Assert.LessOrEqual(Storm.Distance(start, end) + storm.next, radius + .001f);
                        Assert.LessOrEqual(Storm.Distance(Vector3.zero, end), 145);
                        Assert.Greater(storm.damage, lastDamage);
                        lastDamage = storm.damage;
                        Assert.IsFalse(storm.moving);
                        Assert.IsFalse(storm.Outside(start + Vector3.up * 200), "L'altitude ne compte pas");
                        Assert.IsTrue(storm.Tick(phase.wait));
                        Assert.IsTrue(storm.moving);
                        Assert.AreEqual(start, storm.center);
                        Assert.IsFalse(storm.Tick(phase.duration / 2));
                        Assert.AreEqual((radius + phase.radius) / 2, storm.radius, .001f);
                        Assert.IsTrue(storm.Tick(phase.duration / 2));
                        Assert.Less(Vector3.Distance(end, storm.center), .001f);
                        Assert.AreEqual(phase.radius, storm.radius, .001f);
                        same.Tick(phase.wait);
                        same.Tick(phase.duration);
                    }
                    storm.Tick(rules.closure);
                    Assert.AreEqual(0, storm.radius);
                    Assert.IsTrue(storm.Outside(storm.center), "Aucun refuge permanent au centre");
                }
            }
            finally { Object.DestroyImmediate(rules); }
        }

        [Test]
        public void ClavierVirtuelTouchesPhysiquesSansMajuscule()
        {
            var source = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/Sillage/Commandes.inputactions");
            Assert.IsNotNull(source);
            var actions = Object.Instantiate(source);
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                actions.devices = new InputDevice[] { keyboard };
                var motion = actions.FindActionMap("Pilotage", true);
                motion.Enable();
                void Press(Key key, string name)
                {
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState(key)); InputSystem.Update();
                    Assert.IsFalse(keyboard.shiftKey.isPressed);
                    foreach (var action in motion.actions)
                        Assert.AreEqual(action.name == name, action.IsPressed(), $"{key} / {action.name}");
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState()); InputSystem.Update();
                }
                // Input System désigne les positions selon le clavier US.
                // En AZERTY ces touches portent Z, Q, S, D et A.
                Press(Key.W, "Avant");
                Press(Key.A, "Gauche");
                Press(Key.S, "Arriere");
                Press(Key.D, "Droite");
                Press(Key.Q, "Mur");
                Press(Key.X, "Sol");
                Press(Key.C, "Rampe");
                for (int i = 0; i < 5; i++)
                    Press((Key)((int)Key.Digit1 + i), "Case" + (i + 1));
                Assert.AreEqual("<Mouse>/leftButton", actions["Combat/Feu"].bindings[0].path);
                Assert.AreEqual("<Mouse>/leftButton", actions["Atelier/Poser"].bindings[0].path);
                Assert.AreEqual("<Keyboard>/escape", actions["Menu/Pause"].bindings[0].path);
            }
            finally
            {
                actions.Disable();
                InputSystem.RemoveDevice(keyboard);
                Object.DestroyImmediate(actions);
            }
        }
    }
}
#endif

