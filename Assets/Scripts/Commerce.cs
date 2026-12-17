using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class Field {
    public Merchant Trader=>GrowthBook.Data.merchants[z];
    public Gear Stock(int slot)=>new Gear{slot=slot,level=Trader.level,rank=Trader.rank};
    public int Cost(int slot)=>Trader.price+(slot==0||slot==3?Trader.price/4:0);
    public bool Buy(int slot){
        if(dead||slot<0||slot>=7||Nearby()!=9||s.gold<Cost(slot))return false;
        s.gold-=Cost(slot);Acquire(Stock(slot));sound?.Invoke(3);return true;
    }
    readonly List<Gear> queue=new List<Gear>(7);
    public float remaining;
    public Gear Offer {
        get{
            while(queue.Count>0){
                var item=queue[0];
                if(item.Better(s.Bonus(item.slot))&&s.bag.Contains(item))return item;
                Dismiss();
            }
            return null;
        }
    }
    public void Dismiss(){if(queue.Count>0)queue.RemoveAt(0);remaining=8;}
    public bool QuickEquip(){
        var item=Offer;if(item==null||dead)return false;
        s.Equip(s.bag.IndexOf(item));Dismiss();sound?.Invoke(3);save?.Invoke();return true;
    }
    public void Acquire(Gear item){
        s.Register(item);s.bag.Add(item);NotifyGear(item);save?.Invoke();
    }
    public void NotifyGear(Gear item){
        if(!item.Better(s.Bonus(item.slot)))return;
        for(int i=0;i<queue.Count;i++)if(queue[i].slot==item.slot){
            if(item.Value>queue[i].Value){queue[i]=item;if(i==0)remaining=8;}
            return;
        }
        if(queue.Count==0)remaining=8;
        queue.Add(item);
    }
    void OfferTick(float dt){if(queue.Count>0&&(remaining-=dt)<=0)Dismiss();}
}
