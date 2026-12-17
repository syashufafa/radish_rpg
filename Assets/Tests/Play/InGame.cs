using NUnit.Framework;
using UnityEngine;
using System.Collections;
using UnityEngine.TestTools;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

public class InGame {
    [UnityTest] public IEnumerator KeyboardJourney(){
        GardenGame.IsolatedTest=true;
        var prior=InputSystem.settings.updateMode;
        var focus=InputSystem.settings.backgroundBehavior;
        InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
        var editorFocus=InputSystem.settings.editorInputBehaviorInPlayMode;
        InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
        InputSystem.settings.updateMode=InputSettings.UpdateMode.ProcessEventsManually;
        var keyboard=InputSystem.AddDevice<Keyboard>();
        var camera=new GameObject("Test Camera",typeof(Camera));
        camera.tag="MainCamera";
        var root=new GameObject("Test Garden");
        try{
            var game=root.AddComponent<GardenGame>();
            yield return null;
            game.enabled=false;
            Assert.AreEqual("Title",game.CurrentPage);
            foreach(Key k in new[]{Key.Enter,Key.F,Key.Enter,Key.B,Key.Escape,Key.I,Key.Escape,Key.M,Key.Escape}){
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(k));
                InputSystem.Update();
                Assert.IsTrue(keyboard[k].wasPressedThisFrame,k.ToString());
                game.SendMessage("Update");
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                InputSystem.Update();
                yield return null;
                string expected=k==Key.F?"Talk":k==Key.B?"Friends":k==Key.I?"Bag":k==Key.M?"Map":"Play";
                Assert.AreEqual(expected,game.CurrentPage,k.ToString());
            }
            var before=game.Feet;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.D,Key.Space));
            InputSystem.Update();game.SendMessage("Update");
            Assert.Greater(game.Feet.x,before.x);
        }finally{
            InputSystem.RemoveDevice(keyboard);
            InputSystem.settings.updateMode=prior;
            InputSystem.settings.backgroundBehavior=focus;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode=editorFocus;
#endif
            GardenGame.IsolatedTest=false;Object.Destroy(root);Object.Destroy(camera);
        }
    }
    [UnityTest] public IEnumerator AttackAndLoot(){
        var b=Resources.Load<Almanac>("Book");Assert.IsNotNull(b);
        var s=new Journey();var f=new Field(s,b);f.pos=f.mobs[0].pos+Vector2.left;
        for(int i=0;i<160;i++){f.Tick(.02f,Vector2.zero);if(i%10==0)yield return null;}
        Assert.IsFalse(f.mobs[0].Alive);Assert.Greater(s.bag.Count,0);Assert.Greater(s.level,1);
    }
    [UnityTest] public IEnumerator DodgeAndWorld(){
        var b=Resources.Load<Almanac>("Book");var s=new Journey();var f=new Field(s,b);
        f.Use(0,Vector2.left);
        for(int i=0;i<60;i++){f.Tick(.02f,Vector2.left);yield return null;}
        Assert.GreaterOrEqual(f.pos.x,-14.6f);Assert.Less(f.safe,.001f);
    }
}
