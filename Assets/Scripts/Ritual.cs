using UnityEngine;
using V=UnityEngine.Vector2;

public sealed partial class Field {
    static readonly V[] grove={new V(-4,6.8f),new V(8,-6),new V(12,5.5f)};
    static readonly V[] glades={new V(5,5.8f),new V(-5,-5.3f),new V(10,0)};
    public int seal;
    public bool shield,escort;
    public float charge;
    public bool Rescue=>!InTrail&&z==1&&s.stage[1]==1&&s.kills[1]>=book.goal[1]&&s.butterflies<3;
    public int BloomsNeeded=>z==1?3:1;
    public bool RitualDone=>(z!=1||s.butterflies==3)&&s.blooms[z]>=BloomsNeeded;
    public bool Bloom=>!InTrail&&z>0&&s.stage[z]==1&&!Rescue&&s.kills[z]>=book.goal[z]&&s.elite[z]>0&&s.flowers[z]>=FlowersNeeded&&!NeedChest&&!RitualDone;
    public V Flower=>shield?glades[seal==0?0:1]:Rescue?escort?fox:grove[s.butterflies]:glades[(s.blooms[z]+z-1)%3];
    public float Duration=>shield?2.35f:z==1?9:6;
    float volley;
    public void Ritual(float dt){
        if(stress||z==0||InTrail)return;
        if(Rescue){
            if(V.Distance(Flower,pos)>1.5f)return;
            if(!escort){escort=true;say?.Invoke("나비가 따라와!   서쪽의 보리에게 데려가자");}
            else{
                escort=false;s.butterflies++;s.potions++;s.gold+=30;s.hp=s.Life;
                say?.Invoke("나비를 구했어!   "+s.butterflies+" / 3     물약 +1");save?.Invoke();
            }
            sound?.Invoke(3);return;
        }
        if(!Bloom&&!shield)return;
        if(V.Distance(Flower,pos)<2.1f){
            if(charge<=0)volley=.7f;
            charge+=dt;
            if(!shield&&(volley-=dt)<0){
                volley=1.75f;
                int count=z+2;
                for(int i=0;i<count;i++){
                    V aim=Rotate(V.right,360f*i/count+elapsed*65);
                    Fire(Flower+aim*5,-aim);
                }
            }
            if(charge>=Duration){
                charge=0;
                if(shield){
                    shield=false;seal++;boss.wind=0;boss.cd=2.1f;
                    say?.Invoke("방패가 사라졌어!   지금이 기회야");
                }else{
                    s.blooms[z]++;s.gold+=50;s.potions++;s.hp=s.Life;
                    say?.Invoke("소원꽃이 피었어!   체력 회복 · 물약 +1");
                }
                sound?.Invoke(3);Pop(pos,9,.7f,Color.white);save?.Invoke();
            }
        }
    }
}
