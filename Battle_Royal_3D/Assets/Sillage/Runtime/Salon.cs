using UnityEngine;
namespace Sillage
{
    public sealed partial class SillageGame
    {
        static readonly Color Night=new Color32(11,25,41,248);
        static readonly Color Slate=new Color32(31,56,78,246);
        static readonly Color Hairline=new(.77f,.87f,.95f,.21f);

        static bool Over(Rect rect)=>rect.Contains(Event.current.mousePosition);
        bool Click(Rect rect,bool primary=false)=>!automation &&
            (PadClick(rect,primary:primary) || (Mobile?TouchClick(rect):GUI.Button(rect,GUIContent.none,GUIStyle.none)));

        bool Tab(string title,float x,float y,float w,bool active=false,float h=56)
        {
            var rect=new Rect(x,y,w,h);
            var hover=Over(rect);
            if(hover || active) Box(x,y,w,h,active?Slate:Ink);
            if(active) Box(x,y+h-4,w,4,Gold);
            Label(title,x,y-1,w,16,active?Gold:hover?Ice:Paper,TextAnchor.MiddleCenter,FontStyle.Bold,h);
            return Click(rect);
        }
        void Heading(string text,float x,float y,int size)
        {
            Label(text,x-3,y,505,size,Paper,TextAnchor.MiddleLeft,FontStyle.Bold,size*1.35f);
        }

        void Salon()
        {
            bool home=mode==ScreenMode.Home, locker=mode==ScreenMode.Locker;
            Box(0,-400,width*(home?.68f:.75f),1520,Color.white,fade);
            var basis=GUI.matrix;
            GUI.matrix=basis*Matrix4x4.Translate(Vector3.down*verticalMargin);
            Box(0,0,width,66,Night);
            Box(0,66,width,1,Hairline);
            Box(36,9,48,48,Color.white,dive);
            if(home) Label("BATTLE ROYALE",97,19,156,17,Paper);
            else Box(95,21,149,25,Color.white,brand);
            if(Tab("SALON",270,0,123,home,66)) EnterSalon(ScreenMode.Home);
            if(Tab("CASIER",393,0,132,locker,66)) EnterSalon(ScreenMode.Locker);
            if(Tab("ARSENAL",525,0,142,mode==ScreenMode.Arsenal,66)) EnterSalon(ScreenMode.Arsenal);
            if(Tab("RÉGLAGES",width-278,0,139,false,66)) {back=mode;SetMode(ScreenMode.Settings);}
            Box(width-139,21,1,24,Hairline);
            if(Tab("QUITTER",width-133,0,119,false,66)) {
                #if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying=false;
                #else
                Application.Quit();
                #endif
            }
            GUI.matrix=basis;
            if(home) Lobby();
            else if(locker) Wardrobe();
            else ArsenalPanel();
            var e=Event.current;
            if(Mobile && menuHeld && Event.current.type==EventType.Repaint &&
               new Rect(500,72,width-500,562).Contains(GUIUtility.ScreenToGUIPoint(menuStart)))
                turn-=menuDelta.x*.53f;
            if(!Mobile && !automation && e.type==EventType.MouseDown && e.button==0 &&
                new Rect(500,72,width-500,562).Contains(e.mousePosition)) dragging=true;
            if(e.type==EventType.MouseUp || e.rawType==EventType.MouseUp) dragging=false;
            if(dragging && e.type==EventType.MouseDrag) { turn-=e.delta.x*.53f; e.Use(); }
            GUI.matrix=basis*Matrix4x4.Translate(Vector3.up*verticalMargin);
            Box(0,653,width,67,Night);
            Box(0,653,width,1,Hairline);
            if(home) {
                Label("VERSION   2.0",53,674,130,15,Dim);
                Box(187,675,1,23,Hairline);
                Label(usingPad?PadKey("MANETTE","PLAYSTATION"):Mobile?"TACTILE":qwerty?"QWERTY":"AZERTY",211,674,112,15,Dim);
                if(measurement!=null) Label(measurement,330,674,width-885,15,Ice);
                if(Tab((Mobile||usingPad?"":"B    •    ")+gestures[emote].ToUpperInvariant(),width-548,657,230)) mannequin.Gesture(emote);
            } else if(Tab("‹    RETOUR AU SALON",31,657,229)) EnterSalon(ScreenMode.Home);
            Box(width-306,675,1,23,Hairline);
            Label(usingPad?PadKey("A  Valider   •   B  Retour","Croix  Valider   •   Rond  Retour"):"Glisser pour faire pivoter",width-282,673,205,15,Dim);
            if(Tab("0°",width-86,657,67)) turn=0;
            GUI.matrix=basis;
        }

        bool ModeChoice(float x,float y,bool lan)
        {
            const float w=414, h=70;
            Rect r=new(x,y,w,h);
            float hover=Hover(r);
            bool pressed=Over(r) && GUIUtility.hotControl!=0;
            Color tint=lan?Paper:Night;
            Color panel=Color.Lerp(lan?Slate:Gold,lan?new Color(.14f,.29f,.42f):Paper,hover);
            Box(x,y,w,h,pressed?Ice:panel);
            if(pressed) tint=Night;
            if(lan) {
                Box(x,y,4,h,Ice);
                Vector2 a=new(x+39,y+23),b=new(x+26,y+45),c=new(x+52,y+45);
                Stroke(a,b,tint,2.4f);Stroke(b,c,tint,2.4f);Stroke(c,a,tint,2.4f);
                Box(a.x-4,a.y-4,9,9,tint);
                Box(b.x-4,b.y-4,9,9,tint);
                Box(c.x-4,c.y-4,9,9,tint);
            } else {
                // Schéma d'une aile en piqué, repris à l'échelle du bouton.
                Stroke(new(x+21,y+21),new(x+37,y+49),tint,5);
                Stroke(new(x+37,y+49),new(x+56,y+16),tint,6);
                Stroke(new(x+21,y+44),new(x+54,y+28),tint,2.4f);
            }
            Label(lan?"RÉSEAU LOCAL":"JOUER EN SOLO",x+79,y+.5f,276,24,tint,TextAnchor.MiddleLeft,FontStyle.Bold,h);
            float end=x+w-34+hover*5;
            Stroke(new(end-9,y+26),new(end,y+35),tint,3);
            Stroke(new(end,y+35),new(end-9,y+44),tint,3);
            return Click(r,!lan);
        }

        void Lobby()
        {
            const float x=56;
            Box(x,140,38,3,Ice);
            Label("Î L E    D U    L E V A N T",x+51,128,335,16,Ice);
            Box(x-3,167,471,79.45f,Color.white,brand);
            Label("Dernier survivant   /   "+(rules.bots+1)+" pilotes en solo",x,261,405,17,Paper,
                TextAnchor.MiddleLeft,FontStyle.Normal);
            if(ModeChoice(x,323,false)) {StartRound();return;}
            if(ModeChoice(x,405,true)) {OpenLan();return;}

            Label("ÉQUIPEMENT",x,517,148,14,Dim);
            Box(x+152,528,262,1,Hairline);
            for(int i=0;i<3;i++) {
                int id=Equipped(i);
                float left=x+140*i;
                var r=new Rect(left,550,134,65);
                bool hover=Over(r);
                Box(left,550,134,65,hover?Slate:Night);
                Box(left,550,134,hover?4:2,i==2?Ice:swatch[id]);
                Box(left+5,565,40,36,Color.white,badges[i,id]);
                Label(Option(i,id),left+49,558,80,15,hover?Gold:Paper,TextAnchor.MiddleLeft,FontStyle.Bold,50);
                if(Click(r)) { category=i;EnterSalon(ScreenMode.Locker); }
            }
        }

        void Wardrobe()
        {
            Heading("CASIER",53,80,54);
            const float x=55;
            for(int i=0;i<3;i++) {
                float tab=x+i*139;
                Box(tab,166,136,44,Night);
                if(Tab(categories[i],tab,166,136,category==i,44)) Inspect(i,Equipped(i));
            }
            for(int i=0;i<4;i++) {
                float l=x+211*(i%2), y=226+147*(i/2);
                bool equipped=Equipped(category)==i, selected=i==preview;
                var r=new Rect(l,y,203,139);
                bool hover=Over(r);
                Color color=category==2?Ice:swatch[i];
                Box(l,y,203,139,selected?Gold:hover?Paper:Ink);
                Box(l+3,y+3,197,133,selected?Slate:Night);
                Box(l+3,y+3,197,97,Color.Lerp(Slate,color,selected?.32f:hover?.24f:.12f));
                Box(l+42,y+5,119,93,Color.white,badges[category,i]);
                Center(Option(category,i),l+3,y+105,197,17,selected?Gold:Paper);
                if(equipped) {
                    Box(l+166,y+10,26,24,Gold);
                    Stroke(new(l+172,y+22),new(l+177,y+27),Night,3);
                    Stroke(new(l+177,y+27),new(l+187,y+16),Night,3);
                }
                if(Click(r)) Inspect(category,i);
            }
            bool worn=preview==Equipped(category);
            Label(Option(category,preview).ToUpperInvariant(),x,532,244,20,Paper);
            Label(worn?"ÉQUIPÉ":"APERÇU",x+227,536,187,14,worn?Green:Ice,TextAnchor.MiddleRight);
            if(Button(worn?category==2?"REJOUER L'EMOTE":"RETOUR AU SALON":"ÉQUIPER",x,575,414,true,54)) {
                if(!worn) Equip();
                else if(category==2) mannequin.Gesture(emote);
                else EnterSalon(ScreenMode.Home);
            }
        }

        void ArsenalPanel()
        {
            Heading("ARSENAL",53,80,54);
            int count=rules.weapons.Length;
            const float x=55;
            if(Tab("‹",x,166,54)) weaponIndex=(weaponIndex+count-1)%count;
            if(Tab("›",x+360,166,54)) weaponIndex=(weaponIndex+1)%count;
            Center("ARME    "+(weaponIndex+1).ToString("00")+"    /    "+count.ToString("00"),x+54,179,306,18,Gold);
            var w=rules.weapons[weaponIndex];
            Box(x,229,414,328,Night);
            Box(x,229,5,328,Ice);
            Heading(w.title.ToUpperInvariant(),x+28,241,40);
            Label(w.model==0?"Fusil automatique":w.model==1?"Fusil à pompe":"Carabine de précision",x+28,302,367,18,Dim);
            void Stat(string label,string value,int row) {
                int y=347+row*40;
                Box(x+28,y,358,1,Hairline);
                Label(label,x+28,y+6,200,16,Paper);
                Label(value,x+186,y+6,200,17,Ice,TextAnchor.MiddleRight);
            }
            Stat("Dégâts par tir",(w.pellets>1?w.pellets+" × ":"")+w.damage.ToString("0.#"),0);
            Stat("Portée",w.range.ToString("0")+" m",1);
            Stat("Cadence",Mathf.RoundToInt(60/w.interval)+" tirs/min",2);
            Stat("Chargeur",w.capacity+" coups",3);
            Stat("Rechargement",w.reload.ToString("0.##")+" s",4);
            if(Button("ARME SUIVANTE",x,575,414,true,54)) weaponIndex=(weaponIndex+1)%count;
        }

        void GestureWheel()
        {
            Center("EMOTES",cx-204,80,408,32,Paper);
            Box(cx-168,185,336,336,new Color(1,1,1,.3f),ring);
            for(int i=0;i<4;i++) {
                float angle=i*Mathf.PI*.5f;
                float x=cx+Mathf.Sin(angle)*197-87, y=347-Mathf.Cos(angle)*151-69;
                var rect=new Rect(x,y,174,138);
                bool hover=Over(rect);
                Box(x,y,174,138,hover?Slate:Night);
                Box(x,y,174,4,i==emote?Gold:Ice);
                Box(x+36,y+9,102,87,Color.white,badges[2,i]);
                Center(gestures[i],x,y+100,174,17,hover?Gold:Paper);
                if(Click(rect)) {SetMode(ScreenMode.Play);PlayGesture(i);}
            }
            if(Tab("FERMER",cx-70,320,140)) SetMode(ScreenMode.Play);
            Center(usingPad?PadKey("A   Jouer    •    B   Retour","Croix   Jouer    •    Rond   Retour"):Mobile?"Touchez une emote pour la jouer":"B    •    "+gestures[emote]+"      /      G    •    Retour",cx-290,601,580,17,Paper);
        }
    }
}


