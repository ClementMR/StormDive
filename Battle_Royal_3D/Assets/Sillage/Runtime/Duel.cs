using UnityEngine;
using UnityEngine.InputSystem;
namespace Sillage
{
    public class Duel : MonoBehaviour
    {
        public Pilot player, bot;
        public Camera lens;
        public bool auto;
        GameObject arena;
        float yaw, start;
        public int result;
        public void Begin()
        {
            if (arena) { arena.SetActive(false); Destroy(arena); }
            arena=new GameObject("Duel");
            arena.transform.SetParent(transform);
            var sand=Palette.Solid(new Color(.82f,.7f,.45f));
            Palette.Box(arena.transform,Vector3.down,new Vector3(70,2,70),sand,true);
            Palette.Box(arena.transform,new Vector3(6,0,7),new Vector3(6,2,6),sand,true).transform.rotation=Quaternion.Euler(0,0,16);
            Palette.Box(arena.transform,new Vector3(-3,1,5),new Vector3(3,2,1),sand,true);
            var weapon=ScriptableObject.CreateInstance<Weapon>(); weapon.Defaults(0);
            player=Spawn(Vector3.up*.05f,weapon,true);
            bot=Spawn(Vector3.up*.05f+Vector3.forward*14,weapon,false);
            bot.transform.rotation=Quaternion.Euler(0,180,0);
            lens=new GameObject("Caméra duel").AddComponent<Camera>();
            lens.transform.SetParent(arena.transform);
            result=0; start=Time.time; yaw=0;
            Physics.SyncTransforms();
        }
        Pilot Spawn(Vector3 p,Weapon w,bool human)
        {
            var a=new GameObject(human?"Pilote":"Rival").AddComponent<Pilot>();
            a.transform.SetParent(arena.transform);
            a.Setup(p,w,human); return a;
        }
        void Update()
        {
            if (!arena || result!=0) return;
            var k=Keyboard.current; var m=Mouse.current;
            if (!auto && k!=null && m!=null) {
                yaw+=m.delta.ReadValue().x*.12f;
                player.pitch=Mathf.Clamp(player.pitch-m.delta.ReadValue().y*.12f,-70,80);
                player.transform.rotation=Quaternion.Euler(0,yaw,0);
                var dir=new Vector3(k.dKey.ReadValue()-k.aKey.ReadValue(),0,k.wKey.ReadValue()-k.sKey.ReadValue());
                player.Walk(player.transform.rotation*dir.normalized*6,k.spaceKey.wasPressedThisFrame);
                if (m.leftButton.isPressed) player.Fire(lens.ViewportPointToRay(new Vector2(.5f,.5f)));
            }
            lens.transform.rotation=Quaternion.Euler(player.pitch,yaw,0);
            lens.transform.position=player.Eye+lens.transform.rotation*new Vector3(.64f,.18f,-3);
            bot.transform.LookAt(new Vector3(player.transform.position.x,bot.transform.position.y,player.transform.position.z));
            if(Time.time-start>.55f) bot.Fire(new Ray(bot.Eye,(player.Eye-bot.Eye).normalized));
            if (!bot.alive || !player.alive) result=player.alive?1:-1;
        }
        void OnGUI()
        {
            if (!arena || auto) return;
            GUI.Label(new Rect(Screen.width/2-3,Screen.height/2-9,24,24),"+");
            GUI.Label(new Rect(30,40,300,40),result==0?player.hp+" PV     "+player.rounds:result>0?"Victoire":"Défaite");
            if (result!=0 && GUI.Button(new Rect(30,90,120,40),"Rejouer")) Begin();
        }
    }
}

