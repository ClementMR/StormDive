using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace Sillage
{
    public sealed partial class SillageGame
    {
        sealed class Seat
        {
            public int key,skin,wing,ping;
            public string name;
            public bool ready;
            public void Write(BinaryWriter w) {
                w.Write(key); w.Write(name); w.Write(skin);w.Write(wing);w.Write(ping);w.Write(ready);
            }
            public static Seat Read(BinaryReader r) => new Seat {key=r.ReadInt32(),name=Wire.Clean(r.ReadString(),16),
                skin=r.ReadInt32(),wing=r.ReadInt32(),ping=r.ReadInt32(),ready=r.ReadBoolean()};
        }

        public bool Online => listener!=null || server!=null;
        public bool Host => listener!=null;
        public bool Replica => server!=null;
        public bool Finished { get; private set; }
        public int humans {get;private set;}=1;
        public string NameOf(Pilot p)=>p && p.index>=0 && p.index<players.Length?players[p.index].name:p?Callsign(p):"";
        public int SeatKey(Pilot p)=>p.index<players.Length?players[p.index].key:-(p.index+1);
        int LocalIndex=>Array.FindIndex(players,a=>a.key==myKey);
        readonly List<Seat> members=new();
        Seat[] players=Array.Empty<Seat>();
        int myKey,nextKey,serial,capacity=4,botCount=10;
        bool structures=true;
        float skill=1;
        string screenName="Pilote",roomName="Île du Levant",address="",portText="39770",errorText="",localIP="";
        int port;
        bool setupHost=true;
        float countdown=-1, nextLobby, nextSync, connectedAt, nextPing;
        TcpListener listener;
        readonly List<Peer> clients=new();
        Peer server;
        TcpClient connecting;
        Task attempt;
        MatchRules offline;
        const int DiscoveryPort=39769;
        UdpClient discovery;
        readonly Dictionary<string,string> foundRooms=new();
        bool CanLaunch=>members.Count>=2 && members.All(m=>m.ready) && members.Count<=capacity;
        static float Now=>Time.realtimeSinceStartup;
        Seat LocalSeat=>members.Find(a=>a.key==myKey);
        string RoomAddress=>localIP+":"+port;
        int Bots=>duelSetting?0:Mathf.Min(botCount,12-members.Count);

        void OpenLan()
        {
            errorText="";
            screenName=PlayerPrefs.GetString("stormdive.nick","Pilote");
            SetMode(ScreenMode.Network);
        }
        bool PrepareAddress()
        {
            errorText="";
            screenName=Wire.Clean(screenName,16);roomName=Wire.Clean(roomName,24);
            if(screenName.Length==0){errorText="Saisissez un pseudo.";return false;}
            if(!int.TryParse(portText,out port) || port<1024 || port>65535) {
                errorText="Port attendu entre 1024 et 65535.";return false;
            }
            if(!testMode) {PlayerPrefs.SetString("stormdive.nick",screenName);PlayerPrefs.Save();}
            return true;
        }
        static string LocalIP()
        {
            try {
                var ip=Dns.GetHostAddresses(Dns.GetHostName()).FirstOrDefault(a=>Wire.Local(a)&&!IPAddress.IsLoopback(a));
                return ip?.ToString()??"127.0.0.1";
            } catch(SocketException){return "127.0.0.1";}
        }
        void HostRoom()
        {
            if(Online || !PrepareAddress())return;
            if(duelSetting)capacity=2;
            Array.Clear(wins,0,wins.Length);leg=0;
            if(roomName.Length==0){errorText="Donnez un nom au salon.";return;}
            StopDiscovery();
            try {
                listener=new TcpListener(testMode?IPAddress.Loopback:IPAddress.Any,port);
                listener.ExclusiveAddressUse=true;
                listener.Start(10);
            } catch(SocketException) {
                listener?.Stop();listener=null;errorText="Port occupé ou indisponible. Choisissez un autre port.";return;
            }
            localIP=testMode?"127.0.0.1":LocalIP();myKey=0;nextKey=1;
            members.Add(new Seat{key=0,name=screenName,ready=true,skin=skin,wing=glider});
            StartDiscovery(true);
            SetMode(ScreenMode.Network);
            Debug.Log("LAN · salon ouvert");
        }
        void JoinRoom()
        {
            if(Online || attempt!=null)return;
            int colon=address.IndexOf(':');
            if(colon>=0){portText=address.Substring(colon+1).Trim();address=address.Substring(0,colon).Trim();}
            if(!PrepareAddress())return;
            if(!Wire.Address(address,out var ip)){errorText="Adresse IPv4 locale incorrecte.";return;}
            StopDiscovery();
            connecting=new TcpClient(AddressFamily.InterNetwork);
            connectedAt=Now;
            try {attempt=connecting.ConnectAsync(ip,port);}
            catch(SocketException){Failure("Hôte inaccessible. Vérifiez l’adresse et le port.");}
        }
        void CompleteJoin()
        {
            if(!attempt.IsCompleted && Now-connectedAt<7)return;
            if(!attempt.IsCompletedSuccessfully) {
                _=attempt.Exception;
                Failure(Now-connectedAt>=7?"Délai de connexion dépassé.":"Salon introuvable. Vérifiez l’adresse et le port.");
                return;
            }
            server=new Peer(connecting);
            connecting=null;attempt=null;myKey=-1;
            server.Send(Wire.Frame(Message.Hello,w=>{
                w.Write(Wire.Version);w.Write(screenName);w.Write(skin);w.Write(glider);
            }));
        }
        void Broadcast(byte[] data,bool optional=false)
        {
            foreach(var peer in clients)if(peer.key>=0)peer.Send(data,optional);
        }
        void SyncRoom()
        {
            if(!Host || round)return;
            if(!CanLaunch)countdown=-1;
            nextLobby=Now+.45f;
            Broadcast(Wire.Frame(Message.Room,w=>{
                w.Write(roomName);w.Write(capacity);w.Write(botCount);w.Write(skill);w.Write(structures);w.Write(duelSetting);
                w.Write(countdown<0?-1:Mathf.Max(0,countdown-Now));w.Write(members.Count);
                foreach(var m in members)m.Write(w);
            }));
        }
        void Reject(Peer peer,string reason)
        {
            peer.Finish(Wire.Frame(Message.Error,w=>w.Write(reason)));
        }
        void HostMessage(Peer peer,Message kind,BinaryReader r)
        {
            if(peer.key<0) {
                if(kind!=Message.Hello || r.ReadInt32()!=Wire.Version) {Reject(peer,"Version incompatible. Installez la même version de STORMDIVE.");return;}
                if(round || countdown>=0){Reject(peer,"Une manche est déjà en cours.");return;}
                if(members.Count>=capacity){Reject(peer,"Ce salon est complet.");return;}
                string nick=Wire.Clean(r.ReadString(),16);
                if(nick.Length==0){Reject(peer,"Pseudo incorrect.");return;}
                if(members.Any(m=>m.name.Equals(nick,StringComparison.OrdinalIgnoreCase))) nick=nick.Substring(0,Mathf.Min(10,nick.Length))+" "+nextKey;
                peer.key=nextKey++;
                members.Add(new Seat{key=peer.key,name=nick,skin=Mathf.Clamp(r.ReadInt32(),0,3),wing=Mathf.Clamp(r.ReadInt32(),0,3)});
                peer.Send(Wire.Frame(Message.Welcome,w=>w.Write(peer.key)));
                SyncRoom();return;
            }
            var member=members.Find(a=>a.key==peer.key);
            switch(kind) {
                case Message.Pong: member.ping=Mathf.Clamp(Mathf.RoundToInt((Now-r.ReadSingle())*1000),0,9999);break;
                case Message.Ready: if(!round){member.ready=r.ReadBoolean();SyncRoom();}break;
                case Message.Input:
                    if(round && !Finished && r.ReadInt32()==serial)ReceiveControls(peer,r);
                    break;
                case Message.Quit: peer.Dispose();break;
                default:throw new InvalidDataException();
            }
        }
        void ClientMessage(Peer peer,Message kind,BinaryReader r)
        {
            switch(kind) {
                case Message.Error:Failure(Wire.Clean(r.ReadString(),110));break;
                case Message.Quit:Failure("L’hôte a fermé la session.");break;
                case Message.Welcome:myKey=r.ReadInt32();break;
                case Message.Ping:float echo=r.ReadSingle();peer.Send(Wire.Frame(Message.Pong,w=>w.Write(echo)));break;
                case Message.Room:
                    roomName=Wire.Clean(r.ReadString(),24);capacity=Mathf.Clamp(r.ReadInt32(),2,8);
                    botCount=Mathf.Clamp(r.ReadInt32(),0,10);skill=Mathf.Clamp(r.ReadSingle(),.4f,2);
                    structures=r.ReadBoolean();duelSetting=r.ReadBoolean();float delay=r.ReadSingle();countdown=delay<0?-1:Now+delay;
                    members.Clear();int count=r.ReadInt32();
                    if(count<1||count>capacity)throw new InvalidDataException();
                    for(int i=0;i<count;i++)members.Add(Seat.Read(r));
                    if(LocalSeat==null)throw new InvalidDataException();
                    break;
                case Message.Begin:
                    serial=r.ReadInt32();int matchSeed=r.ReadInt32();leg=r.ReadInt32();
                    if(round||members.Count<2)throw new InvalidDataException();
                    BeginLan(matchSeed);break;
                case Message.World: if(round && r.ReadInt32()==serial)ReadWorld(r);break;
                case Message.Return:ReturnToLobby();break;
                default:throw new InvalidDataException();
            }
        }
        void DropPeer(Peer peer)
        {
            clients.Remove(peer);peer.Dispose();
            if(peer.key<0)return;
            members.RemoveAll(m=>m.key==peer.key);
            if(!round){countdown=-1;Array.Clear(wins,0,wins.Length);leg=0;SyncRoom();return;}
            int i=Array.FindIndex(players,a=>a.key==peer.key);
            if(i>=0 && !Finished && roster[i].alive)roster[i].Hurt(300,null,true,Cause.Disconnect);
        }

        void SetReady(bool ready)
        {
            if(Replica && LocalSeat!=null)server.Send(Wire.Frame(Message.Ready,w=>w.Write(ready)));
        }
        void Launch()
        {
            if(!Host || !CanLaunch || countdown>=0 || round)return;
            countdown=Now+3;SyncRoom();
        }
        void BeginLan(int matchSeed)
        {
            countdown=-1;
            players=members.ToArray();humans=players.Length;
            offline=rules;
            rules=Instantiate(offline);
            rules.bots=Bots;rules.difficulty=skill;rules.construction=structures;
            rules.fixedSeed=true;rules.seed=matchSeed;speed=1;
            StartRound();
            nextSync=0;
        }
        void ReturnToLobby()
        {
            ClearRound();
            RestoreSolo();
            foreach(var m in members)m.ready=m.key==0;
            SetMode(ScreenMode.Network);
        }
        void RestoreSolo()
        {
            if(offline){Destroy(rules);rules=offline;offline=null;speed=rules.simulationSpeed;}
            humans=1;players=Array.Empty<Seat>();countdown=-1;
        }
        public void BackToRoom()
        {
            if(!Host || !Finished)return;
            Array.Clear(wins,0,wins.Length);leg=0;
            Broadcast(Wire.Frame(Message.Return));ReturnToLobby();SyncRoom();
        }
        void StopRoom()
        {
            var quit=Wire.Frame(Message.Quit);
            server?.Finish(quit);
            server=null;connecting?.Close();connecting=null;attempt=null;
            foreach(var c in clients)c.Finish(quit);
            clients.Clear();members.Clear();listener?.Stop();listener=null;StopDiscovery();
        }
        public void LeaveRoom()
        {
            StopRoom();ResetSessionStats();RestoreSolo();Home();
        }
        void Failure(string text)
        {
            LeaveRoom();errorText=text;SetMode(ScreenMode.Network);
            Debug.Log("LAN · "+text);
        }
        void TickNetwork()
        {
            if(discovery!=null)PollDiscovery();
            if(attempt!=null)CompleteJoin();
            if(Host) {
                for(int n=0;n<4 && listener.Pending();n++) {
                    var c=listener.AcceptTcpClient();
                    if(clients.Count>=16 || !Wire.Local(((IPEndPoint)c.Client.RemoteEndPoint).Address)){c.Close();continue;}
                    clients.Add(new Peer(c));
                }
                for(int i=clients.Count-1;i>=0;i--) {
                    var peer=clients[i];
                    try {
                        peer.Read(true,HostMessage);
                        if(!peer.socket.Connected || peer.key<0 && Now-peer.seen>6)DropPeer(peer);
                    } catch(Exception){DropPeer(peer);}
                }
                if(Now>=nextPing) {Broadcast(Wire.Frame(Message.Ping,w=>w.Write(Now)));nextPing=Now+.85f;}
                if(!round && Now>=nextLobby)SyncRoom();
                if(!round && countdown>=0 && Now>=countdown && CanLaunch) {
                    serial++;int matchSeed=Environment.TickCount;
                    SyncRoom();
                    Broadcast(Wire.Frame(Message.Begin,w=>{w.Write(serial);w.Write(matchSeed);w.Write(leg);}));
                    BeginLan(matchSeed);
                }
            } else if(Replica) {
                try {server.Read(false,ClientMessage);}
                catch(TimeoutException){Failure("Délai dépassé. L’hôte ne répond plus.");}
                catch(Exception e) {
                    if(Replica) { Debug.Log("LAN · "+e.Message);Failure("Connexion à l’hôte interrompue."); }
                }
            }
        }
        void StopDiscovery(){discovery?.Close();discovery=null;}
        const string Probe="STORMDIVE/2002?";
        void StartDiscovery(bool hosting)
        {
            StopDiscovery();foundRooms.Clear();
            try {
                int service=testMode?port:DiscoveryPort;
                discovery=new UdpClient(new IPEndPoint(testMode?IPAddress.Loopback:IPAddress.Any,hosting?service:0));
                if(hosting)return;
                discovery.EnableBroadcast=true;
                var data=Encoding.UTF8.GetBytes(Probe);
                if(!testMode)discovery.Send(data,data.Length,new IPEndPoint(IPAddress.Broadcast,service));
                discovery.Send(data,data.Length,new IPEndPoint(IPAddress.Loopback,service));
                errorText="";
            } catch(SocketException) {StopDiscovery();errorText="Découverte indisponible. La connexion par IP reste possible.";}
        }
        void PollDiscovery()
        {
            try {
                for(int i=0;i<8 && discovery.Available>0;i++) {
                    IPEndPoint ep=null;
                    var bytes=discovery.Receive(ref ep);
                    if(bytes.Length>180 || !Wire.Local(ep.Address))continue;
                    string msg=Encoding.UTF8.GetString(bytes);
                    if(Host && msg==Probe && !round) {
                        var answer=Encoding.UTF8.GetBytes(Probe+"|"+port+"|"+roomName+"|"+members.Count+" / "+capacity);
                        discovery.Send(answer,answer.Length,ep);
                    } else if(!Online && foundRooms.Count<24) {
                        var a=msg.Split('|');
                        if(a.Length==4 && a[0]==Probe && ushort.TryParse(a[1],out var number))
                            foundRooms[ep.Address+":"+number]=Wire.Clean(a[2],24)+"   "+Wire.Clean(a[3].Replace("/","sur"),12);
                    }
                }
            } catch(SocketException){StopDiscovery();}
        }
    }
}
