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
            foreach(Key k in new[]{Key.Enter,Key.F,Key.Enter,Key.B,Key.Escape,Key.I,Key.Escape,Key.M,Key.Escape,Key.K,Key.Escape,Key.J,Key.Escape,Key.V}){
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(k));
                InputSystem.Update();
                Assert.IsTrue(keyboard[k].wasPressedThisFrame,k.ToString());
                game.SendMessage("Update");
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                InputSystem.Update();
                yield return null;
                string expected=k==Key.K?"Skills":k==Key.J?"Routes":k==Key.F?"Talk":k==Key.B?"Friends":k==Key.I?"Bag":k==Key.M?"Map":"Play";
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
    [UnityTest] public IEnumerator MultiTouchAndPause(){
        var old=InputSystem.settings.updateMode;
        var focus=InputSystem.settings.backgroundBehavior;
        InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
        var previous=InputSystem.settings.editorInputBehaviorInPlayMode;
        InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
        InputSystem.settings.updateMode=InputSettings.UpdateMode.ProcessEventsManually;
        var screen=InputSystem.AddDevice<Touchscreen>();
        var camera=new GameObject("Mobile Camera",typeof(Camera));camera.tag="MainCamera";
        var root=new GameObject("Mobile Garden");GardenGame.IsolatedTest=true;
        try{
            var game=root.AddComponent<GardenGame>();game.enabled=false;
            game.SendMessage("Begin",false);game.SendMessage("Action",27);
            var flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
            var field=(Field)typeof(GardenGame).GetField("g",flags).GetValue(game);
            var hud=(Paper)typeof(GardenGame).GetField("ui",flags).GetValue(game);
            foreach(float aspect in new[]{16f/9,2,19.5f/9,20f/9,1.2f}){
                var safe=new Rect(86,36,900*aspect,900);
                hud.Begin(safe);
                Assert.GreaterOrEqual(hud.W,1439.99f);Assert.GreaterOrEqual(hud.H,809.99f);
                Assert.Less(Vector2.Distance(hud.Convert(safe.max),new Vector2(hud.W,0)),.01f);
            }
            hud.Begin();
            void Finger(int id,float x,float y,UnityEngine.InputSystem.TouchPhase phase){
                var p=new Vector2(Screen.safeArea.xMin+x*hud.scale,Screen.safeArea.yMax-y*hud.scale);
                InputSystem.QueueStateEvent(screen,new TouchState{touchId=id,position=p,phase=phase});
            }
            var start=game.Feet;
            var down=UnityEngine.InputSystem.TouchPhase.Began;
            Finger(1,218,hud.H-146,down);
            Finger(2,hud.W-664,hud.H-89,down);
            Finger(3,hud.W-64,hud.H-89,down);
            InputSystem.Update();game.SendMessage("Update");
            Assert.Greater(game.Feet.x,start.x);Assert.Greater(field.waits[0],0);Assert.Greater(field.dash,0);
            Finger(1,385,hud.H-146,UnityEngine.InputSystem.TouchPhase.Moved);
            InputSystem.Update();game.SendMessage("Update");Assert.Greater(field.motion.x,.9f);
            Finger(1,385,hud.H-146,UnityEngine.InputSystem.TouchPhase.Ended);
            InputSystem.Update();game.SendMessage("Update");Assert.AreEqual(Vector2.zero,field.motion);
            game.SendMessage("OnApplicationPause",true);Assert.AreEqual("Pause",game.CurrentPage);
            game.SendMessage("Begin",true);Assert.AreEqual("Play",game.CurrentPage);
            Assert.Less(Vector2.Distance(game.Feet,field.pos),.01f);
            yield return null;
        }finally{
            InputSystem.RemoveDevice(screen);InputSystem.settings.updateMode=old;
            InputSystem.settings.backgroundBehavior=focus;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode=previous;
#endif
            GardenGame.IsolatedTest=false;Object.Destroy(root);Object.Destroy(camera);
        }
    }
    [UnityTest] public IEnumerator DodgeAndWorld(){
        var b=Resources.Load<Almanac>("Book");var s=new Journey();var f=new Field(s,b);
        f.Use(0,Vector2.left);
        for(int i=0;i<60;i++){f.Tick(.02f,Vector2.left);yield return null;}
        Assert.GreaterOrEqual(f.pos.x,-14.6f);Assert.Less(f.safe,.001f);
    }
    [UnityTest] public IEnumerator StopAndTwinRetry(){
        var s=new Journey{level=13,active=6};s.stage[1]=1;s.routes[6]=3;s.Refresh();
        s.hp=s.Life;
        var f=new Field(s,Resources.Load<Almanac>("Book"));
        Assert.AreEqual(TaskKind.Twins,f.Event);
        var first=f.marked;var second=f.mobs[1];float hp=second.hp;
        f.Hit(second,200);Assert.AreEqual(hp,second.hp);
        // Hit stop freezes the encounter clock even when the outer frame advances.
        for(int i=0;i<200&&f.elapsed<8.1f;i++){
            f.Tick(.05f,Vector2.zero);
            if(f.elapsed<7.95f)Assert.AreSame(first,f.marked);
            if(i%30==0)yield return null;
        }
        Assert.GreaterOrEqual(f.elapsed,8f);
        Assert.AreSame(second,f.marked);Assert.IsTrue(f.Protected(first));
        f.safe=0;f.waits[0]=2;s.potions=0;f.Hurt(10000);Assert.True(f.dead);
        f.Enter(1,Vector2.zero);Assert.AreEqual(0,f.waits[0]);Assert.AreEqual(4,s.potions);
        Assert.AreEqual(3,f.Stop);Assert.AreEqual(2,f.mobs.Count);
    }
    [UnityTest] public IEnumerator BuyEquipAndUnlock(){
        var s=new Journey{gold=10000};
        var f=new Field(s,Resources.Load<Almanac>("Book"));
        f.pos=f.Trader.pos;int saved=0;f.save=()=>saved++;
        Assert.True(f.Buy(0));Assert.NotNull(f.Offer);yield return null;
        Assert.True(f.QuickEquip());Assert.IsNull(f.Offer);
        Assert.AreEqual(2,saved);Assert.AreEqual(f.Stock(0).Value,s.Bonus(0));
        while(s.level<48)s.Gain(s.Need);
        Assert.AreEqual(11,s.slots[4]);Assert.True(s.Assign(0,6));f.safe=0;
        Assert.True(f.CastSlot(0,Vector2.zero));Assert.True(s.Assign(3,6));
        f.Tick(.02f,Vector2.zero);Assert.False(f.CastSlot(3,Vector2.zero));
        Assert.Greater(f.safe,2.9f);Assert.True(f.CastSlot(4,Vector2.zero));
        yield return null;Assert.AreEqual(4,f.safe);
    }
}
