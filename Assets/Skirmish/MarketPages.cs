using System;
using System.Collections.Generic;
using UnityEngine;

namespace Briarwatch
{
    public sealed partial class BattleHud
    {
        RectTransform MarketPanel(string key,string title,Action back)
        {
            var r=Page(key,Middle,0,0,1170,668);
            Box(r,Top,0,-2,1170,4,Accent);
            Button(r,"Back",Top,-481,-57,142,back);
            Write(r,-56,title,30);
            Label(r,Top,456,-56,218,48,18,Accent).text=$"{World.crowns} crowns";
            Box(r,Top,0,-105,1100,2,"365661");
            return r;
        }

        void AtCounter(Action act,Action refresh)
        {
            act();
            battle.SaveWorld();
            refresh();
        }

        void BankPage()
        {
            var w=World;
            var r=MarketPanel("Guild","GUILD BANK",WorldPage);
            Write(r,-142,$"{w.Site.name}    /    Day {w.day}    /    +{w.Income} crowns, -{w.Wages} wages daily",18,Quiet);
            var vault=Box(r,Top,-275,-377,526,372,"19353F");
            var loans=Box(r,Top,275,-377,526,372,"19353F");
            Write(vault,-46,$"Savings   /   {w.savings} crowns",24,Accent);
            Wrap(vault,-139,"Each 100 crowns earns one crown in seven days. Only the first 1000 earns interest. All friendly towns share your account.",18,Cream,458,132);
            Write(loans,-46,$"Balance due   /   {w.balanceDue} crowns",24,Accent);
            Write(loans,-97,w.balanceDue>0?$"Due on day {w.dueDay}":$"Repay {Marches.Repayment} in {Marches.Term} days",19);
            Wrap(loans,-162,"After the deadline the guild takes up to 10 crowns a day after wages until the balance is clear.",17,Quiet,462,96);
            void Deal(RectTransform parent,int row,string text,JournalEntry action)
            {
                Button(parent,text,Top,0,-247-row*68,460,()=>AtCounter(()=>w.Account(action),BankPage),row==0);
            }
            Deal(vault,0,"Deposit   "+Mathf.Min(100,10000-w.savings),JournalEntry.Deposit);
            Deal(vault,1,"Take out   "+Mathf.Min(100,w.savings),JournalEntry.Withdraw);
            Deal(loans,0,"Borrow   "+Marches.Principal,JournalEntry.Borrow);
            Deal(loans,1,"Repay   "+Mathf.Min(w.crowns,w.balanceDue),JournalEntry.Repay);
            Write(r,-611,battle.SaveProblem??w.message,17,Accent,72);
        }

        void PriceBook(int item=0,int page=0)
        {
            var w=World;
            var r=MarketPanel("Prices","PRICE BOOK",WorldPage);
            for(int i=0;i<Marches.Goods;i++)
            {
                int n=i;
                Button(r,((TradeGood)i).ToString(),Top,-488+i*122,-155,116,()=>PriceBook(n),n==item);
            }
            var known=new List<int>();
            for(int site=0;site<Marches.Sites;site++) if(w.Quote(site,item)>0) known.Add(site);
            known.Sort((a,b)=>w.Quote(b,item).CompareTo(w.Quote(a,item)));
            int pages=Mathf.Max(1,(known.Count+4)/5);
            string[] headings={"Settlement","Seen","Buy","Sell","Journey"};
            for(int i=0;i<headings.Length;i++) Label(r,Top,-416+i*173,-216,175,40,16,Accent).text=headings[i];
            if(known.Count==0) Write(r,-373,"Visit a market to record its prices.",18,Quiet);
            for(int i=page*5;i<Mathf.Min(known.Count,page*5+5);i++)
            {
                int s=known[i],price=w.Quote(s,item);
                bool local=!w.afield && s==w.here;
                var row=Box(r,Top,0,-265-57*(i%5),1080,53,local?"285659":"19353F");
                string[] cells={w.places[s].name,local && !w.Wanted(w.Site.owner)?"Here":$"Day {w.marketDays[s]}",price.ToString(),
                    w.Offered(price).ToString(),local?"-":$"{Mathf.CeilToInt(w.DaysTo(Marches.Map[s])*24)} h"};
                for(int j=0;j<cells.Length;j++) Label(row,Middle,-416+j*173,0,175,50,17,Cream).text=cells[j];
                if(!local && !battle.InTown)
                    Slim(Button(row,"March here",Middle,440,0,154,()=>Change(()=>{w.MarchTo(s);tab=0;})),43);
            }
            Write(r,-553,"Last known prices, highest first. Prices can change on the road.",16,Quiet);
            Write(r,-609,$"{page+1} / {pages}",17);
            if(page>0) Button(r,"Previous",Top,-358,-606,258,()=>PriceBook(item,page-1));
            if(page+1<pages) Button(r,"Next",Top,358,-606,258,()=>PriceBook(item,page+1));
        }

        int forgeBlade, forgeGrip, forgeKind;
        void ForgePage(bool street=false)
        {
            var w=World;
            void Refresh()=>ForgePage(street);
            void Back(){if(street) Smith();else WorldPage();}
            var r=MarketPanel("Forge","TOWN FORGE",Back);
            Write(r,-138,$"Day {w.day}    /    Iron   {w.cargo[1]}    /    Timber   {w.cargo[3]}    /    {w.Workmanship}    /    Weapons made {w.forged}",18);
            Write(r,-178,w.lastForged==w.day?"The forge is cooling until tomorrow.":"Make one weapon a day. After four pieces you can make fine weapons.",16,Quiet);
            // Magic weapons come from mages, so the smith makes only the others.
            for(int i=0;i<Weaponry.FirstMagicBlade;i++)
            {
                int n=i;
                Slim(Button(r,((Weapon)i).ToString(),Top,(i%6-2.5f+(i>5?.5f:0))*177,-224-i/6*48,170,()=>{forgeKind=n;Refresh();},forgeKind==i),42);
            }
            var kind=(Weapon)forgeKind;
            var make=Box(r,Top,0,-336,1052,72,"19353F");
            Label(make,Middle,-300,0,430,60,16,Cream).text=$"{kind}   /   {Marches.IronNeeded(kind,forgeBlade)} iron and {Marches.WoodNeeded(kind,forgeGrip)} timber\n"+Weaponry.Note(0,forgeKind);
            Slim(Button(make,"Make for pack",Middle,343,0,298,()=>AtCounter(()=>w.Forge(kind,false,forgeBlade,forgeGrip),Refresh)),50);
            var order=Box(r,Top,0,-446,1052,132,"19353F");
            Label(order,Middle,-170,24,690,44,21,Accent).text=$"Town order    /    {w.Commission}    /    +{w.Fee} crowns";
            Label(order,Middle,-170,-24,690,48,16,Cream).text=$"+20 XP    /    +4 standing    /    New order on day {w.OrderPeriod*4+1}";
            if(!w.Filled) Button(order,"Make and deliver",Middle,343,0,298,()=>AtCounter(()=>w.Forge(w.Commission,true),Refresh),true);
            else Label(order,Middle,343,0,298,48,18,Quiet).text="Order filled";
            Slim(Button(r,$"Blade   /   {Parts.Blades[forgeBlade]}\n{Parts.BladeUse[forgeBlade]}",Top,-267,-546,518,()=>{forgeBlade=(forgeBlade+1)%3;Refresh();},forgeBlade>0),54);
            Slim(Button(r,$"Grip   /   {Parts.Grips[forgeGrip]}\n{Parts.GripUse[forgeGrip]}",Top,267,-546,518,()=>{forgeGrip=(forgeGrip+1)%3;Refresh();},forgeGrip>0),54);
            Write(r,-610,battle.SaveProblem??w.message,17,Accent,70);
        }
    }
}
