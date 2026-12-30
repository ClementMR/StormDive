using UnityEngine;

namespace Sillage
{
    [CreateAssetMenu(menuName = "Sillage/Arme")]
    public sealed class Weapon : ScriptableObject
    {
        public string title;
        [Range(0, 2)] public int model;
        public float damage = 18, interval = .115f, spread = 1.35f, range = 105, kick = 1, reload = 1.85f;
        public int capacity = 28, pellets = 1;
        public bool automatic = true;

        public void Defaults(int i)
        {
            model = i;
            title = new[] { "Alizé", "Ressac", "Mistral" }[i];
            if (i == 1) {
                damage = 13; interval = .91f; spread = 5; range = 31; kick = 4;
                reload = 2.45f; capacity = 6; pellets = 9; automatic = false;
            }
            if (i == 2) {
                damage = 66; interval = .86f; spread = .3f; range = 210; kick = 3.2f;
                reload = 2.15f; capacity = 8; automatic = false;
            }
        }
    }
}