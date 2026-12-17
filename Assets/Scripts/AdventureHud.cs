using UnityEngine;
using static UnityEngine.Mathf;
using static Paper;
using V=UnityEngine.Vector2;

public partial class GardenGame {
    static readonly string[] manaLabels=new string[12];
    static string TimeLabel(float time)=>((int)time/3600)+"시간 "+((int)time/60%60)+"분";
    static string Delta(Gear item,int prior){
        int diff=item.Value-prior;
        float value=diff*(item.slot==2?5:item.slot==6?2:item.slot==5?.6f:item.slot==4?-.6f:1);
        if(item.slot==4)value=.6f*(Min(prior,35/.6f)-Min(item.Value,35/.6f));
        return (item.slot==4?"회피 대기":item.Stat)+" "+value.ToString("+0.#;-0.#;0")+(item.slot==5||item.slot==4?"%":"");
    }
    void SkillHud(float w,float h){
        ui.Button(500,touch?"성장 · 기술":"성장 · 기술  K",115,223,168,48,true,20);
        ui.Button(501,touch?"탐험길":"탐험길  J",282,223,142,48,false,20);
        float y=h-89;
        for(int i=0;i<5;i++){
            float x=w-664+i*98;
            int id=s.slots[i];bool ready=g.Why(i)==null;
            bool unique=i==4;
            var def=id>=0?GrowthBook.Data.spells[id]:null;
            ui.Circle(x,y,91,ink);ui.Circle(x,y,85,unique?gold:def==null?C(0x94a999):C(0xbfe8b3));
            ui.Circle(x,y,76,unique?C(0x704176):def==null?C(0x485653):teal);
            if(def!=null){
                ui.Icon(art.prop[def.icon],x,y,67);
                if(!ready){
                    ui.Circle(x,y,77,C(0x172032,.65f));
                    ui.T(g.waits[id]>0?cooldownLabels[Min(30,CeilToInt(g.waits[id]))]:s.mp<def.cost?"MP":"최대",x,y,25,white);
                }
                ui.Pill(x,y-44,76,25,shade);ui.T(manaLabels[id]??(manaLabels[id]=def.cost+" MP"),x,y-44,16,C(0x91eaff));
            }else ui.T("+",x,y,37,light);
            ui.Pill(x,y+46,83,30,unique?C(0x784481):shade);
            ui.T(unique?(touch?"진화":"V 진화"):touch?(def==null?"장착":"기술 "+(i+1)):keys[i],x,y+46,18,white);
            if(ui.Touch(def==null?500:540+i,x,y,93,117)&&!touch&&def!=null&&notice<=0){
                ui.Pill(w-563,h-178,305,40,shade);
                ui.T(def.name+"   "+def.cd+"초",w-563,h-178,19,white);
            }
        }
        for(int i=0;i<2;i++){
            float x=w-166+102*i;int index=i==0?3:0;
            ui.Circle(x,y,92,ink);ui.Circle(x,y,85,light);ui.Circle(x,y,76,teal);
            ui.Icon(art.prop[i==0?5:11],x,y,65);
            if(g.Block(index)!=null){
                ui.Circle(x,y,76,C(0x172032,.59f));
                ui.T(g.cd[index]>0?cooldownLabels[Min(30,CeilToInt(g.cd[index]))]:s.potions>0?"최대":"없음",x,y,20,white);
            }
            if(i==0)ui.Bold(Value(4,s.potions,"x"),x+21,y-35,21,white,ink);
            ui.Pill(x,y+46,87,30,shade);ui.T(i==0?touch?"물약":"1 물약":touch?"회피":"Space",x,y+46,18,light);
            ui.Touch(20+index,x,y,96,117);
        }
        if(touch){
            float ax=w-74,ay=h-231;
            ui.Circle(ax,ay,109,ink);ui.Circle(ax,ay,102,gold);ui.Circle(ax,ay,93,teal);
            ui.Icon(art.prop[8],ax,ay-9,77);
            ui.Pill(ax,ay+40,96,34,shade);ui.T("공격",ax,ay+40,21,light);
            ui.Touch(508,ax,ay,116,124);
        }
        Gear offer=g.Offer;
        if(offer==null||page!=Page.Play)return;
        float xx=w-(touch?336:210),yy=h-235;
        int before=s.Bonus(offer.slot);
        ui.Panel(xx,yy,383,137,teal);ui.Panel(xx,yy,375,129,light);
        ui.Icon(art.prop[gearArt[offer.slot]],xx-142,yy-13,71);
        ui.T(book.grades[offer.rank]+"   "+offer.Name,xx+16,yy-40,21,C(rarity[offer.rank]));
        ui.T("+"+before+"  →  +"+offer.Value+"     "+Delta(offer,before),xx+18,yy-12,19,ink);
        ui.Button(505,touch?"바로 장착":"Z   바로 장착",xx+46,yy+28,199,41,true,20);
        ui.Button(506,"닫기",xx+148,yy-35,62,34,false,16);
        ui.Bar(xx-103,yy+31,97,12,g.remaining/8,leaf);
    }
    void TrailHud(float w,float h){
        Pin(g.guide,14,C(0x71faff));
        if(g.Event==TaskKind.Harvest)for(int i=0;i<3;i++)if((g.taken&(1<<i))==0)Pin(g.drops[i],8,gold);
        if(g.Event==TaskKind.Echo){
            for(int i=0;i<3;i++){
                V pt=ScreenPos(g.Way(g.score+i)+V.up*1.96f);
                ui.Circle(pt.x,pt.y,42,i==0?teal:shade);ui.T((g.score+i+1).ToString(),pt.x,pt.y,24,i==0?gold:white);
            }
        }
        if(!g.shield){
            V p=ScreenPos(g.guide+V.up*1.85f);
            float px=Clamp(p.x,49,w-49),py=Clamp(p.y,149,h-208);
            if(px<380&&py<284)py=284;
            if(px>w-353&&py<337)py=337;
            if(g.Offer!=null&&px>w-425&&py>h-335)py=h-335;
            if((g.guide-g.pos).magnitude>3.2f){
                ui.Circle(px,py,42,teal);
                ui.T(g.Event==TaskKind.Echo?(g.score+1).ToString():"!",px,py,26,gold);
            }
        }
        string tip=Trails.tips[(int)g.Event];
        if(g.Event==TaskKind.Harvest)tip+="   "+g.load+"/3";
        if(g.Event==TaskKind.Courier&&g.load==1)tip="편지를 가지고 깃발까지!   회피하면 편지가 떨어져.";
        float x=w/2;
        ui.Pill(x,181,632,43,shade);ui.T(tip,x,181,20,white);
        if(g.meter>0)ui.Bar(x,211,330,16,g.meter,gold);
    }
}
