using UnityEngine;

namespace Sillage
{
    public sealed partial class SillageGame
    {
        int inspected;
        bool movingItem, releaseTrigger;
        Drop exchange;
        string PickupKey=>usingPad?PadKey("X   ","Carré   "):Mobile?"":"E   ";

        void SelectLoadout(float wheel)
        {
            if(rules.construction && Down(motion["Construction"])) {
                Choose(choice<0?0:-1);
                return;
            }
            int step=Down(motion["Suivant"])?1:Down(motion["Precedent"])?-1:0;
            if(step!=0) {
                if(choice>=0) {Choose((choice+step+3)%3);return;}
                wheel=-step;
            }
            var bag=human.bag;
            int slot=-2;
            if(Mathf.Abs(wheel)>.01f) {
                slot=bag.NextSlot(wheel>0?-1:1);
                if(slot<0) return;
            }
            for(int i=0;i<numbers.Length;i++)
                if(Down(motion[numbers[i]])) slot=i;
            if(Down(motion["Outil"])) slot=-1;
            if(slot==-2) return;
            if(slot>=0 && bag.slots[slot].Empty) Notify("Case "+(slot+1)+" vide");
            if(choice>=0) Choose(-1);
            if(slot==(bag.tool?-1:bag.selected)) return;
            CancelThrow();
            if(Replica){Send(Order.Select,slot);return;}
            human.Select(slot);
            human.Pose();
        }

        void UseLoadout()
        {
            var p=human;
            var bag=p.bag;
            var fire=combat["Feu"];
            if(Items.Grenade(bag.Hand)){HandleGrenade();return;}
            if(preparingThrow)CancelThrow();
            if(!Holding(fire)) releaseTrigger=false;
            if(Down(combat["Recharger"]) && p.gun) {
                if(p.rounds==p.gun.capacity) Notify("Chargeur plein");
                else if(bag.ammo==0) Notify("Réserve vide");
                else p.Use();
                return;
            }
            bool click=Down(fire);
            bool repeat=Holding(fire) && (bag.tool || (p.gun && p.gun.automatic));
            if(releaseTrigger || (!click && (!repeat || p.action>0))) return;
            if(!p.gun && !bag.tool) {
                if(bag.Hand==Items.Empty) Notify(PickupKey+"Ramasser une arme");
                else if(bag.Hand==Items.Heal && p.hp>=100) Notify("Santé au maximum");
                else if(bag.Hand==Items.Shield && p.shield>=100) Notify("Bouclier au maximum");
                else p.Use();
                return;
            }
            if(p.gun && p.rounds==0) {
                if(bag.ammo>0) { p.Use(); return; }
                // Never fire the replacement weapon on the previous trigger pull.
                releaseTrigger=true;
                int next=bag.NextSlot(1,true);
                if(next<0) Notify("Plus de munitions");
                else {
                    p.Select(next);
                    Notify("À sec   •   "+p.gun.title+" en main");
                }
                return;
            }
            if(p.Fire(lens.ViewportPointToRay(new Vector2(.5f,.5f))) && p.gun)
                p.pitch=Mathf.Max(-68,p.pitch-p.gun.kick*(p.aiming?.65f:1));
        }

        void CollectNearby()
        {
            var item=nearby;
            if(!item || !CanTake(human,item)) return;
            if(item.Turbine){OpenTurbine(item);return;}
            if(human.bag.SwapRequired(item.stack.item)) {
                OpenBag();
                exchange=item;
                return;
            }
            CancelThrow();
            if(Replica)Send(Order.Take,item.netId,-1);
            else Take(human,item);
        }

        string Quantity(Stack value)
        {
            if(value.item>=0) return value.count+" / "+rules.weapons[value.item].capacity;
            return value.Empty?"":"× "+value.count;
        }

        void LootPrompt()
        {
            if(!nearby) return;
            Stack item=nearby.stack;
            bool full=human.bag.SwapRequired(item.item);
            bool weapon=item.item>=0;
            float x=cx-214;
            if(nearby.Turbine) {
                Box(x,420,428,65,Ink);
                Box(x,420,4,65,Gold);
                Center(PickupKey+"CHOISIR     /     CAISSE À TURBINE",x,428,428,16,Gold);
                Center("L’ouverture déclenche un courant bruyant",x,455,428,14,Paper);
                return;
            }
            Box(x,420,428,weapon?65:41,Ink);
            Box(x,420,4,weapon?65:41,full?Gold:Ice);
            string action=item.item==Items.Crate?"OUVRIR":full?"ÉCHANGER…":"PRENDRE";
            Center(PickupKey+action+"     /     "+Items.Name(item.item,rules.weapons)+"   "+Quantity(item),
                x,428,428,16,Paper);
            if(weapon) {
                var w=rules.weapons[item.item];
                Center(FireMode(w)+"     •     "+Damage(w)+" dégâts     •     "+w.range+" m",x,455,428,14,Ice);
            }
        }

        public void OpenBag()
        {
            if(mode!=ScreenMode.Play || !human || !human.alive || human.Air) return;
            if(choice>=0) Choose(-1);
            inspected=human.bag.selected;
            movingItem=false;
            exchange=null;
            human.aiming=false;
            SetMode(ScreenMode.Inventory);
        }

        void LeaveOnGround(int slot)
        {
            if(Replica)Send(Order.Drop,slot);
            else DropAtFeet(human,slot);
            inspected=human.bag.selected;
            movingItem=false;nearby=null;
        }
        void DropAtFeet(Pilot actor,int slot)
        {
            var bag=actor.bag;
            if(!actor.Ground || bag.slots[slot].Empty) return;
            Vector3 spot=actor.pos;
            Vector3 above=spot+actor.transform.forward*1.1f+Vector3.up*.6f;
            if(!Physics.Linecast(actor.Eye,above,513) &&
                Physics.Raycast(above,Vector3.down,out var hit,1.3f,513) && hit.normal.y>.65f)
                spot=hit.point;
            if(slot==bag.selected) actor.action=0;
            SpawnDrop(spot,bag.Remove(slot));
        }

        static string FireMode(Weapon w) => w.automatic?"Automatique":"Coup par coup";
        static string Damage(Weapon w) => w.pellets>1?w.pellets+" × "+w.damage:w.damage.ToString("0.#");

        // The small silhouettes use the same three model IDs as the pilot's weapon.
        void ItemIcon(int id,float x,float y,Color color)
        {
            if(Items.Grenade(id)){GrenadeIcon(id,x,y,color);return;}
            if(id==Items.Empty) { Box(x-10,y,20,2,color); return; }
            if(id==Items.Heal) {
                Box(x-15,y-4,30,8,color); Box(x-4,y-15,8,30,color); return;
            }
            if(id==Items.Shield) {
                Box(x-6,y-16,12,4,color); Box(x-11,y-10,22,6,color); Box(x-11,y-2,22,14,color); return;
            }
            if(id<0) return;
            int model=rules.weapons[id].model;
            float length=model==2?63:model==1?47:54;
            Box(x-length,y-5,25,11,color);
            Box(x-length,y+5,10,5,color);
            Box(x-length+18,y-5,length-22,6,color);
            Box(x-18,y-8,43,12,color);
            Box(x+21,y-6,length-21,4,color);
            Stroke(new Vector2(x-11,y+2),new Vector2(x-16,y+14),color,6);
            if(model==0) {
                Stroke(new Vector2(x+5,y+3),new Vector2(x+10,y+17),color,8);
                Box(x+27,y-2,13,4,color); Box(x-9,y-12,11,4,color);
            } else if(model==1) {
                Box(x+26,y,19,4,color); Box(x+6,y+3,23,5,color);
            } else {
                Box(x-10,y-17,28,5,color); Box(x-3,y-13,11,6,color);
                Box(x+13,y-19,9,9,color); Box(x+56,y-7,10,6,color);
            }
        }

        void ItemDetails(Stack item,float x,float y,string heading,Color accent)
        {
            Label(heading,x,y,282,13,accent);
            Label(Items.Name(item.item,rules.weapons),x,y+20,282,24,Paper);
            float line=y+68;
            void Row(string key,string value)
            {
                Label(key,x,line,145,15,Dim,TextAnchor.MiddleLeft,FontStyle.Normal);
                Label(value,x+132,line,150,15,Paper,TextAnchor.MiddleRight);
                line+=26;
            }
            if(item.item>=0) {
                var w=rules.weapons[item.item];
                Row("Tir",FireMode(w));
                Row("Dégâts",Damage(w));
                Row("Cadence",Mathf.RoundToInt(60/Mathf.Max(.01f,w.interval))+" tirs/min");
                Row("Portée",w.range.ToString("0.#")+" m");
                Row("Dispersion",w.spread.ToString("0.##")+"°");
                Row("Chargeur",Quantity(item));
                Row("Rechargement",w.reload.ToString("0.##")+" s");
            } else if(Items.Grenade(item.item)) {
                var spec=rules.loot.Grenade(item.item);
                Row("Quantité",item.count+" / "+spec.limit);
                Row("Délai",spec.fuse.ToString("0.##")+" s");
                Row("Rayon",spec.radius.ToString("0.#")+" m");
                if(item.item==Items.Smoke)Row("Fumée",spec.duration+" s");
                else if(item.item==Items.Frag)Row("Dégâts max.",spec.power.ToString("0"));
                else Row("Impulsion",spec.power+" m/s");
                Row("Viser","Maintenir clic G");
                Row("Lancer","Relâcher");
                Row("Annuler","Clic droit");
            } else if(!item.Empty) {
                bool heal=item.item==Items.Heal;
                var table=rules.loot;
                Row("Quantité",Quantity(item));
                Row(heal?"Santé":"Bouclier","+"+(heal?table.heal:table.charge));
                Row("Utilisation",(heal?table.bandageSeconds:table.shieldSeconds)+" s");
                Row("Commande","Clic gauche");
            } else {
                Label(PickupKey+"Ramasser un objet à proximité",x,line,282,15,Dim);
            }
        }

        void InventoryPanel()
        {
            var bag=human.bag;
            float left=cx-472;
            bool trading=exchange && exchange.gameObject.activeSelf && CanTake(human,exchange);
            Box(left-28,55,1000,610,Night);
            Box(left-28,55,1000,4,trading?Gold:Ice);
            Label(trading?"ÉCHANGER":"INVENTAIRE",left,75,440,35,Paper);
            Label(bag.ammo+" MUNITIONS EN RÉSERVE     /     "+bag.materials+" BOIS",left+418,90,526,16,Ice,TextAnchor.MiddleRight);
            for(int i=0;i<bag.slots.Length;i++) {
                float x=left+i*191;
                var slot=bag.slots[i];
                Rect r=new Rect(x,147,180,118);
                bool current=i==inspected;
                bool hot=r.Contains(Event.current.mousePosition);
                Color ink=current?Ink:slot.Empty?Dim:Paper;
                Box(x,147,180,118,current?Gold:hot?new Color(.14f,.34f,.41f):Slate);
                if(!current)Box(x,147,180,4,Items.Grenade(slot.item)?Red:slot.Empty?Hairline:Ice);
                if(!bag.tool && i==bag.selected && !slot.Empty)
                    Label("EN MAIN",x+50,154,118,12,current?Ink:Ice,TextAnchor.MiddleRight);
                Label((i+1).ToString(),x+12,151,35,17,ink);
                ItemIcon(slot.item,x+90,196,ink);
                Center(Items.Name(slot.item,rules.weapons),x,216,180,16,ink);
                Center(Quantity(slot),x,240,180,14,ink);
                if(Click(r)) {
                    if(movingItem) {if(Replica)Send(Order.Swap,inspected,i);else bag.Swap(inspected,i);}
                    movingItem=false;
                    inspected=i;
                }
            }

            var source=bag.slots[inspected];
            string hint=trading?"Choisissez l’objet à laisser au sol, puis confirmez l’échange.":
                movingItem?"Cliquez sur la case de destination pour permuter les objets.":
                "Sélectionnez une case pour examiner son contenu.";
            Label(hint,left,280,944,16,movingItem||trading?Gold:Dim);
            Box(left,314,944,1,new Color(.2f,.36f,.42f));
            ItemDetails(source,left,330,trading?"À LAISSER AU SOL":"SÉLECTION   /   "+(inspected+1),Gold);
            Box(left+305,332,1,242,new Color(.2f,.36f,.42f));
            if(trading) ItemDetails(exchange.stack,left+330,330,"À RAMASSER",Ice);
            else {
                int compared=bag.selected;
                if(compared==inspected || bag.slots[compared].item<0) {
                    compared=-1;
                    for(int i=0;i<bag.slots.Length;i++)
                        if(i!=inspected && bag.slots[i].item>=0) { compared=i; break; }
                }
                if(compared>=0)
                    ItemDetails(bag.slots[compared],left+330,330,"COMPARAISON   /   "+(compared+1),Ice);
                else {
                    Label("COMMANDES",left+330,330,285,13,Ice);
                    string[] keys=Mobile?new[]{"Tir ou utilisation à droite","Viser pour zoomer","Recharger près du tir","Toucher une case pour équiper","Piolet dans la première case","Sac pour gérer les objets"}:new[]{"Clic gauche    Tirer ou utiliser","Clic droit    Viser","R    Recharger","1 à 5    Équiper","Molette    Parcourir les objets","F    Piolet"};
                    if(usingPad) keys=new[]{PadKey("RT","R2")+"    Tirer ou utiliser",PadKey("LT","L2")+"    Viser",
                        PadKey("X","Carré")+"    Prendre ou recharger",PadKey("LB / RB","L1 / R1")+"    Équipement","←    Piolet","→    Emotes"};
                    for(int i=0;i<keys.Length;i++) Label(keys[i],left+330,377+28*i,292,15,Dim);
                }
            }
            float xButton=left+666;
            if(trading) {
                if(Button("Échanger",xButton,331,278,true)) {
                    if(Replica)Send(Order.Take,exchange.netId,inspected);
                    else {human.Select(inspected);Take(human,exchange);}
                    exchange=null;
                    SetMode(ScreenMode.Play);
                    return;
                }
            } else if(!source.Empty) {
                if(Button("Équiper",xButton,331,278,true)) {
                    if(bag.tool || inspected!=bag.selected) {
                        if(Replica)Send(Order.Select,inspected);else human.Select(inspected);
                    }
                    SetMode(ScreenMode.Play);
                    return;
                }
                if(Button(movingItem?"Annuler le déplacement":"Déplacer",xButton,391,278)) movingItem=!movingItem;
                if(human.Ground) {
                    if(Button("Déposer au sol",xButton,451,278)) LeaveOnGround(inspected);
                } else Center("Dépôt possible au sol",xButton,461,278,15,Dim);
            }
            if(Button(trading?"Annuler":"Reprendre",xButton,526,278)) SetMode(ScreenMode.Play);
            Box(left,596,944,1,new Color(.2f,.36f,.42f));
            if(usingPad || !Mobile) Label(usingPad?PadKey("B   Fermer","Rond   Fermer"):"TAB   /   ÉCHAP     Fermer",left,612,290,15,Paper);
            Label("Les munitions en réserve sont partagées entre les armes.",left+292,612,652,15,Dim,TextAnchor.MiddleRight);
        }
    }
}
