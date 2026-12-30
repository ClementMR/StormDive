using UnityEngine;
namespace Sillage
{
    [CreateAssetMenu(menuName="Sillage/Manche")]
    public sealed class MatchRules : ScriptableObject
    {
        [Range(1,30)] public int bots=11;
        [Range(.4f,2)] public float difficulty=1;
        public bool construction=true;
        public int seed=714;
        public bool fixedSeed;
        [Range(1,8)] public float simulationSpeed=1;
        public Weapon[] weapons;
        public LootTable loot;
        public Stage[] phases = {
            new(66,50,151,1), new(50,45,91,2.5f),
            new(40,38,43,5), new(33,34,11,9)
        };
        public float closure=32;
        [System.Serializable] public struct Stage
        {
            public float wait, duration, radius, damage;
            public Stage(float w,float d,float r,float hit) {wait=w; duration=d; radius=r; damage=hit;}
        }
    }
}