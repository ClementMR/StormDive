using NUnit.Framework;
using UnityEngine;

namespace Sillage.Tests
{
    public sealed class TouchTests
    {
        [TestCase(800,480,0,0)]
        [TestCase(1024,768,0,25)]
        [TestCase(1280,720,40,0)]
        [TestCase(2424,1080,80,40)]
        public void CommandesTactilesEnPaysage(int w,int h,int notch,int bar)
        {
            var root=new GameObject("Test tactile");
            root.SetActive(false);
            var rules=ScriptableObject.CreateInstance<MatchRules>();
            try {
                var game=root.AddComponent<SillageGame>();
                game.mode=ScreenMode.Play;
                game.rules=rules;
                var pilot=game.human=root.AddComponent<Pilot>();
                pilot.body=root.AddComponent<CharacterController>();
                var origin=game.FitHud(w,h,new Rect(notch,bar,w-notch,h-bar));
                Assert.That(origin.x,Is.EqualTo(notch).Within(.01f));
                Assert.That(origin.y,Is.GreaterThanOrEqualTo(bar-.01f));
                float span=Mathf.Max(1160,(w-2*notch)*720f/(h-2*bar));
                string Hit(float x,float y)=>game.TouchLayout(false,new Vector2(x,y));
                Assert.AreEqual("Vue",Hit(span/2,360));
                Assert.AreEqual("Stick",Hit(162,461));
                Assert.AreEqual("Feu",Hit(span-90,430));
                Assert.AreEqual("Pause",Hit(65,110));
                Assert.AreEqual("Carte",Hit(span-95,85));
                Assert.AreEqual("Outil",Hit(span/2-185,660));
                for(int i=1;i<=5;i++)
                    Assert.AreEqual("Case"+i,Hit(span/2-185+74*i,660));
                game.choice=0;
                Assert.AreEqual("Poser",Hit(span-90,430));
                Assert.AreEqual("Pivoter",Hit(span-90,320));
                game.choice=-1;
                pilot.onboard=true;
                Assert.AreEqual("Saut",Hit(span-128,515));
                pilot.onboard=false;
                pilot.diving=true;
                Assert.AreEqual("Saut",Hit(span-128,515));
                Assert.AreEqual("Vue",Hit(span-90,430));
            } finally {
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(rules);
            }
        }

        [Test]
        public void JoystickAndroidVersLeHautAvance()
        {
            Assert.AreEqual(Vector2.up,SillageGame.TouchMovement(new Vector2(0,-1)));
            Assert.AreEqual(Vector2.down,SillageGame.TouchMovement(new Vector2(0,1)));
            Assert.AreEqual(new Vector2(.5f,.5f),SillageGame.TouchMovement(new Vector2(.5f,-.5f)));
            Assert.AreEqual(Vector2.zero,SillageGame.TouchMovement(Vector2.zero));
        }
    }
}
