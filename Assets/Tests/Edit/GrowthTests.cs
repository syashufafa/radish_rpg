using NUnit.Framework;
using System.IO;
using UnityEngine;
using V=UnityEngine.Vector2;
public class GrowthTests {
    Journey s;
    Field g;
    string file;
    [SetUp] public void Init(){
        s=new Journey();g=new Field(s,Resources.Load<Almanac>("Book"));
        file=Path.Combine(Application.temporaryCachePath,System.Guid.NewGuid()+".json");
    }
    [TearDown] public void Clean(){
        foreach(string suffix in new[]{"",".bak",".tmp",".v1"})File.Delete(file+suffix);
    }
    [Test] public void ThresholdsAndManualSwap(){
        Assert.NotNull(Resources.Load<GrowthBook>("Growth"));
        Assert.IsFalse(s.Assign(0,1));Assert.IsFalse(s.Assign(4,0));Assert.IsFalse(s.Assign(2,7));
        for(int lv=1;lv<=60;lv++){
            int rank=lv/12>4?4:lv/12;
            Assert.AreEqual(rank,s.FormIndex);
            Assert.AreEqual(7+rank,s.slots[4]);Assert.True(s.Known(7+rank));
            if(lv<60)s.Gain(s.Need);
        }
        Assert.True(s.Assign(3,6));Assert.True(s.Assign(0,6));Assert.AreEqual(0,s.slots[3]);
        Assert.True(s.Assign(1,5));Assert.True(s.Assign(2,4));
        Journal.Store(file,s);var copy=Journal.Load(file);
        CollectionAssert.AreEqual(new[]{6,5,4,0,11},copy.slots);Assert.AreEqual(4095,copy.unlocked);
        Assert.AreEqual(31,copy.formsSeen);Assert.AreEqual(s.Mana,copy.Mana);
    }
    [Test] public void OldJournal(){
        s.version=1;s.level=30;s.xp=87;s.stage[4]=4;s.album=32;s.companion=6;
        s.bag.Add(new Gear{slot=6,rank=3,level=30});s.worn[0]=new Gear{slot=0,rank=3,level=12};
        Journal.Store(file,s);var copy=Journal.Load(file);
        Assert.AreEqual(2,copy.version);Assert.AreEqual(65,copy.wardrobe[3]);Assert.True(copy.CanRebirth);
        Assert.AreEqual(6,copy.companion);Assert.AreEqual(170,copy.xp);Assert.AreEqual(9,copy.slots[4]);
        Assert.True(File.Exists(file+".v1"));Assert.False(copy.Known(6));Assert.IsTrue(copy.Valid());
    }
    [Test] public void RebirthKeepsOnlyHistory(){
        Assert.IsNull(s.Reborn());s.Gain(50000);s.stage[4]=4;s.routes[3]=4;s.seconds=150;s.allSeconds=400;
        s.album=15;s.companion=3;
        for(int i=0;i<7;i++)g.Acquire(new Gear{rank=3,slot=i});
        s.Equip(0);s.gold=6400;
        var n=s.Reborn();Journal.Store(file,n);n=Journal.Load(file);
        Assert.True(n.Set(3));Assert.AreEqual(12,n.CollectionAttack);Assert.AreEqual(35,n.CollectionLife);
        Assert.AreEqual(1,n.rebirths);Assert.AreEqual(1,n.level);Assert.AreEqual(0,n.FormIndex);
        Assert.AreEqual(31,n.formsSeen);Assert.AreEqual(129,n.unlocked);
        CollectionAssert.AreEqual(new[]{0,-1,-1,-1,7},n.slots);
        Assert.AreEqual(0,n.Done(1));Assert.IsFalse(n.CanRebirth);Assert.AreEqual(4,n.Required);
        Assert.AreEqual(0,n.bag.Count);Assert.AreEqual(3,n.companion);Assert.AreEqual(400,n.allSeconds);
        Assert.AreEqual(0,n.seconds);Assert.AreEqual(22,n.gold);Assert.Greater(n.Attack,50);
        Assert.AreEqual(n.Life,n.hp);Assert.IsNull(n.worn[0]);
        n.stage[4]=4;Assert.Greater(n.Reborn().Attack,n.Attack);
    }
    [Test] public void AllStoresAndCombatBonuses(){
        s.gold=999999;
        for(int zone=0;zone<=4;zone++){
            g.Enter(zone,V.zero);Assert.IsFalse(g.Buy(1));g.pos=g.Trader.pos;
            Assert.AreEqual(9,g.Nearby());int before=s.Attack;
            for(int i=0;i<7;i++){
                int gold=s.gold;
                Assert.True(g.Buy(i));Assert.AreEqual(gold-g.Cost(i),s.gold);
                Assert.AreEqual(i==6,s.Set(zone));
            }
            Assert.AreEqual(before+GrowthBook.Data.setAttack[zone],s.Attack);
        }
        s.gold=0;Assert.False(g.Buy(0));Assert.False(g.Buy(-1));
        Assert.True(g.QuickEquip());Assert.AreEqual(4,s.worn[0].rank);
        s.bag.Clear();Assert.IsNull(g.Offer);Assert.AreEqual(48,s.CollectionAttack);
        Journal.Store(file,s);Assert.AreEqual(s.Attack,Journal.Load(file).Attack);
    }
    [Test] public void OnlyTheBestOfferPerSlot(){
        g.Acquire(new Gear{rank=2});g.Acquire(new Gear{rank=1,slot=2});
        g.Acquire(new Gear{rank=4});g.Acquire(new Gear{rank=0});
        Assert.AreEqual(4,g.Offer.rank);Assert.IsTrue(g.QuickEquip());Assert.AreEqual(2,g.Offer.slot);
        g.remaining=.02f;g.Tick(.04f,V.zero);Assert.IsNull(g.Offer);
        g.Acquire(new Gear{rank=3});Assert.IsNull(g.Offer);
    }
    [Test] public void PetEffects(){
        s.album=15;s.companion=1;s.hp=20;
        for(int i=0;i<101;i++)g.Tick(.05f,V.zero);
        Assert.Greater(s.hp,20);s.companion=2;s.mp=0;g.Tick(.05f,V.zero);Assert.AreEqual(.4f,s.mp,.01f);
        s.companion=3;Assert.Greater(s.Attack,16);s.companion=4;g.safe=0;float hp=s.hp;
        g.Hurt(1);Assert.Less(hp-s.hp,Field.Damage(11.7f,1,s.Defense,false));
    }
    [Test] public void AllSpellsConsumeAndHit(){
        for(int id=0;id<12;id++){
            var data=new Journey{level=id<7?55:GrowthBook.Data.spells[id].level};
            var field=new Field(data,g.book);field.mobs.Clear();field.walls.Clear();field.pos=V.zero;
            field.attack=99;data.hp=data.Life*.5f;data.mp=data.Mana;
            var mob=field.Spawn(0,V.right);mob.hp=mob.max=100000;
            int slot=id<7?0:4;if(id<7)Assert.True(data.Assign(0,id));
            var def=GrowthBook.Data.spells[id];float life=data.hp;
            Assert.True(field.CastSlot(slot,V.right),def.name);Assert.AreEqual(data.Mana-def.cost,data.mp);
            Assert.AreEqual(def.cd,field.waits[id]);Assert.False(field.CastSlot(slot,V.right));
            if(id<7){Assert.True(data.Assign(2,id));Assert.False(field.CastSlot(2,V.right));}
            for(int i=0;i<10;i++)field.Tick(.02f,V.zero);
            if(id==2)Assert.Greater(data.hp,life);else Assert.Less(mob.hp,mob.max,def.name);
        }
    }
    [Test] public void RouteCheckpoint(){
        Assert.False(g.StartRoute(0));s.stage[1]=1;Assert.False(g.StartRoute(2));Assert.True(g.StartRoute(0));
        Assert.AreEqual(32,Trails.all.Length);
        foreach(var route in Trails.all)Assert.AreEqual(4,route.events.Length);
        while(s.routes[0]==0){
            foreach(var m in g.mobs)g.Hit(m,100000);
            g.Tick(.05f,V.zero);if(g.elapsed>4)Assert.Fail();
        }
        Journal.Store(file,s);var copy=Journal.Load(file);var restored=new Field(copy,g.book);
        Assert.AreEqual(TaskKind.Harvest,restored.Event);Assert.AreEqual(0,restored.Nearby());
        restored.ReturnHome();Assert.True(restored.StartRoute(0));Assert.AreEqual(1,restored.Stop);
        Assert.AreEqual(0,copy.kills[1]);
    }
}
