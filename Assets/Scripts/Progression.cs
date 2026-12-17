using System;
using UnityEngine;
using static UnityEngine.Mathf;

public partial class Journey {
    public const int Limit=60;
    public int[] routes=new int[Trails.Count], wardrobe=new int[5],slots={0,-1,-1,-1,7};
    public int unlocked=129,formsSeen=1,rebirths,active=-1;
    public float seconds,allSeconds;
    public int Pet=>companion==0?-1:(companion-1)%4;
    public int PetBoost(int type)=>Pet==type?GrowthBook.Data.petPower[type]:0;
    public int FormIndex=>GrowthBook.Data.Index(level);
    public Form Form=>GrowthBook.Data.forms[FormIndex];
    public int Need=>100+level*8;
    public int Done(int area){
        if(area==0)return 0;
        int count=0;
        for(int i=0;i<8;i++)if(routes[Trails.Start(area)+i]==4)count++;
        return count;
    }
    public int Required=>rebirths==0?8:4;
    public bool Open(int id){
        if(id<0||id>=routes.Length||id/8+1!=zone||stage[zone]==0||routes[id]==4)return false;
        int start=Trails.Start(zone);
        for(int i=0;i<(id%8/2)*2;i++)if(routes[start+i]<4)return false;
        return true;
    }
    public bool Known(int id)=>id>=0&&id<12&&(unlocked&(1<<id))!=0;
    public bool Assign(int slot,int id){
        if(slot<0||slot>=4||id<0||id>=7||!Known(id))return false;
        int old=Array.IndexOf(slots,id);
        if(old>=0)slots[old]=slots[slot];
        slots[slot]=id;return true;
    }
    public void Refresh(){
        var cfg=GrowthBook.Data;
        int previous=unlocked;unlocked=0;
        for(int i=0;i<7;i++)if(level>=cfg.spells[i].level){
            unlocked|=1<<i;
            if((previous&(1<<i))==0&&Array.IndexOf(slots,i)<0){
                int n=Array.IndexOf(slots,-1,0,4);if(n>=0)slots[n]=i;
            }
        }
        for(int i=0;i<=FormIndex;i++){formsSeen|=1<<i;unlocked|=1<<cfg.forms[i].special;}
        slots[4]=Form.special;
    }
    public void Register(Gear item){wardrobe[item.rank]|=1<<item.slot;}
    public bool Set(int rank)=>wardrobe[rank]==127;
    public bool Pack(int group)=>((album>>(group*4))&15)==15;
    public int CollectionAttack {get{int a=0;for(int i=0;i<5;i++)if(Set(i))a+=GrowthBook.Data.setAttack[i];return a;}}
    public int CollectionLife {get{int a=0;for(int i=0;i<4;i++)if(Pack(i))a+=GrowthBook.Data.packLife[i];return a;}}
    public int CollectionArmor {get{int a=0;for(int i=1;i<5;i++)if((formsSeen&(1<<i))!=0)a+=GrowthBook.Data.evolutionArmor[i];return a;}}
    public int CollectionMana=>formsSeen==31?GrowthBook.Data.collectionMana:0;
    public int Attack=>RoundToInt((16+3*(level-1)+Form.attack+Bonus(0)+Bonus(3)+CollectionAttack+rebirths*GrowthBook.Data.rebirthAttack)*(1+PetBoost(2)*.01f));
    public int Defense=>level*2+Bonus(1)+Form.armor+CollectionArmor+rebirths*GrowthBook.Data.rebirthDefense;
    public int Life=>120+14*(level-1)+Bonus(2)*5+Form.life+CollectionLife+rebirths*GrowthBook.Data.rebirthLife;
    public int Mana=>60+2*(level-1)+Bonus(6)*2+Form.mana+CollectionMana;
    public bool CanRebirth=>stage[4]==4;
    public Journey Reborn(){
        if(!CanRebirth)return null;
        var n=new Journey{rebirths=rebirths+1,formsSeen=formsSeen,album=album,companion=companion,
            wardrobe=(int[])wardrobe.Clone(),allSeconds=allSeconds};
        n.Refresh();n.hp=n.Life;n.mp=n.Mana;return n;
    }
    public void Upgrade(){
        if(version==1){
            routes=new int[32];wardrobe=new int[5];active=-1;formsSeen=0;
            slots=new[]{-1,-1,-1,-1,-1};unlocked=0;
            xp=RoundToInt(xp*Need/(24f+level*5));version=2;
        }
        if(worn!=null&&wardrobe?.Length==5){
            foreach(var item in worn)if(item!=null)Register(item);
            foreach(var item in bag)Register(item);
        }
        Refresh();
    }
    bool ValidGrowth(){
        if(routes?.Length!=32||slots?.Length!=5||wardrobe?.Length!=5||active< -1||active>=32||rebirths<0)return false;
        if(active>=0&&(active/8+1!=zone||routes[active]>=4))return false;
        if(formsSeen<1||formsSeen>31||album<0||album>65535||companion<0||companion>16||
            (companion>0&&(album&(1<<(companion-1)))==0))return false;
        foreach(int mask in wardrobe)if(mask<0||mask>127)return false;
        foreach(int n in routes)if(n<0||n>4)return false;
        for(int i=0;i<4;i++)if(slots[i]!=-1&&(!Known(slots[i])||slots[i]>=7||Array.IndexOf(slots,slots[i])!=i))return false;
        return slots[4]==Form.special;
    }
}
