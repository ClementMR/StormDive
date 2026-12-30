#if UNITY_INCLUDE_TESTS
using NUnit.Framework;

namespace Sillage.Tests
{
    public sealed class ArmoryTests
    {
        [Test]
        public void GrenadesRespectentLaLimiteEtConserventLeSurplus()
        {
            var table=UnityEngine.ScriptableObject.CreateInstance<LootTable>();
            try {
                var bag=new Bag();
                bag.Configure(table);
                foreach(int item in new[]{Items.Frag,Items.Impulse,Items.Smoke}) {
                    Assert.IsTrue(Items.Grenade(item));
                    table.Grenade(item).limit=2;
                    Assert.IsTrue(bag.Put(new Stack(item,1)).Empty);
                    var left=bag.Put(new Stack(item,3));
                    Assert.AreEqual(2,left.count);
                    Assert.AreEqual(item,left.item);
                    Assert.IsTrue(bag.Full(item));
                    Assert.AreEqual(2,bag.Remove(bag.Find(item)).count);
                }
            } finally { UnityEngine.Object.DestroyImmediate(table); }
        }

        [Test]
        public void MoletteBoucleIgnoreLesVidesEtRevientDeLOutil()
        {
            var bag=new Bag();
            Assert.AreEqual(-1,bag.NextSlot(1));
            bag.Put(new Stack(0,0));
            bag.Put(new Stack(Items.Heal,1));
            bag.Put(new Stack(2,7));
            bag.Swap(2,4);
            Assert.AreEqual(0,bag.NextSlot(1));
            Assert.AreEqual(1,bag.NextSlot(-1));
            bag.selected=0;
            Assert.AreEqual(4,bag.NextSlot(-1));
            Assert.AreEqual(4,bag.NextSlot(1,true));
            bag.tool=true;
            Assert.AreEqual(0,bag.NextSlot(1));
            Assert.AreEqual(0,bag.NextSlot(-1));
        }

        [Test]
        public void PermuterEtDeposerPreserventLesChargeursEtLaReserve()
        {
            var bag=new Bag { ammo=37 };
            bag.Put(new Stack(0,13));
            bag.Put(new Stack(0,6));
            bag.Put(new Stack(Items.Shield,2));
            bag.Swap(0,1);
            Assert.AreEqual(0,bag.selected);
            Assert.AreEqual(6,bag.slots[bag.selected].count);
            bag.Swap(0,4);
            Assert.AreEqual(4,bag.selected);
            var drop=bag.Remove(4);
            Assert.AreEqual(0,drop.item);
            Assert.AreEqual(6,drop.count);
            Assert.IsTrue(bag.Remove(4).Empty);
            Assert.AreEqual(13,bag.slots[bag.selected].count);
            Assert.AreEqual(37,bag.ammo);
            bag.Remove(1);
            Assert.AreEqual(Items.Shield,bag.Hand);
            Assert.AreEqual(2,bag.Remove(2).count);
            Assert.AreEqual(Items.Tool,bag.Hand);
            Assert.AreEqual(37,bag.ammo);
            bag.Put(drop);
            Assert.AreEqual(0,bag.Hand);
            Assert.AreEqual(6,bag.slots[bag.selected].count);
        }
    }
}
#endif
