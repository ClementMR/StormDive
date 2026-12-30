using System;
using System.Collections;
using UnityEngine;

namespace Sillage
{
    // Diagnostic explicite, isolé sur 127.0.0.1. Aucun message de test sur le réseau.
    public sealed partial class SillageGame
    {
        bool testMode;
#if UNITY_EDITOR
        internal bool AllReady=>CanLaunch;
        internal bool CountingDown=>countdown>=0;
        internal int OccupiedSeats=>members.Count;
        internal void LaunchProbe()=>Launch();
        internal void OpenProbe(int testPort)
        {
            Home();
            automation=testMode=true;
            capacity=8;
            botCount=10;
            portText=testPort.ToString();
            HostRoom();
        }
#endif
        void CheckSessionArguments()
        {
            string[] args=Environment.GetCommandLineArgs();
            int i=Array.IndexOf(args,"-sd-test");
            if(i<0 || i+2>=args.Length)return;
            testMode=automation=true;
            Application.targetFrameRate=60;
            StartCoroutine(RunChecks(args[i+1]=="host",args[i+2]));
        }

        IEnumerator RunChecks(bool hosting,string number)
        {
            IEnumerator test=CheckSession(hosting,number);
            float deadline=Now+120;
            string failure=null;
            while(Now<deadline) {
                try {if(!test.MoveNext())break;}
                catch(Exception e){failure=e.ToString();break;}
                yield return null;
            }
            if(Now>=deadline)failure="Temps dépassé en manche "+serial+" · "+mode+" · "+errorText;
            if(failure!=null)Debug.LogError("LAN TEST FAILED · "+failure);
            else Debug.Log("LAN TEST OK · 7 manches · "+(hosting?"hôte":"client"));
            StopRoom();
            Application.Quit(failure==null?0:1);
        }

        static void Expect(bool ok,string check)
        {
            if(!ok)throw new InvalidOperationException(check);
        }

        // Les deux pilotes sont amenés sur une surface plane après le déploiement.
        void StageTest(bool duel)
        {
            var pad=Node("Essai",round).gameObject.AddComponent<BoxCollider>();
            Vector3 center=duel?Island.Landmarks[2]:Vector3.zero;
            center.y=70;
            pad.transform.position=center-Vector3.up*.5f;
            pad.size=new Vector3(80,1,80);
            if(!duel)roster[2].leaveAt=FlightTime;
            for(int i=0;i<2;i++) {
                var p=roster[i];
                p.body.enabled=false;
                p.onboard=p.gliding=p.diving=false;
                p.visual.gameObject.SetActive(true);
                p.transform.position=center+Vector3.up*.04f+Vector3.forward*((i==0?1:-1)*(duel?3:1.55f));
                p.vertical=0;
                p.body.enabled=true;
                if(!duel){
                    p.bag.Put(new Stack(serial==6?Items.Smoke:Items.Impulse,2));
                    p.Select(0);
                } else if(i==0){p.shield=0;p.hp=25;}
            }
            Physics.SyncTransforms();
            if(serial==4)SpawnDrop(center,new Stack(Items.Wood,77));
            if(serial==7)SpawnDrop(center,new Stack(Items.Crate,2));
        }

        void CompeteForLoot()
        {
            if(!Host || serial!=4 || remote[1]==null || remote[1].queue.Count==0)return;
            var (op,id,_)=remote[1].queue.Peek();
            if(op!=Order.Take || !lootIds.TryGetValue(id,out var item))return;
            Debug.Log($"LAN TEST · compétition #{id} · {human.pos} / {roster[1].pos} / {item.pos}");
            if(CanTake(human,item) && CanTake(roster[1],item))Take(human,item);
        }

        IEnumerator CheckSession(bool hosting,string number)
        {
            yield return null;
            Debug.Log($"PROFIL · {skin} {glider} {emote} / {sensitivity:F4} {volume:F4} {qwerty} {graphics}");
            if(Array.IndexOf(Environment.GetCommandLineArgs(),"-sd-fresh")>=0)
                Expect(skin==0 && glider==0 && emote==0 && sensitivity==.125f && volume==.72f && !qwerty && graphics==1,"Profil vierge");
            setupHost=hosting;portText=number;screenName=hosting?"Horizon":"Écume du Levant";
            SetMode(ScreenMode.Network);
            address="127.0.0.1";
            if(hosting){
                duelSetting=true;botCount=0;HostRoom();
                Expect(Host,errorText);
            } else {
                for(int n=0;n<10 && LocalSeat==null;n++) {
                    JoinRoom();
                    while(attempt!=null || Replica && LocalSeat==null)yield return null;
                    if(!Replica) {float retry=Now+.5f;while(Now<retry)yield return null;}
                }
                Expect(Replica,errorText);
            }
            int played=0;
            float previousSpawn=0;
            while(played<7) {
                while(!round) {
                    Expect(Online,errorText);
                    if(hosting) {
                        if(CanLaunch && countdown<0)Launch();
                    } else if(LocalSeat!=null && !LocalSeat.ready && countdown<0)SetReady(true);
                    yield return null;
                }
                while(Replica && !hasWorld)yield return null;
                played++;
                bool duel=played<=3;
                Expect(serial==played && DuelMode==duel && roster.Count==(duel?2:3),"Identité manche");
                Expect(human==roster[hosting?0:1] && ActiveGrenades==0 && ActiveTurbines==0,"Pilote local ou effet résiduel");
                Expect(FindObjectsByType<Camera>(FindObjectsSortMode.None).Length==1 &&
                    FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Length==1 &&
                    FindObjectsByType<SillageGame>(FindObjectsSortMode.None).Length==1,"Gestionnaires en double");
                if(duel && hosting) {
                    float dz=roster[0].pos.z-roster[1].pos.z;
                    Expect(dz*previousSpawn<=0 && Mathf.Abs(dz)>10,"Alternance des points de départ");
                    previousSpawn=dz;
                }
                Debug.Log($"LAN TEST · début {serial}, {roster.Count} pilotes, {drops.Count} objets");
                if(hosting)StageTest(duel);
                var host=roster[0];var client=roster[1];
                float next=0,peak=0;
                bool sent=false,observed=false,shared=false,cloud=false,turbine=false;
                while(!Finished){
                    Expect(Online && round && elapsed<10,"Manche "+serial+" interrompue · "+errorText);
                    if(!hosting && elapsed>.5f && Now>=next) {
                        next=Now+.22f;
                        if(duel) {
                            yaw=-6.9f;human.pitch=4.5f;
                            Send(Order.Fire);
                        } else if(serial==4 && !sent) {
                            var item=drops.Find(d=>d.stack.item==Items.Wood && d.stack.count==77);
                            if(item && CanTake(human,item)){Send(Order.Take,item.netId,-1);sent=true;}
                        } else if(serial==7 && !sent) {
                            var chest=drops.Find(d=>d.Turbine && CanTake(human,d));
                            if(chest) {
                                Send(Order.Turbine,chest.netId,1);
                                Send(Order.Turbine,chest.netId,0);
                                sent=true;
                            }
                        } else if(serial>=5 && !sent) {
                            yaw=0;human.pitch=80;
                            Send(Order.Throw); Send(Order.Throw);
                            sent=true;
                        }
                    }
                    if(serial==4 && !shared && host.bag.materials==107)
                        shared=client.bag.materials==30 && !drops.Exists(d=>d.stack.item==Items.Wood && d.stack.count==77);
                    if(serial==5 && elapsed>1)peak=Mathf.Max(peak,client.pos.y-70);
                    if(serial==7 && ActiveTurbines==1 && host.gliding && client.gliding &&
                        host.pos.y>72 && client.pos.y>72 && client.bag.Find(Items.Shield)>=0 &&
                        client.bag.Find(Items.Smoke)<0)turbine=true;
                    if(serial==6 && canisters.Exists(c=>c.burst && c.item==Items.Smoke && SmokeBetween(c.point,client.Eye)))cloud=true;
                    if(!duel && hosting) {
                        if(elapsed>=2.8f && host.alive)host.Hurt(300,client,true,Cause.Shot,0);
                        if(mode==ScreenMode.Result && survivors==2 && !observed) {
                            skipDeath=true;NextObserver();SetMode(ScreenMode.Spectate);
                            Expect(observer==client,"Cible spectateur");
                            observed=true;
                        }
                        if(elapsed>4.1f && observed) {
                            Expect(mode==ScreenMode.Spectate && observer.alive,"Suivi spectateur");
                            roster[2].Hurt(300,null,true,Cause.Storm);
                        }
                    }
                    yield return null;
                }
                Expect(DeathOf(host)?.killer==1 && DeathOf(host)?.cause==Cause.Shot &&
                    Placement(host)==roster.Count && Placement(client)==1 && client.kills==1 &&
                    survivors==1 && history.Count==roster.Count-1,"Classement ou élimination");
                if(duel)Expect(wins[1]==serial && wins[0]==0 && client.rounds<client.gun.capacity,"Tir et score duel");
                else {
                    Expect(Placement(roster[2])==2 && (!hosting||observed),"Suivi après élimination");
                    if(serial==4)Expect(shared,"Deux ramassages");
                    if(serial==5 || serial==6)Expect(client.rounds==1,"Consommation grenade");
                    if(serial==5)Expect(peak>1.0f,"Impulsion manquante");
                    if(serial==6)Expect(cloud,"Fumée absente");
                    if(serial==7)Expect(turbine,"Ascendance partagée ou butin");
                }
                string detail=duel?"duel "+DuelScore:serial==4?"ramassage unique "+shared:
                    serial==5?$"impulsion {peak:F2} m":serial==6?"fumée "+cloud:"ascendance partagée "+turbine;
                Debug.Log($"LAN TEST · fin {serial} · places {Placement(host)} / {Placement(client)} · {detail}"+
                    (hosting && !duel?" · spectateur "+observed:""));
                if(hosting){
                    float wait=Now+.75f;
                    while(Now<wait)yield return null;
                    if(serial<3)Rematch();
                    else {
                        if(serial==3){duelSetting=false;capacity=4;botCount=1;}
                        BackToRoom();
                    }
                }
                while(round)yield return null;
            }
            if(hosting) {
                while(members.Count>1)yield return null;
                Debug.Log("LAN TEST · départ client");
                while(members.Count<2)yield return null;
                float wait=Now+.7f;while(Now<wait)yield return null;
                LeaveRoom();
            } else {
                LeaveRoom();
                float wait=Now+.6f;while(Now<wait)yield return null;
                StartDiscovery(false);
                while(!foundRooms.ContainsKey("127.0.0.1:"+number))yield return null;
                Debug.Log("LAN TEST · découverte UDP locale");
                JoinRoom();
                while(LocalSeat==null)yield return null;
                while(Online)yield return null;
                Expect(errorText=="L’hôte a fermé la session." && mode==ScreenMode.Network,"Fermeture de l’hôte");
            }
        }
    }
}
