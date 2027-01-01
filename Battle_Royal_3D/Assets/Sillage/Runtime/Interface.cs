using UnityEngine;

namespace Sillage
{
    // Hauteur de référence de 720 unités, largeur adaptée à chaque panneau.
    public sealed partial class SillageGame
    {
        static readonly Color Ink=new Color32(11,25,41,231), Gold=new Color32(255,179,44,255),
            Ice=new Color32(66,223,207,255), Paper=new Color32(245,247,250,255),
            Green=new Color32(123,242,173,255), Dim=new Color32(178,199,216,255),
            Red=new Color32(255,98,109,255), Mist=new Color32(194,126,255,255);
        Texture2D map,fade,ring,legendRing,arrow,brand,dive;
        GUIStyle style;
        Font font,display;
        readonly GUIContent caption=new GUIContent();
        float warnUntil,confirmUntil;
        Vector3 threat;
        bool critical;
        float width,cx,uiScale,verticalMargin;
        internal bool uiCheckOnly;

        static void SetDisplayMode(bool fullscreen)
        {
            var desktop=Screen.currentResolution;
            if(fullscreen) {
                Screen.SetResolution(desktop.width,desktop.height,FullScreenMode.FullScreenWindow);
                return;
            }
            // Réserver la place des bordures, du titre de fenêtre et du tableau de bord.
            int w=Mathf.Clamp(desktop.width-40,320,960);
            int h=Mathf.Clamp(desktop.height-96,240,600);
            Screen.SetResolution(w,Mathf.Min(h,Mathf.RoundToInt(w*.75f)),FullScreenMode.Windowed);
        }
        public float hudScale=1f;
        Rect hoverArea;
        float hoverStarted;

        public void Warn(Vector3 origin) {threat=origin;warnUntil=Time.time+1;}
        public void Confirm(bool head) {confirmUntil=Time.time+.22f;critical=head;fx.Play(Cue.Ping,human.pos);}
        static string Timer(float time)=>$"{(int)time/60:00}:{(int)time%60:00}";

        void BuildMap()
        {
#if UNITY_STANDALONE_LINUX || UNITY_ANDROID
            font=Resources.Load<Font>("Fonts/DejaVuSans");
            display=Resources.Load<Font>("Fonts/DejaVuSans-Bold");
#else
            font=Keep(Font.CreateDynamicFontFromOSFont(new[]{"Segoe UI","Arial"},18));
            display=Keep(Font.CreateDynamicFontFromOSFont(new[]{"Bahnschrift","Segoe UI","Arial"},32));
#endif
            brand=Resources.Load<Texture2D>("DiveType");
            dive=Resources.Load<Texture2D>("DiveV");
            map=Keep(new Texture2D(384,384,TextureFormat.RGBA32,false));
            Color32[] pixels=new Color32[384*384];
            Color sea=new(.055f,.29f,.42f), shoal=new(.14f,.68f,.71f);
            for(int y=0;y<384;y++) for(int x=0;x<384;x++) {
                float wx=(x-192)*1.25f, wz=(y-192)*1.25f;
                float h=Island.Height(wx,wz);
                Color c=h<0?Color.Lerp(sea,shoal,(h+13)/13):
                    h<2?new Color(.97f,.84f,.59f):Color.Lerp(new Color(.68f,.78f,.48f),new Color(.19f,.45f,.34f),h/19);
                float rise=h-Island.Height(wx+1.25f,wz-1.25f);
                c*=Mathf.Clamp(1+.15f*rise,.7f,1.3f); c.a=1;
                if(h>1 && Island.PathDistance(wx,wz)<1.9f)
                    c=Color.Lerp(c,new Color(.99f,.87f,.62f),.78f);
                if(x%48==0 || y%48==0) c=Color.Lerp(c,Paper,.1f);
                pixels[y*384+x]=c;
            }
            // Trace roof footprints from the generated scene, including rotated buildings.
            foreach(Transform child in island.transform) {
                bool hangar=child.name=="Hangar";
                if(!(hangar || child.name=="Maison" || child.name=="Villa" || child.name=="Patio" || child.name=="Phare")) continue;
                bool tower=child.name=="Phare";
                int w=hangar?7:tower?3:5, d=hangar?9:tower?3:4;
                int u=Mathf.RoundToInt(child.position.x/1.25f)+192;
                int v=Mathf.RoundToInt(child.position.z/1.25f)+192;
                for(int i=-w;i<=w;i++) for(int j=-d;j<=d;j++)
                    pixels[(v+j)*384+u+i]=(Mathf.Abs(i)==w||Mathf.Abs(j)==d)?Ink:
                        hangar?new Color(.25f,.74f,.79f):new Color(.86f,.45f,.25f);
            }
            map.SetPixels32(pixels); map.Apply(false,true);
            arrow=Keep(new Texture2D(40,40,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp});
            for(int y=0;y<40;y++) for(int x=0;x<40;x++) {
                float d=Mathf.Abs(x-19.5f);
                float a=Mathf.Min(y-10+d*.4f,38-2.15f*d-y);
                arrow.SetPixel(x,y,a<0?Color.clear:a<6?Ink:Gold);
            }
            arrow.Apply();
            fade=Keep(new Texture2D(256,1,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp});
            for(int x=0;x<256;x++) fade.SetPixel(x,0,new Color(.043f,.098f,.161f,.985f*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(51,255,x)))));
            fade.Apply();
            ring=Keep(new Texture2D(384,384,TextureFormat.RGBA32,false));
            for(int y=0;y<384;y++) for(int x=0;x<384;x++) {
                float d=Vector2.Distance(new Vector2(x,y),Vector2.one*191.5f);
                pixels[y*384+x]=new Color(1,1,1,Mathf.Clamp01(2.4f-Mathf.Abs(d-189)));
            }
            ring.SetPixels32(pixels); ring.Apply();
            // Un contour dédié reste lisible quand la légende mesure 22 pixels.
            legendRing=Keep(new Texture2D(48,48,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp});
            for(int y=0;y<48;y++)for(int x=0;x<48;x++) {
                float d=Vector2.Distance(new Vector2(x,y),Vector2.one*23.5f);
                legendRing.SetPixel(x,y,new Color(1,1,1,Mathf.Clamp01(2.9f-Mathf.Abs(d-20))));
            }
            legendRing.Apply(false,true);
        }
        void Box(float x,float y,float w,float h,Color color,Texture2D texture=null)
        {
            GUI.color=color;
            GUI.DrawTexture(new Rect(x,y,w,h),texture?texture:Texture2D.whiteTexture);
            GUI.color=Color.white;
        }
        void SetTypeface(int size,FontStyle weight)
        {
#if UNITY_STANDALONE_LINUX || UNITY_ANDROID
            // Les deux graisses sont incluses. Ne jamais demander une variante au système.
            style.font=weight==FontStyle.Normal?font:display;
            style.fontStyle=FontStyle.Normal;
#else
            style.font=size>=20?display:font;
            style.fontStyle=weight;
#endif
            style.fontSize=ReadableSize(size);
        }
        int ReadableSize(int size)
        {
            if(Mobile) return size>=24?size:Mathf.Min(24,Mathf.RoundToInt(size*1.17f));
            if(size>24 || uiScale>=1) return size;
            return Mathf.Min(Mathf.RoundToInt(size*1.25f),Mathf.Max(size,Mathf.CeilToInt(14/uiScale)));
        }
        void Label(string str,float x,float y,float w,int size,Color color,TextAnchor anchor=TextAnchor.MiddleLeft,
            FontStyle weight=FontStyle.Bold,float h=0)
        {
            SetTypeface(size,weight);
            style.alignment=anchor;style.normal.textColor=color;
            caption.text=str;
            if(str!=null && str.Length*style.fontSize>w) {
                float extent=style.CalcSize(caption).x;
                if(extent>w) style.fontSize=Mathf.Max(11,Mathf.FloorToInt(style.fontSize*(w-1)/extent));
            }
            GUI.Label(new Rect(x,y,w,h==0?size*1.52f:h),caption,style);
        }
        void Center(string str,float x,float y,float w,int size,Color c)=>Label(str,x,y,w,size,c,TextAnchor.MiddleCenter);
        // All pivots are in the same logical space as the rest of the HUD.
        static void Rotate(float angle, Vector2 pivot)
        {
            GUI.matrix=GUI.matrix*Matrix4x4.TRS(pivot, Quaternion.Euler(0,0,angle),Vector3.one)*
                Matrix4x4.Translate(-pivot);
        }
        void Stroke(Vector2 a,Vector2 b,Color color,float thick)
        {
            var hold=GUI.matrix;
            Rotate(Mathf.Atan2(b.y-a.y,b.x-a.x)*Mathf.Rad2Deg,a);
            Box(a.x,a.y-thick*.5f,Vector2.Distance(a,b),thick,color);
            GUI.matrix=hold;
        }

        float Hover(Rect rect)
        {
            if(!Over(rect)) return 0;
            if(hoverArea!=rect) { hoverArea=rect;hoverStarted=Time.unscaledTime; }
            return reducedMotion?1:Mathf.Clamp01(.24f+(Time.unscaledTime-hoverStarted)*9);
        }

        bool Button(string title,float x,float y,float w,bool active=false,float h=48)
        {
            Rect r=new(x,y,w,h);
            float hover=Hover(r);
            bool pressed=Over(r) && GUIUtility.hotControl!=0;
            Color baseColor=active?Gold:Slate;
            Color panel=Color.Lerp(baseColor,active?Paper:new Color(.15f,.31f,.42f),hover);
            Box(x,y,w,h,pressed?Ice:panel);
            if(!active && !pressed) Box(x,y,3,h,hover>0?Gold:Ice);
            var col=active||pressed?Night:Paper;
            Label(title,x+18+hover*4,y,w-54,active?21:17,col,TextAnchor.MiddleLeft,FontStyle.Bold,h);
            float edge=x+w-25+hover*5;
            Stroke(new(edge,y+h*.5f-5),new(edge+5,y+h*.5f),col,2);
            Stroke(new(edge+5,y+h*.5f),new(edge,y+h*.5f+5),col,2);
            return Click(r);
        }

        void OnGUI()
        {
            if(!lens || !map) return;
            if(automation && (Event.current.isMouse||Event.current.isKey)) return;
            style??=new GUIStyle {font=font,richText=false,clipping=TextClipping.Clip};
            if(Screen.width<=0 || Screen.height<=0) return;
            if(uiCheckOnly) Box(0,0,Screen.width,Screen.height,new Color32(35,59,76,255));
            GUI.matrix=Matrix4x4.TRS(HudLayout(),Quaternion.identity,Vector3.one*uiScale);
            BeginPadMenu();
            if(mode==ScreenMode.Home || mode==ScreenMode.Locker || mode==ScreenMode.Arsenal) { Salon();return; }
            if(mode==ScreenMode.Network) { NetworkPanel();return; }
            if(mode==ScreenMode.Result) { DeathPanel();return; }
            if(mode==ScreenMode.Spectate) { SpectatePanel();return; }
            if(mode==ScreenMode.Play) {
                if(Event.current.type==EventType.Repaint) {
                    Hud();
                    if(Mobile && !usingPad) TouchLayout(true,default);
                }
                return;
            }
            Box(0,-400,width,1520,new Color(.024f,.062f,.112f,.65f));
            switch(mode)
            {
                case ScreenMode.Inventory: InventoryPanel(); break;
                case ScreenMode.Turbine: TurbinePanel(); break;
                case ScreenMode.Gestures: GestureWheel(); break;
                case ScreenMode.Map: Atlas(); break;
                case ScreenMode.Settings: Settings(cx-328); break;
                case ScreenMode.Pause: PausePanel(); break;
            }
        }

        void PausePanel()
        {
            float x=cx-196;
            Box(x-25,110,442,353,Night);
            Box(x-25,110,442,3,Ice);
            Box(x,140,51,51,Color.white,dive);
            Label(Online?"OPTIONS":"PAUSE",x+69,130,320,43,Paper);
            Label(Online?"Réseau local   •   La manche continue":"Solo   •   Partie en pause",x,201,391,16,Ice);
            if(Button("Reprendre",x,250,392,true,54)) SetMode(ScreenMode.Play);
            if(Button("Réglages",x,315,392)) {back=mode;SetMode(ScreenMode.Settings);}
            if(Button(Online?"Quitter la session":"Retour au salon",x,374,392)) {
                if(Online) LeaveRoom(); else Home();
            }
            Box(cx-461,499,922,122,Ink);
            if(usingPad) {ControllerHelp();return;}
            if(Mobile) {
                Center("Pouce gauche pour bouger et sprinter   •   Glissez à droite pour regarder",cx-439,517,878,18,Paper);
                Center("Glissez sur le bouton de tir pour ajuster la visée en tirant",cx-439,550,878,18,Paper);
                Center("Touchez la mini-carte pour l’agrandir ou une case pour vous équiper",cx-439,582,878,18,Ice);
                return;
            }
            Center(Keys(),cx-439,517,878,16,Paper);
            Center("R   Recharger    •    E   Interagir    •    1 – 5   Équipement    •    F   Piolet    •    M   Carte",cx-439,550,878,16,Paper);
            Center("Tab   Inventaire    •    B   Emote    •    G   Roue des emotes    •    Espace en vol   Planeur",cx-439,582,878,16,Ice);
        }

        string Keys()=> (qwerty?"WASD":"ZQSD")+"   Bouger    •    Maj   Sprint    •    Ctrl   Glisser    •    Espace   Saut    •    "+
            (qwerty?"Q":"A")+" / X / C   Construire";

        void Settings(float x)
        {
            Box(x-36,53,728,614,Night);
            Box(x-36,53,728,3,Ice);
            Label("RÉGLAGES",x,75,380,40,Paper);
            if(!Mobile && Button(Screen.fullScreen?"F11   Fenêtré":"F11   Plein écran",x+375,81,281,false,46))
                SetDisplayMode(!Screen.fullScreen);
            Box(x,147,656,1,Hairline);

            void Slider(string title,float y,ref float value,float min,float max,string formatted)
            {
                Label(title,x,y,231,17,Paper);
                var rect=new Rect(x+235,y,315,27);
                float point=rect.x+Mathf.InverseLerp(min,max,value)*rect.width;
                Box(rect.x,y+11,rect.width,5,Slate);
                Box(rect.x,y+11,point-rect.x,5,Ice);
                Box(point-5,y+4,10,19,Over(rect)?Gold:Paper);
                GUI.color=Color.clear;
                if(!Mobile) value=GUI.HorizontalSlider(rect,value,min,max);
                else if(menuHeld || tap) {
                    var target=new Rect(rect.x,y-12,rect.width,52);
                    if(target.Contains(GUIUtility.ScreenToGUIPoint(menuStart)))
                        value=Mathf.Lerp(min,max,(GUIUtility.ScreenToGUIPoint(menuPoint).x-rect.x)/rect.width);
                }
                GUI.color=Color.white;
                PadClick(rect,slider:true);
                if(usingPad && sliderSelected && adjustSlider!=0 && Event.current.type==EventType.Repaint) {
                    value=Mathf.Clamp(value+adjustSlider*(max-min)/40,min,max);
                    adjustSlider=0;
                }
                Label(formatted,x+561,y,94,17,Gold,TextAnchor.MiddleRight);
            }
            Slider("Volume général",173,ref volume,0,1,Mathf.RoundToInt(volume*100)+" %");
            if(!automation) AudioListener.volume=volume;
            Slider(usingPad?"Sensibilité du stick":Mobile?"Sensibilité tactile":"Sensibilité de la souris",229,ref sensitivity,.025f,.38f,sensitivity.ToString("0.000"));
            if(!Mobile) Slider("Interface en jeu",285,ref hudScale,.85f,1.2f,Mathf.RoundToInt(hudScale*100)+" %");
            else Label(usingPad?"Gauche / droite pour régler le curseur":"Glissez pour ajuster la vue. Touchez Viser pour zoomer.",x,285,656,16,Ice);
            Box(x,332,656,1,Hairline);
            Label(usingPad?"Manette":Mobile?"Commandes tactiles":"Clavier",x,365,221,17,Paper);
            if(usingPad) Label(PadKey("A   Valider     B   Retour","Croix   Valider     Rond   Retour"),x+230,365,426,17,Ice);
            else if(Mobile) Label("Joystick à gauche   •   Tir à droite",x+230,365,426,17,Ice);
            else if(Button(qwerty?"QWERTY":"AZERTY",x+230,354,426)) qwerty=!qwerty;
            Label(Mobile?"Fréquence cible":"Qualité graphique",x,426,221,17,Paper);
            string preset=Mobile?(graphics>0?"60 images/s":"30 images/s"):(graphics>0?"Élevée":"Économique");
            if(Button(preset,x+230,415,426)) graphics=1-graphics;
            Label("Mouvements réduits",x,487,221,17,Paper);
            if(Button(reducedMotion?"Activés":"Désactivés",x+230,476,426)) reducedMotion=!reducedMotion;
            if(usingPad) Label("Stick gauche ou croix directionnelle pour naviguer",x,544,656,15,Dim);
            else if(!Mobile) Label((qwerty?"WASD   •   Q":"ZQSD   •   A")+" X C    •    Sélection de 1 à 5 sans Maj",x,544,656,15,Dim);
            if(Button("Enregistrer",x+339,589,317,true,50)) {ApplySettings();SetMode(back);}
            if(Mobile || Application.isEditor || back!=ScreenMode.Home || Online) return;
            bool small=Button("Test 720p",x,589,153,false,50);
            if(small || Button("Test 1080p",x+164,589,153,false,50)) {
                ApplySettings();
                SetMode(ScreenMode.Home);
                var tour=gameObject.AddComponent<FlightCheck>();
                tour.requestedWidth=small?1280:1920;
                tour.interactive=true;
            }
        }

        void Atlas()
        {
            float x=cx-454;
            Box(x-12,54,930,613,Night);
            DrawMap(x,67,588,true);
            float info=x+616;
            Label("ÎLE DU LEVANT",info,76,275,32,Paper);
            Label("CARTE TACTIQUE",info,129,275,15,Ice);
            Box(info,172,275,1,Hairline);
            Label(zone.moving?"Brume en approche":"Prochain refuge",info,193,270,18,Paper);
            Label(Timer(zone.remaining),info,218,180,43,Gold);
            Label("PHASE  "+Mathf.Min(zone.phase+1,rules.phases.Length),info+147,238,128,16,Dim,TextAnchor.MiddleRight);
            Box(info,306,275,1,Hairline);
            void Key(int row,string text,Color color,Texture2D tex=null)
            {
                int y=333+46*row;
                if(tex) Box(info,y,22,22,color,tex);
                else Box(info+5,y+5,12,12,color);
                Label(text,info+38,y-2,237,17,Paper);
            }
            Key(0,"Votre position",Color.white,arrow);
            Key(1,"Front de brume",Mist,legendRing);
            Key(2,"Prochain refuge",Paper,legendRing);
            Key(3,"Courant ascendant",Ice);
            if(human.onboard) Key(4,"Trajet de la plateforme",Gold);
            if(Button(Mobile||usingPad?"Fermer":"Fermer    /    M",info,586,275)) SetMode(ScreenMode.Play);
        }

        void DrawMap(float x,float y,float w,bool big)
        {
            Box(x-3,y-3,w+6,w+6,Ink);
            GUI.BeginGroup(new Rect(x,y,w,w));
            Box(0,0,w,w,Color.white,map);
            Vector2 Point(Vector3 p)=>new(w*(.5f+p.x/480),w*(.5f-p.z/480));
            void Circle(Vector3 o,float r,Color color) {
                Vector2 c=Point(o);
                float s=Mathf.Max(6,r*w/240+3);
                Box(c.x-s*.5f,c.y-s*.5f,s,s,color,ring);
            }
            if(human.onboard) Box(0,w*.5f-1,w,2,Gold);
            foreach(var pos in island.vents) {
                Vector2 m=Point(pos);float marker=big?10:5;
                Box(m.x-marker*.5f-1,m.y-marker*.5f-1,marker+2,marker+2,Night);
                Box(m.x-marker*.5f,m.y-marker*.5f,marker,marker,Ice);
            }
            Circle(zone.center,zone.radius,Mist);
            Circle(zone.target,zone.next,Color.white);
            Vector2 a=Point(human.pos);
            for(int i=0;i<3;i++) {
                Vector2 m=Point(Island.Landmarks[i]);
                if(big) {
                    if(Mathf.Abs(m.x-a.x)<110 && Mathf.Abs(m.y-a.y)<35) m.y-=44;
                    m.x=Mathf.Clamp(m.x,91,w-91);
                    Box(m.x-88,m.y-14,176,28,Ink); Center(Island.Names[i],m.x-88,m.y-13,176,16,Paper);
                } else Box(m.x-2,m.y-2,5,5,Ink);
            }
            GUI.EndGroup();
            a+=new Vector2(x,y);
            var hold=GUI.matrix;
            Rotate(yaw,a);
            float radius=big?17:11;
            Box(a.x-radius,a.y-radius,2*radius,2*radius,Color.white,arrow);
            GUI.matrix=hold;
        }

        static readonly string[] Directions={ "N","NE","E","SE","S","SO","O","NO" };
        static readonly string[] SlotKeys={ "F","1","2","3","4","5" };

        // Les quatre coins ont chacun leur ancrage. La visée et les positions
        // projetées dans le monde gardent un alignement exact avec la caméra.
        void Anchor(Matrix4x4 basis,float x,float y)
        {
            if(Mobile) {GUI.matrix=basis;return;}
            float k=Mathf.Clamp(hudScale,.85f,1.2f);
            float shift=y==0?-verticalMargin:verticalMargin;
            GUI.matrix=basis*Matrix4x4.TRS(new Vector3(x*(1-k),y*(1-k)+shift,0),Quaternion.identity,Vector3.one*k);
        }

        void Compass()
        {
            float degrees=Mathf.Repeat(yaw,360);
            int heading=Mathf.RoundToInt(degrees/5)*5;
            Box(cx-206,19,412,40,new Color(.043f,.098f,.161f,.79f));
            for(int i=-10;i<=10;i++) {
                int angle=heading+i*5;
                float point=cx+(angle-degrees)*3.76f;
                if(Mathf.Abs(point-cx)<42) continue;
                if(angle%45==0)
                    Center(Directions[(angle/45+8)%8],point-16,25,32,16,Paper);
                else Box(point,angle%15==0?32:36,1.6f,angle%15==0?14:7,Dim);
            }
            Box(cx-39,15,78,49,Ink);
            Center((Mathf.RoundToInt(degrees)%360).ToString("000")+"°",cx-39,23,78,21,Paper);
            Stroke(new(cx-6,64),new(cx,69),Gold,3);
            Stroke(new(cx,69),new(cx+6,64),Gold,3);
        }

        void PilotStatus()
        {
            float x=26;
            bool danger=human.hp<30;
            Box(x,614,286,80,Ink);
            for(int row=0; row<2; row++)
            {
                bool shield=row==0;
                float top=625+row*32;
                Color tone=shield?Ice:danger?Red:Green;
                float value=Mathf.Clamp(shield?human.shield:human.hp,0,100);
                if(shield) {
                    Stroke(new(x+14,top+6),new(x+30,top+6),tone,3);
                    Stroke(new(x+14,top+6),new(x+16,top+17),tone,3);
                    Stroke(new(x+30,top+6),new(x+28,top+17),tone,3);
                    Stroke(new(x+16,top+17),new(x+22,top+21),tone,3);
                    Stroke(new(x+22,top+21),new(x+28,top+17),tone,3);
                } else {
                    Box(x+13,top+11,18,5,tone);
                    Box(x+19.5f,top+4.5f,5,18,tone);
                }
                Label(Mathf.CeilToInt(value).ToString(),x+38,top-1,40,18,Paper,TextAnchor.MiddleRight);
                Box(x+91,top+8,177,12,new Color(.19f,.28f,.38f));
                if(value>0) Box(x+91,top+8,value*1.77f,12,tone);
                for(int i=1;i<4;i++) Box(x+91+44.25f*i,top+8,1,12,Ink);
            }
            if(rules.construction) {
                Box(x,573,286,35,Ink);
                Label(human.bag.materials+" BOIS",x+12,579,75,15,Gold);
                Label(usingPad?"R3   Construire":Mobile?"10 par pièce":(qwerty?"Q":"A")+"   Mur     X   Sol     C   Rampe",x+90,579,185,14,Paper);
            }
        }

        void QuickSlots()
        {
            var bag=human.bag;
            float left=Mobile?cx-222:width-463;
            if(Mobile && human.gun) {
                Box(left+452,618,140,76,Ink);
                Center("MUNITIONS",left+452,624,140,15,Dim);
                Center(human.rounds+" / "+bag.ammo,left+452,649,140,22,human.rounds==0?Red:Gold);
            } else if(human.gun) {
                Box(width-188,567,162,43,Ink);
                Label(human.rounds.ToString(),width-177,566,58,27,human.rounds==0?Red:Paper,TextAnchor.MiddleRight);
                Box(width-108,576,1,25,Hairline);
                Label(bag.ammo.ToString(),width-97,575,61,18,Dim);
                if(human.rounds==0) {
                    Box(width-188,531,162,31,Ink);
                    Center(bag.ammo>0?(usingPad?PadKey("X","Carré"):"R")+"   RECHARGER":"À SEC",width-188,535,162,15,Gold);
                }
            }
            if(!Mobile) {
                Box(left,578,267,32,Ink);
                Center(usingPad?PadKey("Y   Sac     •     LB / RB   Équipement","Triangle   Sac     •     L1 / R1   Équipement"):"TAB   Sac     •     B   Emote     •     G   Roue",left+4,583,259,14,Paper);
            }
            for(int n=0;n<6;n++) {
                float x=left+n*74;
                int item=n==0?Items.Tool:bag.slots[n-1].item;
                bool selected=bag.tool?n==0:n-1==bag.selected;
                Color accent=Items.Grenade(item)?GrenadeColor(item):item>=0?Ice:item==Items.Heal||item==Items.Shield?Green:Dim;
                Color content=selected?Night:Paper;
                Box(x,618,67,76,selected?Gold:Ink);
                if(selected) Box(x,612,67,3,Gold);
                else if(item!=Items.Empty) Box(x,618,67,3,accent);
                if(!Mobile && !usingPad) Label(SlotKeys[n],x+6,623,18,14,content);
                if(item==Items.Empty) {
                    Box(x+27,660,13,2,Hairline);
                    continue;
                }
                if(n>0) Label(bag.slots[n-1].count.ToString(),x+23,623,37,14,selected?Night:accent,TextAnchor.MiddleRight);
                if(n==0) {
                    Stroke(new(x+22,670),new(x+43,647),content,4);
                    Stroke(new(x+29,644),new(x+42,648),content,4);
                    Stroke(new(x+42,648),new(x+48,657),content,4);
                } else if(Items.Grenade(item)) {
                    GrenadeIcon(item,x+33.5f,657,selected?Night:accent,.84f);
                } else {
                    var before=GUI.matrix;
                    Vector2 center=new(x+33.5f,657);
                    float k=item>=0?.46f:.72f;
                    GUI.matrix=before*Matrix4x4.TRS(center,Quaternion.identity,Vector3.one*k);
                    ItemIcon(item,0,0,content);
                    GUI.matrix=before;
                }
                Center(Items.Name(item,rules.weapons),x+2,671,63,12,content);
            }
        }

        void Hud()
        {
            if(SmokeBetween(human.Eye,lens.transform.position)) Box(0,-400,width,1520,new Color(.42f,.52f,.59f,1));
            var p=human;
            var bag=p.bag;
            if(zone.Outside(p.pos)) {
                Box(0,-400,width,1520,new Color(.38f,.06f,.78f,.21f));
                Box(cx-101,93,202,31,Ink);
                Center("HORS DU REFUGE",cx-101,95,202,17,Red);
            }
            var basis=GUI.matrix;
            Anchor(basis,0,0);
            Box(24,22,222,41,Ink);
            Label(survivors+" EN VIE",36,30,87,16,Paper);
            Box(132,32,1,21,Hairline);
            Label(p.kills+" ÉLIM.",147,30,88,16,Gold);
            CombatFeed();
            Anchor(basis,width,0);
            float edge=width-191;
            DrawMap(edge,25,163,false);
            Box(edge-3,188,169,57,Ink);
            Label(zone.moving?"BRUME":"REFUGE",edge+8,194,75,15,zone.moving?Mist:Paper);
            Label(Timer(zone.remaining),edge+84,191,70,19,Paper,TextAnchor.MiddleRight);
            Label("PHASE "+Mathf.Min(zone.phase+1,rules.phases.Length),edge+8,220,70,12,Dim);
            Label(usingPad?PadKey("VIEW","SHARE"):Mobile?"CARTE":"M CARTE",edge+85,220,69,12,Ice,TextAnchor.MiddleRight);
            Anchor(basis,cx,0);
            Compass();
            if(!p.Air) {
                Anchor(basis,0,720);
                PilotStatus();
                Anchor(basis,width,720);
                QuickSlots();
            }
            GUI.matrix=basis;
            if(Time.time<notifyUntil) {
                Box(cx-182,137,364,34,Ink);Center(notice,cx-181,141,362,16,Gold);
            }
            if(p.Air) {
                Box(cx-237,565,474,67,Ink);
                string hint=p.onboard?"ESPACE    /    SAUTER     "+Mathf.CeilToInt(FlightTime-elapsed)+" s":
                    p.diving?"ESPACE    /    OUVRIR LE PLANEUR":
                    p.CanFold?"ESPACE    /    REPLIER LE PLANEUR":wings[glider].ToUpperInvariant()+"    /    PLANEUR OUVERT";
                Center(usingPad?hint.Replace("ESPACE",PadKey("A","CROIX")):Mobile?hint.Replace("ESPACE    /    ",""):hint,cx-237,570,474,19,Gold);
                Center(usingPad?"Stick gauche   Diriger     •     Stick droit   Regarder":Mobile?"Glissez à droite pour regarder autour de vous":(qwerty?"WASD":"ZQSD")+"    DIRIGER      •      M    CARTE      •      ÉCHAP    OPTIONS",cx-237,602,474,14,Paper);
                for(int i=0;i<3;i++) {
                    var screen=lens.WorldToViewportPoint(Island.Landmarks[i]+Vector3.up*15);
                    float left=screen.x*width-86,top=(1-screen.y)*Screen.height/uiScale-verticalMargin;
                    if(screen.z<0||left<0||left+172>edge||top<72||top>510) continue;
                    if(Mathf.Abs(left+86-cx)<230 && top>290) top=286;
                    Box(left,top,172,26,Ink);Center(Island.Names[i],left,top+1,172,15,Paper);
                    Box(left+85,top+26,2,15,Gold);
                }
                return;
            }
            Color mark=Time.time<confirmUntil?(critical?Gold:Red):Color.white;
            for(int i=0;i<4;i++) {
                float a=i*Mathf.PI/2+(Time.time<confirmUntil?.7854f:0);
                Vector2 axis=new(Mathf.Sin(a),Mathf.Cos(a)),basePoint=new(cx,360);
                float gap=(p.aiming?4:7)+p.recoil*9;
                Stroke(basePoint+axis*gap,basePoint+axis*(gap+8),Ink,4);
                Stroke(basePoint+axis*gap,basePoint+axis*(gap+8),mark,2);
            }
            Box(cx-1,359,3,3,mark);
            if(Time.time<warnUntil) {
                var old=GUI.matrix;
                Rotate(Vector3.SignedAngle(p.transform.forward,Vector3.ProjectOnPlane(threat-p.pos,Vector3.up),Vector3.up),new Vector2(cx,360));
                Box(cx-24,282,48,5,Red);Box(cx-4,274,8,9,Red);
                GUI.matrix=old;
            }
            if(p.visual.Performing) {
                Box(cx-145,477,290,38,Ink);
                Center(Mobile||usingPad?"Bougez pour interrompre":"B    •    Interrompre l’emote",cx-145,483,290,16,Paper);
            } else if(!preparingThrow) LootPrompt();
            if(p.action>0) {
                Center(p.gun?"RECHARGEMENT":"UTILISATION",cx-126,492,252,16,Paper);
                Box(cx-100,521,200,5,Ink);Box(cx-100,521,200*p.progress,5,Gold);
            }
            if(choice>=0) {
                Box(cx-211,500,422,68,Ink);
                Center((choice==0?"MUR":choice==1?"SOL":"RAMPE")+"   /   "+(builds.Valid?"POSER    −10":builds.Reason),cx-210,507,420,17,builds.Valid?Ice:Red);
                Center(usingPad?PadKey("LB/RB  Pièce   X  Pivoter   RT  Poser   LT  Sortir","L1/R1  Pièce   Carré  Pivoter   R2  Poser   L2  Sortir"):Mobile?"Touchez une pièce pour en changer":"R   Pivoter      •      Clic droit   Quitter",cx-210,537,420,15,Paper);
            }
            if(Items.Grenade(bag.Hand) && choice<0 && !bag.tool) {
                Box(cx-207,515,414,34,Ink);
                Center(usingPad?(preparingThrow?"Relâchez pour lancer":PadKey("Maintenez RT pour viser","Maintenez R2 pour viser")):Mobile?(preparingThrow?"Relâchez pour lancer":"Maintenez Utiliser pour viser"):
                    preparingThrow?"Relâcher pour lancer    •    Clic droit pour annuler":"Maintenir le clic gauche pour viser",cx-203,520,406,15,Gold);
            }
        }
    }
}

