using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector2;

public sealed partial class Field {
    public readonly float[] waits=new float[12];
    float petTimer,starDelay,emberDelay;
    V emberDir;
    int stars;
    V sky;
    public string Why(int slot){
        if(slot<0||slot>4||!s.Known(s.slots[slot]))return "K에서 해금한 기술을 장착하자";
        int id=s.slots[slot];
        if(waits[id]>0)return "아직 준비 중이야";
        if(s.mp<GrowthBook.Data.spells[id].cost)return "마나가 부족해";
        if(id==2&&s.hp>=s.Life&&slow<=0)return "체력이 가득 찼어";
        return null;
    }
    public bool CastSlot(int slot,V move){
        if(dead)return false;
        var why=Why(slot);if(why!=null){say?.Invoke(why);return false;}
        int id=s.slots[slot];
        Spell skill=GrowthBook.Data.spells[id];
        var aim=Select();
        V dir=move.sqrMagnitude>.04f?move.normalized:aim!=null?(aim.pos-pos).normalized:face;
        if(dir.sqrMagnitude<.01f)dir=V.right;
        waits[id]=skill.cd;s.mp-=skill.cost;cast=.32f;sound?.Invoke(1);
        void Shot(float angle)=>Fire(pos,Rotate(dir,angle),true,skill.power,skill.icon,skill.color);
        void Pulse(float radius,float stun=0){
            Pop(pos,9,.56f,skill.color,size:2*radius);
            if(skill.icon!=9)for(int i=0;i<8;i++)
                Pop(pos+Rotate(V.right,45*i)*radius*.65f,skill.icon,.64f,Color.white,size:1.45f);
            foreach(var m in mobs){
                if(!m.Alive||V.Distance(m.pos,pos)>radius+m.Radius||!Clear(pos,m.pos)||Protected(m))continue;
                if(stun>0){m.wind=0;m.stun=m.Boss?.45f:stun;}
                Hit(m,skill.power);
            }
        }
        switch(id){
            case 0:Pulse(3.55f);break;
            case 1:Shot(0);if(s.level>=20){Shot(-16);Shot(16);}break;
            case 2:Heal(.28f);slow=0;Pop(pos,39,.8f,skill.color,size:2.6f);break;
            case 3:Pulse(4,2);break;
            case 4:
                V end=Limit(pos+dir*10);
                for(int i=1;i<=10;i++){
                    V p=V.Lerp(pos,end,i*.1f);
                    if(!Clear(pos,p))break;
                    Pop(p,41,.32f+i*.045f,skill.color,size:1.8f);
                }
                foreach(var m in mobs)if(m.Alive&&Segment(m.pos,pos,end)<m.Radius+.85f&&Clear(pos,m.pos))Hit(m,skill.power);
                break;
            case 5:
                V prev=pos;
                var struck=new System.Collections.Generic.List<Critter>(4);
                for(int i=0;i<4;i++){
                    Critter next=null;float near=6;
                    foreach(var m in mobs){
                        float d=V.Distance(prev,m.pos);
                        if(m.Alive&&d<near&&!struck.Contains(m)&&Clear(prev,m.pos)&&!Protected(m)){next=m;near=d;}
                    }
                    if(next==null)break;
                    struck.Add(next);
                    for(int k=1;k<=6;k++)Pop(V.Lerp(prev,next.pos,k/6f),40,.32f+.1f*i,skill.color,size:.65f);
                    Hit(next,skill.power);prev=next.pos;
                }
                break;
            case 6:safe=Max(safe,3);Pulse(3);break;
            case 7:for(int i=-2;i<=2;i++)Shot(17*i);break;
            case 8:Pulse(5);Heal(.2f);break;
            case 9:
                for(int i=0;i<10;i++)Shot(i*36);
                emberDir=dir;emberDelay=.22f;
                Pulse(3.5f,1.7f);break;
            case 10:
                sky=pos+dir*2;float best=8;
                foreach(var m in mobs)if(m.Alive&&!Protected(m)&&V.Distance(pos,m.pos)<best&&Clear(pos,m.pos)){
                    sky=m.pos;best=V.Distance(pos,m.pos);
                }
                stars=3;starDelay=0;Pop(sky,42,1.2f,skill.color,size:6);break;
            case 11:safe=Max(safe,4);Pulse(7);Heal(.36f);break;
        }
        return true;
    }
    void Heal(float fraction){
        float old=s.hp;s.hp=Min(s.Life,s.hp+s.Life*fraction);
        if(s.hp>old)Pop(pos+V.up,-1,.75f,new Color(.56f,1,.55f),"+"+CeilToInt(s.hp-old));
    }
    void PowersTick(float dt){
        for(int i=0;i<waits.Length;i++)waits[i]=Max(0,waits[i]-dt);
        s.mp=Min(s.Mana,s.mp+dt*((s.level>=5?6.5f:5)+s.PetBoost(1)));
        if((petTimer+=dt)>=5){petTimer=0;if(s.Pet==0)Heal(.01f*s.PetBoost(0));}
        if(emberDelay>0&&(emberDelay-=dt)<=0){
            var ember=GrowthBook.Data.spells[9];
            for(int i=0;i<10;i++)Fire(pos,Rotate(emberDir,i*36+18),true,ember.power,ember.icon,ember.color);
        }
        if(stars>0&&(starDelay-=dt)<=0){
            starDelay=.45f;stars--;
            var star=GrowthBook.Data.spells[10];Pop(sky,9,.48f,star.color,size:7);
            foreach(var m in mobs)if(m.Alive&&V.Distance(sky,m.pos)<3.5f+m.Radius&&Clear(sky,m.pos))Hit(m,star.power);
        }
    }
    void Award(int xp){
        int old=s.FormIndex;
        if(!s.Gain(xp))return;
        joy=.72f;Pop(pos+V.up*1.8f,-2,1.12f,new Color(1,.92f,.35f),"LEVEL UP!");sound?.Invoke(3);
        if(old!=s.FormIndex){
            Pop(pos,9,1.2f,GrowthBook.Data.spells[s.Form.special].color,size:8);
            say?.Invoke((s.FormIndex+1)+"차 진화!   "+s.Form.name+"   ·   V  "+GrowthBook.Data.spells[s.Form.special].name);
        }else for(int i=1;i<7;i++)if(s.level==GrowthBook.Data.spells[i].level)
            say?.Invoke(GrowthBook.Data.spells[i].name+" 해금!   K에서 장착");
    }
}
