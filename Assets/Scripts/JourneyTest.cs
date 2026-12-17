using System.IO;
using UnityEngine;
using V=UnityEngine.Vector2;

public partial class GardenGame {
    int simTicks,retries;
    bool[] photographed=new bool[5];
    // Drives the same interactions and combat as the player. No damage, loot or position overrides.
    partial void TourJourney(){
        if(g==null){
            if(Flag("-checkSave")){
                Begin(true);
                Debug.Log("RESUMED "+z+" stage="+s.stage[z]+" level="+s.level+" hp="+s.hp);
                Shot("Resumed");return;
            }
            Begin(false);Debug.Log("JOURNEY START");return;
        }
        if(Flag("-checkSave")){if(clock>2)Application.Quit();return;}
        if(page==Page.End||simTicks>60*900||retries>12){
            if(step++==0){
                Debug.Log("JOURNEY RESULT "+page+" z="+z+" stage="+s.stage[z]+" level="+s.level+" seconds="+simTicks/60+" retries="+retries+" "+Goal());
                Shot("JourneyResult");Save();
            }
            if(step>8)Application.Quit();return;
        }
        if(page==Page.Dead||g.dead){Action(15);retries++;return;}
        if(page==Page.Talk){Respond();return;}
        if(s.stage[z]==4&&z<4){Action(41+z);return;}
        if(!photographed[z]&&s.stage[z]==2&&g.boss!=null&&g.boss.wind>.1f){
            photographed[z]=true;Shot("Keeper"+z);return;
        }
        for(int i=0;i<9;i++){
            simTicks++;int stage=s.stage[z];
            V dest=g.fox;Critter target=null;float distance=999;
            if(stage==1||stage==2){
                if(stage==2)target=g.boss;
                else if(s.kills[z]<book.goal[z]||s.elite[z]==0){
                    foreach(var enemy in g.mobs){
                        if(!enemy.Alive||s.kills[z]>=book.goal[z]&&!enemy.Elite)continue;
                        float d=V.Distance(g.pos,enemy.pos);
                        if(d<distance){distance=d;target=enemy;}
                    }
                }else if(g.NeedChest)dest=g.chest;
                else if(s.flowers[z]<g.FlowersNeeded){
                    for(int k=0;k<4;k++)if((s.harvest[z]&(1<<k))==0&&V.Distance(g.pos,g.plants[k])<distance){
                        dest=g.plants[k];distance=V.Distance(g.pos,dest);
                    }
                }
            }
            bool guiding=g.Rescue||g.Bloom||g.shield;
            if(guiding){dest=g.Flower;target=null;}
            if(target!=null)dest=target.pos;
            V dpos=dest-g.pos;
            if(!guiding&&target==null&&dpos.magnitude<1.32f&&g.Nearby()!=0){Interact();return;}
            motion=target!=null&&dpos.magnitude<1.48f?V.zero:dpos.normalized;
            foreach(var rock in g.walls){
                if(Field.Segment(rock.pos,g.pos,dest)<rock.Radius+.3f&&V.Distance(rock.pos,g.pos)<2.2f){
                    V side=V.Perpendicular(motion);
                    motion=(motion+side*(V.Dot(side,g.pos-rock.pos)>=0?2.3f:-2.3f)).normalized;
                }
            }
            if(s.hp<s.Life*.5f&&g.Block(3)==null)g.Use(3,motion);
            if(guiding&&dpos.magnitude<.2f)motion=V.zero;
            if(target!=null||guiding){
                foreach(var m in g.mobs)if(m.wind>0&&m.wind<.26f&&m.Threat(g.pos)&&g.Block(0)==null){
                    g.Use(0,V.Perpendicular(dpos.normalized));break;
                }
                if(dpos.magnitude<3.5f&&g.Block(1)==null)g.Use(1,motion);
                if(dpos.magnitude<6&&g.Block(2)==null)g.Use(2,dpos);
            }
            for(int j=s.bag.Count-1;j>=0;j--)if(s.bag[j].Value>s.Bonus(s.bag[j].slot))s.Equip(j);
            g.Tick(1f/60,motion);
            if(s.stage[z]!=stage||g.dead){
                Debug.Log("JOURNEY "+z+" stage="+s.stage[z]+" seconds="+simTicks/60+" hp="+s.hp);return;
            }
        }
    }
}
