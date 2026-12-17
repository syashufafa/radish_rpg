using NUnit.Framework;
using UnityEngine;
using System.IO;
using V=UnityEngine.Vector2;
public class Rules {
    Journey s;
    Almanac b;
    Field f;
    [SetUp] public void Setup(){b=ScriptableObject.CreateInstance<Almanac>();s=new Journey();f=new Field(s,b);}
    [TearDown] public void TearDown(){Object.DestroyImmediate(b);}
    [Test] public void DamageAndCrit(){
        Assert.AreEqual(50,Field.Damage(100,1,100,false));
        Assert.AreEqual(175,Field.Damage(100,2,100,true));
    }
    [Test] public void EvadeExpires(){
        f.safe=0;f.Use(0,V.right);f.Hurt(2);Assert.AreEqual(120,s.hp);
        for(int i=0;i<25;i++)f.Tick(1f/60,V.zero);
        f.Hurt(1);Assert.Less(s.hp,120);
    }
    [Test] public void SelectLiveAndVisible(){
        f.mobs.Clear();f.walls.Clear();f.pos=V.zero;
        var a=f.Spawn(0,V.right);var c=f.Spawn(0,V.left*1.9f);
        Assert.AreSame(a,f.Select());a.hp=0;Assert.AreSame(c,f.Select());
        f.walls.Add(new Boulder{pos=V.left});Assert.IsNull(f.Select());
    }
    [Test] public void Equipment(){
        int atk=s.Attack;
        s.bag.Add(new Gear{slot=0,rank=2,level=3});s.Equip(0);Assert.AreEqual(atk+13,s.Attack);
        s.Unequip(0);Assert.AreEqual(atk,s.Attack);
    }
    [Test] public void GrowthAndSingleReward(){
        s.Gain(s.Need);Assert.AreEqual(2,s.level);Assert.Greater(s.Life,120);
        s.stage[1]=3;Assert.IsTrue(s.Claim());int g=s.gold;
        Assert.IsFalse(s.Claim());Assert.AreEqual(g,s.gold);Assert.AreEqual(2,s.level);
    }
    [Test] public void Backup(){
        string path=Path.Combine(Application.temporaryCachePath,System.Guid.NewGuid().ToString("N"));
        try{
            s.worn[4]=new Gear{slot=4,rank=1,level=3};Journal.Store(path,s);s.gold=99;Journal.Store(path,s);
            Assert.AreEqual(99,Journal.Load(path).gold);
            File.WriteAllText(path,"broken");var copy=Journal.Load(path);
            Assert.AreEqual(22,copy.gold);Assert.AreEqual(9,copy.Bonus(4));Assert.IsNull(copy.worn[6]);
        }finally{File.Delete(path);File.Delete(path+".bak");}
    }
    [Test] public void RegionGoals(){
        for(int z=1;z<=4;z++){
            f.Enter(z,V.zero);s.stage[z]=1;s.kills[z]=b.goal[z];s.elite[z]=1;s.chest[z]=1;s.flowers[z]=3;
            s.butterflies=3;s.blooms[z]=3;
            f.Quest();Assert.IsNull(f.boss);
            for(int i=0;i<8;i++)s.routes[Trails.Start(z)+i]=4;
            f.Quest();Assert.IsNotNull(f.boss);
            for(int k=0;k<2;k++){
                f.Hit(f.boss,10000);Assert.IsTrue(f.shield);
                f.pos=f.Flower;f.Ritual(10);Assert.IsFalse(f.shield);
            }
            f.Hit(f.boss,10000);Assert.AreEqual(3,s.stage[z]);Assert.IsTrue(s.Claim());
        }
        Assert.IsTrue(s.CanRebirth);
    }
}
