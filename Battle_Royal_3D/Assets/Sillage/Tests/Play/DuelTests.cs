using UnityEngine;
using UnityEngine.TestTools;
using NUnit.Framework;
using System.Collections;
using Sillage;
public class DuelTests
{
    [UnityTest]
    public IEnumerator DuelVictoirePuisDefaite()
    {
        var duel=new GameObject().AddComponent<Duel>(); duel.auto=true; duel.Begin();
        yield return null;
        for(int i=0;i<80 && duel.result==0;i++) {
            duel.player.Fire(new Ray(duel.player.Eye-Vector3.up*.38f,Vector3.forward));
            yield return new WaitForSeconds(.12f);
        }
        Assert.AreEqual(1,duel.result);
        Assert.Less(duel.player.hp,100);
        duel.Begin();
        yield return new WaitForSeconds(3);
        Assert.AreEqual(-1,duel.result);
        Object.Destroy(duel.gameObject);
    }
}
