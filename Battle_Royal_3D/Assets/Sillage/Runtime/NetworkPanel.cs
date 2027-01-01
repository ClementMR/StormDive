using UnityEngine;
namespace Sillage
{
    public sealed partial class SillageGame
    {
        GUIStyle entry;
        bool duelSetting, demo;
        void ShowDemoRoom(bool visible)
        {
            if(Online)return;
            demo=visible;
            members.Clear();
            if(visible) {
                myKey=0;
                members.Add(new Seat{key=0,name="Pilote",ready=true});
                members.Add(new Seat{key=1,name="Nébula",ready=true,ping=12});
                members.Add(new Seat{key=2,name="Alizé des dunes",ping=28});
                SetMode(ScreenMode.Network);
            } else SetMode(ScreenMode.Home);
        }
        Vector2 scrollRooms;
        string Field(string caption,string value,string id,float x,float y,float w,int limit)
        {
            Label(caption,x,y,w,14,Dim);
            Color c=GUI.GetNameOfFocusedControl()==id?Ice:Hairline;
            Box(x,y+24,w,43,Slate);Box(x,y+65,w,2,c);
            if(Mobile) return TouchField(caption,id,value,limit,new Rect(x,y+21,w,49));
            entry??=new GUIStyle(GUI.skin.textField){
                font=this.font,fontSize=18,fontStyle=FontStyle.Normal,alignment=TextAnchor.MiddleLeft,
                padding=new RectOffset(10,6,3,3),richText=false
            };
            entry.fontSize=ReadableSize(18);
            foreach(var state in new[]{entry.normal,entry.hover,entry.active,entry.focused}) {
                state.textColor=Paper; state.background=null;
            }
            GUI.SetNextControlName(id);
            GUI.skin.settings.cursorColor=Paper;
            GUI.skin.settings.selectionColor=new Color(.14f,.48f,.6f,.85f);
            var rect=new Rect(x,y+24,w,41);
            value=GUI.TextField(rect,value,limit,entry);
            if(PadClick(rect)) GUI.FocusControl(id);
            return value;
        }
        int Adjust(string label,int value,int min,int max,float x,float y)
        {
            Label(label,x,y+7,200,16,Paper);
            Box(x+204,y,188,39,Slate);
            if(Tab("−",x+204,y,48,false,39)) value--;
            Center(value.ToString(),x+250,y+6,91,17,Ice);
            if(Tab("+",x+344,y,48,false,39))value++;
            return Mathf.Clamp(value,min,max);
        }
        void NetworkPanel()
        {
            Box(0,-400,width,1520,new Color(.02f,.06f,.11f,.68f));
            float l=cx-492;
            Box(l-32,40,1048,640,Night);
            Box(l-32,40,1048,4,Ice);
            Heading(demo?"SALON DE DÉMONSTRATION":Online && LocalSeat!=null?roomName.ToUpperInvariant():"RÉSEAU LOCAL",l,61,36);
            if(Button(Online?Host?"Fermer le salon":"Déconnexion":"Retour",l+752,62,232,false,45)){
                LeaveRoom();return;
            }
            Box(l,127,984,1,Hairline);
            if(demo || Online && LocalSeat!=null) MembersPanel(l);
            else if(attempt!=null || Replica) Center("Connexion à "+address+"…",l,300,984,28,Ice);
            else SetupNetwork(l);
            if(errorText.Length>0)Center(errorText,l,630,984,16,Red);
        }
        void SetupNetwork(float l)
        {
            float x=l+522;
            if(Tab("HÉBERGER",l,144,210,setupHost,48)) {StopDiscovery(); setupHost=true;errorText="";}
            if(Tab("REJOINDRE",l+212,144,210,!setupHost,48)){setupHost=false;StartDiscovery(false);}
            screenName=Field("PSEUDO",screenName,"name",l,218,422,16);
            Box(l+471,159,1,446,Hairline);
            if(setupHost) {
                roomName=Field("NOM DU SALON",roomName,"room",l,305,422,24);
                portText=Field("PORT TCP",portText,"port",l,394,151,5);
                Label("Réseau Wi-Fi ou Ethernet",l+170,426,258,16,Dim);
                Label("RÈGLES DE LA SESSION",x,158,407,17,Ice);
                if(Button(duelSetting?"Duel express   /   3 victoires":"Battle royale",x,199,392))duelSetting=!duelSetting;
                if(!duelSetting){
                    capacity=Adjust("Places humaines",capacity,2,8,x,268);
                    botCount=Adjust("Bots maximum",botCount,0,10,x,320);
                    if(Button("Difficulté    /    "+(skill<1?"Détente":skill>1?"Expert":"Normale"),x,378,392))
                        skill=skill==1?1.45f:skill>1?.65f:1;
                    Label("12 pilotes maximum, bots compris.",x,498,435,15,Dim);
                } else {
                    Label("2 pilotes    /    aucun bot",x,282,435,19,Paper);
                    Label("Même équipement à Port Safran",x,326,435,17,Dim);
                    Label("Positions inversées à chaque manche",x,358,435,17,Dim);
                }
                if(Button("Construction    /    "+(structures?"Oui":"Non"),x,437,392)) structures=!structures;
                if(Button("CRÉER LE SALON",l,535,422,true,60)) HostRoom();
            } else {
                address=Field("IP DE L’HÔTE",address,"address",l,305,266,26);
                portText=Field("PORT",portText,"port",l+276,305,146,5);
                Label("Vous pouvez coller l’IP et le port ensemble.",l,389,436,15,Dim);
                if(Button("REJOINDRE",l,535,422,true,60))JoinRoom();
                Label("SALONS À PROXIMITÉ",x,156,246,15,Ice);
                if(Button("Actualiser",x+276,145,165,false,43)) StartDiscovery(false);
                if(foundRooms.Count==0) Label("Aucun salon détecté. Essayez l’IP directe.",x,224,445,16,Dim);
                if(Mobile && menuHeld && Event.current.type==EventType.Repaint &&
                   new Rect(x,209,452,365).Contains(GUIUtility.ScreenToGUIPoint(menuStart)))
                    scrollRooms.y=Mathf.Clamp(scrollRooms.y-menuDelta.y,0,Mathf.Max(0,foundRooms.Count*70-365));
                scrollRooms=GUI.BeginScrollView(new Rect(x,209,452,365),scrollRooms,new Rect(0,0,420,foundRooms.Count*70));
                int y=0;
                foreach(var room in foundRooms) {
                    if(Button(room.Value,0,y,420,false,39)) {
                        string[] pair=room.Key.Split(':');address=pair[0];portText=pair[1];GUI.FocusControl(null);
                    }
                    Label(room.Key,10,y+41,380,14,Dim);y+=70;
                }
                GUI.EndScrollView();
            }
        }
        void MembersPanel(float l)
        {
            float x=l+639;
            string endpoint=demo?"192.168.1.24:39770":Host?RoomAddress:address+":"+portText;
            Label(endpoint,l,145,312,21,Paper);
            if(Button("Copier",l+340,138,135,false,41)){GUIUtility.systemCopyBuffer=endpoint;errorText="";}
            int free=capacity-members.Count;
            Label(free<=0?"Complet":free==1?"1 place libre":free+" places libres",l+478,150,144,14,Ice,TextAnchor.MiddleRight);
            Label("PILOTE",l,201,294,14,Dim);Label("LATENCE",l+331,201,142,14,Dim);
            Label("STATUT",l+487,201,107,14,Dim);
            int i=0;
            foreach(var seat in members) {
                float y=229+46*i++;
                Box(l,y,619,41,seat.key==myKey?Slate:Ink);
                Label(seat.name,l+12,y+6,211,17,Paper);
                if(seat.key==0)Label("HÔTE",l+228,y+8,78,14,Gold);
                Label(seat.key==0?"—":seat.ping+" ms",l+331,y+7,110,15,Dim);
                Label(seat.ready?"PRÊT":"EN ATTENTE",l+487,y+7,126,14,seat.ready?Ice:Paper);
            }
            Box(x+9,145,1,451,Hairline);x+=40;
            Label(duelSetting?"DUEL EXPRESS":"BATTLE ROYALE",x,151,320,24,Paper);
            Label(members.Count+" / "+capacity+" joueurs   •   "+Bots+" bots",x,210,315,18,Ice);
            Label("Construction    "+(structures?"activée":"désactivée"),x,254,315,17,Paper);
            Label(duelSetting?"Premier à 3 victoires":"Difficulté    "+(skill<1?"Détente":skill>1?"Expert":"Normale"),x,295,312,16,Dim);
            if(countdown>=0) Center("DÉPART    "+Mathf.Max(0,Mathf.CeilToInt(countdown-Now)),x,381,304,29,Gold);
            else Center(CanLaunch?"Tous les pilotes sont prêts":members.Count<2?"En attente d’un pilote":"En attente des joueurs",x,386,303,16,Dim);
            if(Host || demo) {
                if(countdown>=0) {if(Button("Annuler le départ",x,514,304)) {countdown=-1;SyncRoom();}}
                else if(CanLaunch && Button("LANCER",x,514,304,true,58)) Launch();
            } else if(Button(LocalSeat.ready?"Annuler Prêt":"JE SUIS PRÊT",x,514,304,true,58))SetReady(!LocalSeat.ready);
        }
    }
}
