using UnityEngine;
namespace Sillage
{
    [CreateAssetMenu(menuName="Sillage/Butin")]
    public sealed class LootTable : ScriptableObject
    {
        [Tooltip("Indices dans la liste des armes, avec répétitions pour pondérer.")]
        public int[] guns = {0,0,1,1,2};
        public int rounds = 24, materials = 20;
        public float heal = 40, charge = 50;
        public float bandageSeconds = 2.8f, shieldSeconds = 2;
        public int Roll(int count) => Mathf.Clamp(guns[Random.Range(0,guns.Length)],0,count-1);

        [System.Serializable]
        public sealed class Projectile
        {
            [Range(1,10)] public int limit;
            [Range(0,1)] public float chance;
            [Range(5,36)] public float speed;
            [Range(.2f,4)] public float fuse;
            [Range(1,14)] public float radius;
            [Min(0),Tooltip("Dégâts de fragmentation ou vitesse d’impulsion (m/s).")]
            public float power;
            [Range(.3f,25)] public float duration;
            public Projectile(int limit,float chance,float speed,float fuse,float radius,float power,float duration)
            {
                this.limit=limit; this.chance=chance; this.speed=speed; this.fuse=fuse;
                this.radius=radius; this.power=power; this.duration=duration;
            }
        }
        [Header("Grenades")]
        public Projectile fragmentation=new(3,.19f,20,2.1f,7,125,.52f);
        public Projectile smoke=new(2,.14f,18,1.3f,5.4f,0,10);
        public Projectile impulse=new(3,.16f,17,.46f,6.5f,17,.58f);
        public Projectile Grenade(int item) => item switch {
            Items.Frag=>fragmentation, Items.Smoke=>smoke, Items.Impulse=>impulse, _=>null
        };
        public Stack RollGrenade(bool chest)
        {
            float total=fragmentation.chance+smoke.chance+impulse.chance;
            float value=Random.value*Mathf.Max(chest?.55f:1,total);
            for(int id=Items.Frag;id>=Items.Impulse;id--) {
                Projectile settings=Grenade(id);
                value-=settings.chance;
                if(value<0) return new Stack(id,Mathf.Min(settings.limit,chest?2:1));
            }
            return new Stack(Items.Empty,0);
        }
    }

    public static class Items
    {
        // Positive IDs refer to the weapon catalogue. Tools never occupy a slot.
        public const int Empty=-1, Heal=-2, Shield=-3, Tool=-4, Crate=-5, Ammo=-6, Wood=-7;
        public const int Frag=-8, Smoke=-9, Impulse=-10;
        public static bool Grenade(int id) => id<=Frag && id>=Impulse;
        public static string Name(int id,Weapon[] weapons) => id switch {
            Empty=>"Vide", Heal=>"Soins", Shield=>"Bouclier", Tool=>"Piolet",
            Crate=>"Caisse", Ammo=>"Munitions", Wood=>"Bois", Frag=>"Frag", Smoke=>"Fumigène", Impulse=>"Impulsion",
            _=>weapons[id].title
        };
        public static int Model(int id, Weapon[] weapons) => id switch {
            Empty=>-1, Heal=>3, Shield=>4, Tool=>5, Crate=>6, Ammo=>7, Wood=>8,
            Frag=>9, Smoke=>10, Impulse=>11, _=>weapons[id].model
        };
    }

    [System.Serializable]
    public struct Stack
    {
        public int item, count;
        public Stack(int id,int qty) {item=id; count=qty;}
        public bool Empty => item==Items.Empty;
    }

    public sealed class Bag
    {
        public readonly Stack[] slots = new Stack[5];
        public int selected, ammo, materials=30;
        public bool tool;
        LootTable table;
        public void Configure(LootTable loot) => table=loot;
        int Limit(int item) => table ? table.Grenade(item).limit : item==Items.Smoke?2:3;
        public bool Full(int item)
        {
            if(!Items.Grenade(item)) return false;
            int slot=Find(item);
            return slot>=0 && slots[slot].count>=Limit(item);
        }
        public int Hand => tool ? Items.Tool : slots[selected].item;
        public Bag()
        {
            for(int i=0;i<5;i++) slots[i]=new Stack(Items.Empty,0);
        }
        public int Find(int item) => System.Array.FindIndex(slots,s=>s.item==item);

        // The tool remembers the last slot. Scrolling returns to that item first.
        public int NextSlot(int direction, bool loadedOnly=false)
        {
            int step=direction<0?-1:1;
            int index=selected;
            if(tool) index-=step;
            for(int n=0;n<slots.Length;n++) {
                index=(index+step+slots.Length)%slots.Length;
                Stack value=slots[index];
                if(value.Empty || (loadedOnly && (value.item<0 || value.count<=0))) continue;
                return index;
            }
            return -1;
        }

        // Keep the same item in hand even when a loaded weapon changes slots.
        public void Swap(int first,int second)
        {
            (slots[first],slots[second])=(slots[second],slots[first]);
            if(selected==first) selected=second;
            else if(selected==second) selected=first;
        }

        public Stack Remove(int slot)
        {
            Stack item=slots[slot];
            if(item.Empty) return item;
            slots[slot]=new Stack(Items.Empty,0);
            if(selected==slot) {
                int next=NextSlot(1,true);
                if(next<0) next=NextSlot(1);
                if(next<0) tool=true;
                else selected=next;
            }
            return item;
        }

        public bool SwapRequired(int id) => id!=Items.Ammo && id!=Items.Wood && id!=Items.Crate &&
            Find(Items.Empty)<0 && (id>=0 || Find(id)<0);
        public Stack Put(Stack value)
        {
            var previous=new Stack(Items.Empty,0);
            if(value.item==Items.Ammo) ammo+=value.count;
            else if(value.item==Items.Wood) materials+=value.count;
            else {
                int slot=value.item<0?Find(value.item):-1;
                if(Items.Grenade(value.item)) {
                    int space=Limit(value.item)-(slot<0?0:slots[slot].count);
                    if(space<=0) return value;
                    if(value.count>space) {
                        // A swap already returns the displaced object. Never destroy excess items.
                        if(slot<0 && Find(Items.Empty)<0) return value;
                        previous=new Stack(value.item,value.count-space);
                        value.count=space;
                    }
                }
                if(slot>=0) slots[slot].count+=value.count;
                else {
                    slot=Find(Items.Empty);
                    if(slot<0) slot=selected;
                    bool select=value.item>=0 || Hand==Items.Empty || !slots[slot].Empty;
                    if(!slots[slot].Empty) previous=slots[slot];
                    slots[slot]=value;
                    if (select) {selected=slot; tool=false;}
                }
            }
            return previous;
        }
    }
}
