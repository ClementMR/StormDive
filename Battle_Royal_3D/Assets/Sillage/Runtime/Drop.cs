using UnityEngine;
namespace Sillage
{
    public sealed class Drop : MonoBehaviour
    {
        public Stack stack;
        public bool Turbine=>stack.item==Items.Crate && stack.count==2;
        internal int netId;
        public Vector3 pos=>transform.position;
        public void Init(Stack value,Weapon[] weapons)
        {
            stack=value;
            var model=PilotVisual.Prop(Items.Model(stack.item,weapons));
            model.transform.SetParent(transform,false);
            if(value.item==Items.Crate) return;
            if(Items.Grenade(value.item)) model.transform.localScale=Vector3.one*1.65f;
            if(value.item>=0) {
                model.transform.localRotation=Quaternion.Euler(0,57,90);
                var part=model.GetComponentInChildren<MeshFilter>();
                model.transform.localPosition=Vector3.up*part.sharedMesh.bounds.extents.x;
            } else model.transform.localRotation=Quaternion.Euler(0,25,0);
        }
    }
}
