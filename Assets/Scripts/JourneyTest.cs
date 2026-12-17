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
                if(g==null){Debug.LogError("QA save missing or invalid");Application.Quit(1);return;}
                Debug.Log("RESUMED "+z+" stage="+s.stage[z]+" level="+s.level+" hp="+s.hp+" rebirths="+s.rebirths+" form="+(s.FormIndex+1)+" slots="+string.Join(",",s.slots)+" wardrobe="+string.Join(",",s.wardrobe));
                return;
            }
            Begin(false);Debug.Log("JOURNEY START");return;
        }
        if(Flag("-checkSave")){
            if(clock>=4&&step++==0)Shot("Resumed");
            if(clock>5)Application.Quit();return;
        }
        if(page==Page.End&&s.rebirths==0&&Flag("-secondSpring")){
            Debug.Log("FIRST END level="+s.level+" seconds="+simTicks/60+" retries="+retries);
            Action(500);Action(503);Action(504);
            Debug.Log("REBIRTH count="+s.rebirths+" level="+s.level+" atk="+s.Attack+" hp="+s.hp+" skills="+s.unlocked);
            simTicks=retries=0;return;
        }
        if(page==Page.End||simTicks>60*24000||retries>12){
            if(step++==0){
                Debug.Log("JOURNEY RESULT "+page+" z="+z+" stage="+s.stage[z]+" level="+s.level+" seconds="+simTicks/60+" retries="+retries+" "+Goal());
                Shot("JourneyResult");Save();
            }
            if(step>8)Application.Quit();return;
        }
        if(page==Page.Dead||g.dead){Action(15);retries++;return;}
        if(page==Page.Talk){Respond();return;}
        if(!g.InTrail&&s.stage[z]==4&&z<4){Action(41+z);return;}
        if(!photographed[z]&&s.stage[z]==2&&g.boss!=null&&g.boss.wind>.1f){
            photographed[z]=true;Shot("Keeper"+z);return;
        }
        if(!g.InTrail&&s.stage[z]==1&&s.kills[z]>=book.goal[z]&&s.elite[z]>0&&s.flowers[z]>=g.FlowersNeeded&&!g.NeedChest&&g.RitualDone&&s.Done(z)<s.Required){
            for(int k=Trails.Start(z);k<Trails.Start(z)+8;k++){
                if(!s.Open(k))continue;
                Debug.Log("ROUTE "+k+" seconds="+simTicks/60+" level="+s.level+" atk="+s.Attack+" gold="+s.gold);
                ExtraAction(600+k);return;
            }
        }
        for(int i=0;i<1500;i++){
            simTicks++;int stage=s.stage[z];
            if(g.InTrail){
                int id=s.active,stop=g.Stop;
                V delta=g.guide-g.pos;
                var skillTarget=g.Select();
                motion=delta.magnitude<.26f?V.zero:delta.normalized;
                if(s.hp<s.Life*.52f&&g.Block(3)==null)g.Use(3,motion);
                if(s.hp<s.Life*.76f&&g.Why(2)==null)g.CastSlot(2,V.zero);
                if(skillTarget!=null){
                    V aim=skillTarget.pos-g.pos;
                    for(int k=4;k>=0;k--)if(k!=2&&g.Why(k)==null)g.CastSlot(k,aim);
                    if(skillTarget.Boss&&skillTarget.wind>0&&skillTarget.wind<.27f&&skillTarget.Threat(g.pos)&&g.Block(0)==null)
                        g.Use(0,V.Perpendicular(aim.normalized));
                }
                if(g.Offer!=null)g.QuickEquip();
                g.Tick(1f/60,motion);
                if(g.dead||s.active!=id||g.Stop!=stop||simTicks%36000==0){
                    Debug.Log("STOP "+id+"."+stop+" "+Trails.all[id].events[stop]+" seconds="+simTicks/60+" hp="+s.hp+" level="+s.level+" progress="+g.score+" pos="+g.pos);
                    if(!g.InTrail)Loaded();return;
                }
                continue;
            }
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
                if(target!=null&&dpos.magnitude<3.5f&&g.Why(4)==null)g.CastSlot(4,dpos);
                if(dpos.magnitude<3.5f&&g.Block(1)==null)g.Use(1,motion);
                if(dpos.magnitude<6&&g.Block(2)==null)g.Use(2,dpos);
            }
            for(int j=s.bag.Count-1;j>=0;j--)if(s.bag[j].Value>s.Bonus(s.bag[j].slot))s.Equip(j);
            g.Tick(1f/60,motion);
            if(stage==1&&s.elite[z]>0&&s.kills[z]>=book.goal[z]&&s.flowers[z]>=g.FlowersNeeded&&!g.NeedChest&&g.RitualDone&&s.Done(z)<s.Required)return;
            if(s.stage[z]!=stage||g.dead||simTicks%18000==0){
                Debug.Log("JOURNEY "+z+" stage="+s.stage[z]+" seconds="+simTicks/60+" hp="+s.hp+" pos="+g.pos+" dest="+dest+" "+Goal());return;
            }
        }
    }
}
