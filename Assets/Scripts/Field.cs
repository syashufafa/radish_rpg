using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public class Critter {
    public V pos,home,mark,face,drift;
    public float hp,max,cd,wind,total,flash,respawn,phase;
    public int kind,pattern,sequence,warden=-1;
    public float stun;
    public bool root;
    public bool Boss=>kind==4;
    public bool Elite=>kind==3;
    public float Radius=>Boss?.99f:Elite?.68f:.4f;
    public bool Alive=>hp>0;
    public float Reach=>pattern==2?4.5f:pattern==3?5.6f:Boss?2.3f:1.12f;
    public bool Threat(V p){
        V d=p-mark;
        switch(pattern){
            case 1:return Field.Segment(p,pos,mark)<(Elite?.94f:.68f);
            case 2:return d.magnitude<=Reach && V.Dot(d.normalized,face)>=.5f;
            case 3:return d.magnitude<=Reach&&d.magnitude>1.65f;
            case 4:return false;
            default:return d.magnitude<=Reach;
        }
    }
}
public struct Seed {public V pos,dir;public float life,power;public int art;public Color tint;public bool friendly;}
public struct Burst {public V pos,dir;public float life,span,size;public int art;public string text;public Color tint;}
public struct Boulder {public V pos;public bool tree;public float Radius=>tree?.55f:.78f;}
public sealed partial class Field {
    public readonly List<Critter> mobs=new List<Critter>(64);
    public readonly List<Seed> seeds=new List<Seed>(128);
    public readonly List<Burst> fx=new List<Burst>(256);
    public readonly List<Boulder> walls=new List<Boulder>();
    public readonly V[] plants={new V(-6,5),new V(3,-6),new V(11,4),new V(0,3)};
    public V fox=new V(-11.8f,1.45f),chest=new V(-1,6.5f),gate=new V(13.6f,0),west=new V(-14,0);
    public Journey s; public Almanac book; public int z=>s.zone;
    public V pos,face=V.right,motion,dashDir;
    public float dash,safe,hurt,attack,swing,cast,joy,shake,freeze,elapsed,slow;
    public float[] cd=new float[4];
    public Critter target,boss;
    Critter focus;
    public Action<string> say;
    public Action<int> sound;
    public Action save;
    public bool stress,dead;
    bool pending;
    float autoSave;
    readonly System.Random random=new System.Random(745);
    public float Roll()=> (float)random.NextDouble();
    public static float Segment(V p,V a,V b){
        V d=b-a;
        return (p-a-d*Clamp01(V.Dot(p-a,d)/Max(.0001f,d.sqrMagnitude))).magnitude;
    }
    public bool Clear(V a,V b){
        foreach(var w in walls)if(Segment(w.pos,a,b)<w.Radius)return false;
        return true;
    }
    public static V Limit(V p)=>new V(Clamp(p.x,-14.6f,14.6f),Clamp(p.y,-8.1f,8.1f));
    public V Resolve(V p,float size=.31f){
        foreach(var w in walls){
            V d=p-w.pos;float min=size+w.Radius;
            if(d.sqrMagnitude<min*min)p=w.pos+(d.sqrMagnitude<.00001f?V.right:d.normalized)*min;
        }
        return Limit(p);
    }
    public Field(Journey data,Almanac config,bool loadTest=false){
        s=data;book=config;stress=loadTest;s.Refresh();GrowthBook.Data.Sync(book);Enter(s.zone,new V(s.x,s.y));
    }
    public void Enter(int zone,V start){
        if(dead){
            Array.Clear(waits,0,waits.Length);
            if(InTrail)s.potions=Max(s.potions,4);
        }
        if(zone!=z)s.active=-1;
        stars=0;emberDelay=0;s.zone=zone;s.visited|=1<<zone;
        escort=false;charge=0;seal=0;shield=false;
        mobs.Clear();seeds.Clear();fx.Clear();walls.Clear();
        boss=target=focus=null;dead=false;pending=false;attack=dash=hurt=cast=slow=swing=freeze=0;safe=1.2f;
        Array.Clear(cd,0,cd.Length);
        if(s.hp<=0)s.hp=s.Life;
        if(z==0){s.hp=s.Life;s.mp=s.Mana;}
        fox=z==0?new V(0,1):new V(-11.8f,1.45f);
        if(InTrail){SetupStop();return;}
        if(!stress){
            for(int i=0;i<8;i++){
                float x=-10+6*(i%4)+(z%3)*.85f;
                float y=(i<4?1:-1)*(2.6f+((i*3+z)%4)*1.04f);
                if(i==0||i==2||i==7)continue;
                walls.Add(new Boulder{pos=new V(x,y),tree=i%3!=1});
            }
        }
        pos=Resolve(start);
        if(stress){
            for(int i=0;i<50;i++)Spawn(i%3,new V(Roll()*18-9,Roll()*9-4.5f));
        }else if(z>0){
            V[] loc={new V(-7,0),new V(-4,4),new V(-4,-3),new V(2,1),new V(1,-5),new V(7,4),new V(9,-4),new V(12,6),new V(4,7),new V(12,-6)};
            for(int i=0;i<loc.Length;i++)Spawn(i<4?0:1+i%2,loc[i]);
            if(s.elite[z]==0)Spawn(3,new V(6,-1));
            if(s.stage[z]==2)Summon();
        }
    }
    public Critter Spawn(int kind,V p){
        float hp=(36+book.levels[z]*8)*(kind==4?46+z*3:kind==3?7:1+kind*.28f);
        var m=new Critter{kind=kind,home=Resolve(p),pos=Resolve(p),hp=hp,max=hp,phase=Roll()*6,cd=.65f};
        mobs.Add(m);return m;
    }
    void Summon(){
        boss=Spawn(4,new V(10,1));
        boss.hp=boss.max=(215+z*372)*(28+z*10);
    }
    public int FlowersNeeded=>z==2?2:z==4?3:0;
    public bool NeedChest=>z==3&&s.chest[z]==0;
    public void Quest(){
        if(z==0||stress||InTrail||s.Done(z)<s.Required)return;
        if(s.stage[z]==1&&s.kills[z]>=book.goal[z]&&s.elite[z]>0&&s.flowers[z]>=FlowersNeeded&&!NeedChest&&RitualDone){
            s.stage[z]=2;Summon();say?.Invoke(book.bosses[z]+" 등장!  동쪽으로 가자");save?.Invoke();
        }
    }
    public int Nearby(){
        if(InTrail)return 0;
        if(V.Distance(pos,Trader.pos)<1.9f)return 9;
        if(V.Distance(pos,fox)<2.32f)return 1;
        if(z>0&&s.chest[z]==0&&V.Distance(pos,chest)<1.8f)return 2;
        for(int i=0;i<plants.Length;i++)if((s.harvest[z]&(1<<i))==0&&V.Distance(pos,plants[i])<1.6f)return 5+i;
        if(V.Distance(pos,gate)<2)return 3;
        if(z>0&&V.Distance(pos,west)<2)return 4;
        return 0;
    }
    public void Loot(int n){
        if(n==2){
            if(s.chest[z]>0)return;
            s.chest[z]=1;s.gold+=54;s.potions+=2;Drop(Min(4,z+1),0);
            say?.Invoke("비밀 상자!   지팡이 · 54 골드 · 물약 2개");
        }else if(n>=5&&n<=8){
            int bit=1<<(n-5);if((s.harvest[z]&bit)!=0)return;
            s.harvest[z]|=bit;s.herbs++;s.flowers[z]++;s.hp=Min(s.Life,s.hp+20);
            say?.Invoke("햇살꽃 +1    체력 +20");
        }
        sound?.Invoke(3);Quest();save?.Invoke();
    }
    void Drop(int rank,int slot){Acquire(new Gear{slot=slot,rank=rank,level=s.level});}
    public void Pop(V p,int art,float span,Color color,string str=null,V dir=default,float size=0){
        fx.Add(new Burst{size=size,pos=p,dir=dir,art=art,life=span,span=span,text=str,tint=color});
    }
    public static int Damage(float atk,float power,float defense,bool critical)=>Max(1,RoundToInt(atk*power*100/(100+defense)*(critical?1.75f:1)));
    public void Hit(Critter m,float power){
        if(!m.Alive||dead)return;
        if(Protected(m))return;
        bool crit=Roll()<s.Crit;
        int dmg=Damage(s.Attack,power,book.levels[z]*2,crit);
        if(!stress)m.hp-=dmg;
        if(m.Boss&&(!InTrail||Event==TaskKind.Sentinel)&&seal<2&&m.hp<=m.max*(2-seal)/3){
            m.hp=m.max*(2-seal)/3;shield=true;charge=0;
            say?.Invoke("꿈의 방패!   나비가 있는 꽃밭으로 가자");
        }
        m.flash=.16f;
        if(!m.Boss&&m.wind<=0)m.drift=(m.pos-pos).normalized*2;
        Pop(m.pos+V.up*(m.Radius*2+.4f),-1,.64f,crit?new Color(1,.87f,.2f):Color.white,crit?dmg+"!":dmg.ToString());
        Pop(m.pos+V.up*.5f,10,.3f,Color.white,null,new V(Roll()-.5f,Roll()));
        if(m.Alive)return;
        m.wind=0;m.respawn=25;
        if(InTrail){TrailKill(m);return;}
        if(!m.Boss)s.album|=1<<((z-1)*4+m.kind);
        if(m.Elite)s.elite[z]=1;
        else if(m.Boss){s.stage[z]=3;boss=null;}
        else s.kills[z]++;
        int coins=m.Boss?120:m.Elite?38:6+z*2;
        s.gold+=coins;
        bool first=s.kills[z]==1&& !m.Elite&&!m.Boss;
        bool gear=first||m.Elite||m.Boss||Roll()<.12f;
        Gear reward=gear?new Gear{rank=m.Boss?Min(4,z+1):m.Elite?z:random.Next(0,z+1),slot=first?0:random.Next(7),level=s.level}:null;
        if(Roll()<.25f||m.Boss)s.potions++;
        Pop(m.pos,6,.75f,Color.white);
        if(gear)say?.Invoke("새 장비 획득!   I 가방에서 확인");
        Award(RoundToInt((m.Boss?.48f:m.Elite?.24f:first&&z==1?1.05f:s.kills[z]>book.goal[z]?.005f:.035f)*s.Need));
        if(reward!=null)Acquire(reward);
        if(m.Boss){say?.Invoke("악몽을 풀었어!   여우 보리에게 돌아가자");save?.Invoke();}
        if(m==target)target=null;
    }
    public void Hurt(float strength){
        if(safe>0||dead||stress)return;
        int amount=Damage(10+(InTrail?RouteLevel:book.levels[z])*1.7f,strength*(1-s.PetBoost(3)*.01f),s.Defense,false);
        s.hp=Max(0,s.hp-amount);safe=.68f;hurt=.25f;shake=.16f;sound?.Invoke(2);
        if(z==4)slow=1.25f;
        Pop(pos+V.up,-1,.62f,new Color(1,.47f,.39f),"-"+amount);
        if(s.hp<=0)dead=true;
    }
    // A tap prioritizes a target, but never resets the attack clock or grants extra hits.
    public void RequestAttack(){
        if(dead)return;
        Critter next=null;float best=float.MaxValue;
        foreach(var m in mobs){
            if(!m.Alive||Protected(m)||!Clear(pos,m.pos))continue;
            float d=V.Distance(pos,m.pos)-m.Radius;
            if(d>book.range)continue;
            if(m==target)d+=book.range+2;
            if(d<best){next=m;best=d;}
        }
        focus=next;
        if(next==null){say?.Invoke("적에게 더 가까이 다가가자");return;}
        face=(next.pos-pos).normalized;
        Pop(next.pos+V.up*1.3f,-1,.55f,Color.yellow,"집중");
    }
    public Critter Select(){
        Critter best=null;float near=999;
        foreach(var m in mobs){
            if(!m.Alive||Protected(m))continue;
            float d=(pos-m.pos).magnitude-m.Radius;
            if(d>book.range||!Clear(pos,m.pos))continue;
            if(focus==m)return m;
            if(target==m)d-=.35f;
            if(d<near){best=m;near=d;}
        }
        focus=null;return best;
    }
    public string Block(int i){
        if(i==1||i==2)return Why(i-1);
        if(cd[i]>0)return "아직 준비 중이야";
        if(i==3&&s.potions<=0)return "물약이 없어";
        if(i==3&&s.hp>=s.Life)return "체력이 가득 찼어";
        if(s.mp<book.cost[i])return "마나가 부족해";
        return null;
    }
    public void Use(int i,V move){
        if(dead)return;
        if(i==1||i==2){CastSlot(i-1,move);return;}
        string why=Block(i);if(why!=null){say?.Invoke(why);return;}
        cd[i]=book.cooldown[i];s.mp-=book.cost[i];
        switch(i){
            case 0:
                dash=book.dodgeTime;safe=Max(book.invulnerability,safe);dashDir=move.sqrMagnitude>.01f?move.normalized:face;
                cd[0]*=1f-Min(.35f,s.Bonus(4)*.006f);slow=0;sound?.Invoke(1);break;
            case 3:
                s.potions--;s.hp=Min(s.Life,s.hp+s.Life*.5f);
                Pop(pos+V.up,-1,.7f,new Color(.55f,1,.42f),"체력 회복");sound?.Invoke(3);break;
        }
    }
    static V Rotate(V d,float angle)=>Quaternion.Euler(0,0,angle)*d;
    void Fire(V origin,V dir,bool friendly=false,float power=0,int art=10,Color tint=default){
        seeds.Add(new Seed{pos=origin,power=power,art=art,tint=tint,dir=dir,friendly=friendly,life=friendly?.88f:2.3f});
    }
    void WindUp(Critter m,V d){
        m.face=d.sqrMagnitude<.001f?V.right:d.normalized;
        m.pattern=m.Boss?((m.sequence++ + z-1)%3) switch {0=>2,1=>0,_=>3}:m.kind==1?4:m.kind==0?0:1;
        m.mark=m.pattern==1?Limit(m.pos+m.face*Min(d.magnitude+1,5)):
            m.pattern==0?pos:m.pos;
        m.total=m.wind=m.Boss?1.08f:m.Elite?.87f:.76f;
    }
    void Act(Critter m){
        if(m.Threat(pos))Hurt(m.Boss?1.95f:m.Elite?1.5f:1);
        if(m.pattern==0||m.pattern==1)m.pos=Resolve(m.mark);
        if(m.pattern==4){
            Fire(m.pos,m.face);
            if(z>=2){Fire(m.pos,Rotate(m.face,21));Fire(m.pos,Rotate(m.face,-21));}
        }
        bool rage=m.Boss&&m.hp<m.max*.5f;
        if(rage||m.Elite&&z>=3){
            int count=4+z*2;
            for(int i=0;i<count;i++)Fire(m.pos,Rotate(m.face,i*360f/count+13));
        }
        if(m.warden>=0&&!rage&&m.sequence%2==0){
            // The same tell precedes a different release for each guardian family.
            switch(m.warden%4){
                case 0:for(int i=-2;i<=2;i++)Fire(m.pos,Rotate(m.face,13*i));break;
                case 1:for(int i=0;i<6;i++)Fire(m.pos,Rotate(m.face,60*i+30));break;
                case 2:
                    for(int i=-1;i<=1;i++){
                        V offset=V.Perpendicular(m.face)*(2*i);
                        Fire(m.pos+offset,m.face);
                    }
                    break;
                case 3:
                    for(int i=0;i<4;i++){
                        V approach=Rotate(V.right,90*i+elapsed*23);
                        Fire(pos+approach*6,-approach);
                    }
                    break;
            }
        }
        if(m.pattern!=4)Pop(m.pos,8,.32f,new Color(1,.52f,.38f));
        m.cd=rage?.82f:m.Boss?1.35f:1.64f+Roll()*.5f;
    }
    void AI(Critter m,float dt){
        if(!m.Alive){
            if(!InTrail&&!m.Boss&&!m.Elite&&(m.respawn-=dt)<=0&&V.Distance(pos,m.home)>4){
                m.pos=m.home;m.hp=m.max;m.cd=1;m.flash=0;
            }
            return;
        }
        m.flash-=dt;
        if(m.Boss&&InTrail&&Event==TaskKind.Twins&&m!=marked){
            m.wind=0;m.cd=.55f;
            V watch=Limit(pos+Rotate(V.up,elapsed*28)*5.2f);
            m.pos=V.MoveTowards(m.pos,watch,dt*2.3f);return;
        }
        if(m.root||(m.stun-=dt)>0)return;m.cd-=dt;
        if(m.wind>0){
            m.wind-=dt;if(m.wind<=0)Act(m);return;
        }
        V d=pos-m.pos;float len=d.magnitude;
        if(len>12)return;
        bool chasing=InTrail||len<(m.Boss?11:m.Elite?6:4.65f)&&pos.x>-10.6f;
        float range=m.Boss?3.9f:m.kind==1?5:m.kind>1?3.6f:1.68f;
        if(chasing&&len<range&&m.cd<=0&&Clear(m.pos,pos)){WindUp(m,d);return;}
        V dest=chasing?pos:m.home+new V(Sin(elapsed+m.phase),Cos(.7f*elapsed+m.phase))*.65f;
        V delta=dest-m.pos;
        float speed=m.Boss?2.12f:m.kind==0?1.67f:2.08f;
        if(!chasing)speed=.88f;
        else if(m.kind==1&&len<2.4f)speed=-1;
        else if(len<1.1f||m.kind==1&&len<4)speed=0;
        V dir=delta.normalized;
        if(chasing&&!Clear(m.pos,dest)){
            foreach(var w in walls)if(Segment(w.pos,m.pos,dest)<w.Radius){
                V side=V.Perpendicular(dir);
                dir=(dir+side*(V.Dot(side,m.pos-w.pos)>=0?1.6f:-1.6f)).normalized;break;
            }
        }
        if(z==3&&chasing&&m.kind==0)dir=Rotate(dir,Sin(elapsed*4+m.phase)*38);
        V move=dir*speed+m.drift;
        foreach(var other in mobs){
            if(m==other||!other.Alive)continue;
            float r=m.Radius+other.Radius;
            if(Abs(m.pos.x-other.pos.x)>=r||Abs(m.pos.y-other.pos.y)>=r)continue;
            V sep=m.pos-other.pos;
            if(sep.sqrMagnitude<r*r)move+=sep.normalized*(r-sep.magnitude)*4;
        }
        m.drift*=Max(0,1-dt*9);
        m.pos=Resolve(m.pos+move*dt);
        if(!InTrail&&m.pos.x< -10.35f)m.pos.x=-10.35f;
    }
    public void Tick(float dt,V move){
        if(dead)return;
        s.seconds+=dt;s.allSeconds+=dt;OfferTick(dt);
        if(freeze>0){freeze-=dt;return;}
        elapsed+=dt;dash-=dt;safe-=dt;hurt-=dt;cast-=dt;joy-=dt;shake-=dt;slow-=dt;attack-=dt;swing-=dt;
        for(int i=0;i<4;i++)cd[i]-=dt;
        PowersTick(dt);
        motion=V.ClampMagnitude(move,1);
        if(motion.sqrMagnitude>.001f)face=motion.normalized;
        pos=Resolve(pos+(dash>0?dashDir*12:motion*book.speed*(slow>0?.6f:1))*dt);
        if(pending&&swing<.16f){
            pending=false;
            if(target!=null&&target.Alive&&V.Distance(target.pos,pos)<book.range+.45f+target.Radius&&Clear(pos,target.pos)){
                Hit(target,book.power[0]);sound?.Invoke(0);if(!stress)freeze=.028f;
            }
        }
        if(attack<=0&&dash<=0&&cast<=0){
            target=Select();
            if(target!=null){
                swing=.3f;pending=true;attack=book.attackPeriod*(s.level>=25?.8f:1);face=(target.pos-pos).normalized;
            }
        }
        foreach(var m in mobs)AI(m,dt);
        for(int i=seeds.Count-1;i>=0;i--){
            Seed b=seeds[i];V old=b.pos;b.pos+=b.dir*dt*(b.friendly?13:4.5f);b.life-=dt;
            if(!Clear(old,b.pos))b.life=0;
            if(b.life>0&&b.friendly){
                foreach(var m in mobs)if(m.Alive&&Segment(m.pos,old,b.pos)<m.Radius+.34f){
                    Hit(m,b.power);b.life=0;break;
                }
            }else if(b.life>0&&Segment(pos,old,b.pos)<.46f){Hurt(.92f);b.life=0;}
            if(b.life<=0){seeds[i]=seeds[seeds.Count-1];seeds.RemoveAt(seeds.Count-1);}else seeds[i]=b;
        }
        for(int i=fx.Count-1;i>=0;i--){
            var f=fx[i];f.life-=dt;
            if(f.life<=0){fx[i]=fx[fx.Count-1];fx.RemoveAt(fx.Count-1);}else fx[i]=f;
        }
        if(stress){
            while(seeds.Count<30)Fire(new V(Roll()*15-7,Roll()*8-4),Rotate(V.right,Roll()*360));
            if(waits[0]<=0){s.mp=s.Mana;Use(1,V.zero);waits[0]=.48f;}
        }
        if(!dead){if(InTrail)TrailTick(dt);else{Ritual(dt);Quest();}}
        if((autoSave+=dt)>10&&!dead){autoSave=0;save?.Invoke();}
    }
}
