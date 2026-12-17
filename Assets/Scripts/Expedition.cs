using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public sealed partial class Field {
    public bool InTrail=>s.active>=0;
    public Route Path=>Trails.all[s.active];
    public int Stop=>s.routes[s.active];
    public TaskKind Event=>Path.events[Stop];
    public int Landscape=>InTrail?z+4:z;
    public int RouteLevel=>book.levels[z]+2*(s.active%8/2*2)+2;
    public int score,goal,load;
    public float meter;
    public V guide,traveler;
    public readonly V[] drops=new V[3];
    public int taken;
    public Critter marked;
    float ambush,pulse;
    int stepIndex,previous;
    float Pace=>s.rebirths==0?1:1.45f;
    public bool Protected(Critter m)=>m.Boss&&(shield||InTrail&&Event==TaskKind.Twins&&m!=marked);
    public bool StartRoute(int id){
        if(dead||InTrail||!s.Open(id))return false;
        s.active=id;Enter(z,V.zero);save?.Invoke();return true;
    }
    public void ReturnHome(){
        s.active=-1;Enter(z,new V(-11,0));Quest();save?.Invoke();
    }
    // A coprime stride walks around the rim, changing the starting bearing each stop.
    public V Way(int n){
        float a=(s.active*3+Stop*5+n*5)*PI/7;
        return new V(11.8f*Cos(a),6.85f*Sin(a));
    }
    Critter Foe(int kind,V point,float multiplier){
        Critter m=Spawn(kind,point);
        float expected=20+5.2f*RouteLevel+GrowthBook.Data.forms[GrowthBook.Data.Index(RouteLevel)].attack;
        m.hp=m.max=expected*multiplier*100/(100+book.levels[z]*2);
        return m;
    }
    void Sweep(){
        for(int i=mobs.Count-1;i>=0;i--)if(!mobs[i].Alive)mobs.RemoveAt(i);
    }
    void Wave(){
        for(int i=0;i<4+z/2;i++)
            Foe((i+score)%3,Way(score)+Rotate(V.up,i*77)*2.1f,GrowthBook.Data.encounterPower[z]);
        if(score%3==2)Foe(3,Way(score),12);
    }
    void Dew(){
        load=taken=0;
        for(int i=0;i<3;i++)drops[i]=Way(score*2+i*2);
    }
    void SetupStop(){
        pos=V.zero;score=load=taken=stepIndex=0;previous=-1;meter=0;ambush=1;pulse=0;
        marked=null;traveler=pos;guide=Way(0);
        switch(Event){
            case TaskKind.Pack:goal=7+z;Wave();break;
            case TaskKind.Beacon:goal=6;break;
            case TaskKind.Courier:goal=10;break;
            case TaskKind.Caravan:goal=8;break;
            case TaskKind.Echo:goal=22;break;
            case TaskKind.Quarry:
                goal=7+z;
                for(int i=0;i<goal;i++)Foe(0,Way(i),GrowthBook.Data.rootPower[z]).root=true;
                break;
            case TaskKind.Sanctuary:goal=5;break;
            case TaskKind.Chase:goal=12;traveler=Way(1);break;
            case TaskKind.Sentinel:
                goal=1;boss=Foe(4,Way(0),GrowthBook.Data.guardianPower[z]);boss.warden=Path.guardian;break;
            case TaskKind.Twins:
                goal=2;
                for(int i=0;i<2;i++){
                    var m=Foe(4,Way(i),GrowthBook.Data.guardianPower[z]*.53f);
                    m.warden=(z-1)*4+(Path.guardian+i)%4;
                    if(i==0)boss=marked=m;
                }
                break;
            case TaskKind.Squall:goal=13;break;
            case TaskKind.Harvest:goal=9;Dew();break;
        }
        UpdateGuide();
    }
    void TrailKill(Critter m){
        if(m.Boss||m.root)score++;
        if(!m.root&&!m.Boss)s.album|=1<<((z-1)*4+m.kind);
        Pop(m.pos,6,.72f,Color.white);
        if(m.Boss){boss=marked=null;foreach(var a in mobs)if(a.Boss&&a.Alive)boss=marked=a;}
        else if(!m.root&&Roll()<.13f)Heal(.045f);
    }
    void UpdateGuide(){
        guide=Way(score);
        switch(Event){
            case TaskKind.Pack:
            case TaskKind.Quarry:
                float best=float.MaxValue;
                foreach(var m in mobs)if(m.Alive&&(Event==TaskKind.Pack||m.root)){
                    float d=(m.pos-pos).sqrMagnitude;
                    if(d<best){best=d;guide=m.pos;}
                }
                break;
            case TaskKind.Chase:
            case TaskKind.Caravan:guide=traveler;break;
            case TaskKind.Courier:guide=Way(score*2+load);break;
            case TaskKind.Sentinel:
            case TaskKind.Twins:guide=shield?Flower:boss?.pos??pos;break;
            case TaskKind.Harvest:
                guide=V.zero;float near=999;
                for(int i=0;i<3;i++)if((taken&(1<<i))==0&&(drops[i]-pos).sqrMagnitude<near){
                    near=(drops[i]-pos).sqrMagnitude;guide=drops[i];
                }
                break;
        }
    }
    void Celebrate(){
        Pop(pos,9,.55f,new Color(.44f,1,.83f),size:3);sound?.Invoke(3);
        meter=0;score++;
    }
    void TrailTick(float dt){
        Sweep();
        bool standing=V.Distance(pos,guide)<2.2f;
        if(Event!=TaskKind.Pack&&Event!=TaskKind.Twins&&Event!=TaskKind.Sentinel&&(ambush-=dt)<=0){
            ambush=Event==TaskKind.Sanctuary?3.8f:5.4f;
            if(mobs.Count<8)for(int i=0;i<(Event==TaskKind.Sanctuary?3:2);i++)
                Foe((i+score+z)%3,pos+Rotate(V.right,elapsed*83+i*155)*6,3.8f);
        }
        switch(Event){
            case TaskKind.Pack:
                if(mobs.Count==0){Celebrate();if(score<goal)Wave();}break;
            case TaskKind.Beacon:
            case TaskKind.Sanctuary:
                if(standing){
                    meter+=dt*Pace/(Event==TaskKind.Beacon?8:11);
                    if((pulse-=dt)<=0){
                        pulse=2.65f;
                        for(int i=0;i<z+2;i++){
                            var dir=Rotate(V.right,i*360/(z+2)+elapsed*78);
                            Fire(guide+dir*6,-dir);
                        }
                    }
                    if(meter>=1)Celebrate();
                }
                break;
            case TaskKind.Courier:
                if(load>0&&dash>0){load=0;say?.Invoke("편지를 떨어뜨렸어! 다시 받으러 가자");}
                else if(V.Distance(pos,guide)<1.25f&&dash<=0){
                    if(load==1){load=0;Celebrate();}else{load=1;sound?.Invoke(3);}
                }
                break;
            case TaskKind.Caravan:
                if(standing){
                    bool blocked=false;foreach(var m in mobs)if(V.Distance(m.pos,traveler)<1.9f){blocked=true;break;}
                    if(!blocked)traveler=V.MoveTowards(traveler,Way(score),2.15f*Pace*dt);
                    if(traveler==Way(score))Celebrate();
                }
                break;
            case TaskKind.Echo:
                int hit=-1;
                for(int i=0;i<3;i++)if(V.Distance(pos,Way(score+i))<1.22f){hit=(score+i)%14;break;}
                if(hit>=0&&hit!=previous){
                    if(hit==score%14)Celebrate();
                    else{score=Max(0,score-1);say?.Invoke("다음 번호의 돌을 밟아 줘!");}
                }
                previous=hit;break;
            case TaskKind.Chase:
                traveler=V.MoveTowards(traveler,Way(stepIndex),3.45f*dt);
                if(traveler==Way(stepIndex))stepIndex++;
                if(standing&&(meter+=dt*Pace/5)>=1)Celebrate();
                break;
            case TaskKind.Sentinel:
                if(shield&&standing){
                    charge+=dt;if(charge>=Duration){seal++;charge=0;shield=false;boss.cd=1.8f;sound?.Invoke(3);}
                }
                break;
            case TaskKind.Twins:
                if(mobs.Count==2&&(meter+=dt/8)>=1){
                    meter=0;boss=marked=mobs[0]==marked?mobs[1]:mobs[0];
                }
                break;
            case TaskKind.Squall:
                meter+=dt*Pace/5.7f;
                if(meter>=1){
                    if(standing)Celebrate();
                    else{meter=0;Hurt(2.5f);say?.Invoke("폭풍이 불 때 푸른 원 안에 있어야 해!");}
                }
                break;
            case TaskKind.Harvest:
                for(int i=0;i<3;i++)if((taken&(1<<i))==0&&V.Distance(pos,drops[i])<1.28f){
                    taken|=1<<i;load++;sound?.Invoke(3);
                }
                if(load==3&&V.Distance(pos,V.zero)<1.7f){Celebrate();Dew();}
                break;
        }
        if(score>=goal&&!dead)CompleteStop();else UpdateGuide();
    }
    void CompleteStop(){
        int id=s.active;
        bool end=++s.routes[id]==Trails.Stops;
        s.gold+=15+z*9;if(s.potions<15)s.potions++;
        if(end){
            s.active=-1;
            s.album|=1<<((z-1)*4+id%4);
            var reward=new Gear{slot=(id+z)%7,level=s.level,rank=z};
            s.Register(reward);s.bag.Add(reward);NotifyGear(reward);
        }
        Enter(z,end?new V(-11,0):V.zero);
        say?.Invoke(end?Trails.all[id].title+" 완료!   장비 · 친구 획득   J 다음 길":"정거장 완료!   "+Trails.names[(int)Event]+" 시작");
        Award(RoundToInt(s.Need*(end?.49f:.38f)));
        s.hp=s.Life;s.mp=s.Mana;Quest();save?.Invoke();
    }
}
