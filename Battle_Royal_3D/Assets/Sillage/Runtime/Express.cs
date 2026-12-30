using UnityEngine;
namespace Sillage
{
    public sealed partial class SillageGame
    {
        int leg;
        readonly int[] wins=new int[2];
        public bool DuelMode=>Online && duelSetting;
        public bool SeriesWon=>wins[0]>=3 || wins[1]>=3 || members.Count<2;
        public string DuelScore=>wins[0]+"  –  "+wins[1];
        public void Rematch()
        {
            if(!Host || !Finished || !DuelMode || SeriesWon)return;
            Broadcast(Wire.Frame(Message.Return));
            ReturnToLobby();
            leg++;
            foreach(var m in members)m.ready=true;
            Launch();
        }
        void Arena()
        {
            rules.phases=new[]{new MatchRules.Stage(55,75,1,12)};
            zone.Restrict(Island.Landmarks[2]);
            ship.gameObject.SetActive(false);
            for(int i=0;i<2;i++){
                var p=roster[i];
                int sign=(i+leg)%2==0?1:-1;
                Vector3 goal=Island.Landmarks[2]+Vector3.forward*sign*16;
                Vector3 position=Reachable(goal,6);
                if(float.IsNaN(position.x))position=goal;
                p.onboard=false;p.transform.position=position+Vector3.up*.08f;
                p.transform.rotation=Quaternion.Euler(0,sign==1?180:0,0);
                p.body.enabled=true;p.visual.gameObject.SetActive(true);
                p.bag.Put(new Stack(0,rules.weapons[0].capacity));
                if(rules.weapons.Length>1)p.bag.Put(new Stack(1,rules.weapons[1].capacity));
                p.bag.Put(new Stack(Items.Frag,1));p.bag.Put(new Stack(Items.Smoke,1));p.bag.Put(new Stack(Items.Impulse,1));
                p.bag.ammo=80;p.shield=50;p.Select(0);p.pitch=0;
            }
            yaw=human.transform.eulerAngles.y;
            Notify("DUEL EXPRESS   /   "+DuelScore);
        }
    }
}
