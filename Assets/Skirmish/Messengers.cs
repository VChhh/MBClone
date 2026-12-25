using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Briarwatch.Models;

namespace Briarwatch
{
    public enum Word { News, Come, Gift }

    [Serializable]
    public sealed class Messenger
    {
        public int lord, due;
        public Word word;
    }

    // Riders with a letter for a lord. They take a few days, and nobody has to know the way but them.
    public sealed partial class Marches
    {
        public const int MessengerFee=10, MostMessengers=3;
        public List<Messenger> messengers=new();

        public string Undeliverable(int lord,Word word)
        {
            if((uint)lord>=lords.Length || lords[lord].gone) return "Nobody knows where to find that lord.";
            var l=lords[lord];
            if(l.held>0) return "A prisoner gets no letters.";
            if(l.follow>0) return "That lord rides with you.";
            if(messengers.Count>=MostMessengers) return "All your riders are on the road.";
            if(messengers.Exists(m=>m.lord==lord)) return "A rider is on the way to that lord already.";
            if(word==Word.Come && !Ally(l.house)) return "Only lords of your own side would come.";
            if(word==Word.Gift && cargo[(int)TradeGood.Silk]==0) return "You have no silk to send.";
            return word==Word.Gift && day<l.gift?"A second gift in the same week would look like a bribe.":null;
        }
        public void SendMessenger(int lord,Word word)
        {
            var why=Undeliverable(lord,word);
            if(why!=null){message=why;return;}
            if(!Pay(MessengerFee)) return;
            if(word==Word.Gift) cargo[(int)TradeGood.Silk]--;
            messengers.Add(new Messenger{lord=lord,word=word,due=day+Mathf.Clamp(1+Mathf.RoundToInt((lords[lord].At-Spot).magnitude/450),1,4)});
            message=$"A rider left for {lords[lord].name}. Expect an answer within a few days.";
        }

        // Once a day: letters arrive, and lords who promised to come are on their way.
        void Post()
        {
            for(int i=messengers.Count-1;i>=0;i--)
            {
                var m=messengers[i];
                if(day<m.due) continue;
                messengers.RemoveAt(i);
                var l=lords[m.lord];
                if(l.gone || l.held>0)
                {
                    if(m.word==Word.Gift) cargo[(int)TradeGood.Silk]++;
                    Tell($"The rider came back. {l.name} "+(l.gone?"has left the country.":"is a prisoner."));
                    continue;
                }
                Note(l);
                if(m.word==Word.News) Tell($"A rider found {l.name} near {places[l.at].name} with {l.men} men.");
                else if(m.word==Word.Gift)
                {
                    int worth=GiftWorth(m.lord);
                    l.favor+=worth;l.gift=day+6;
                    Tell($"{l.name} received your silk and is pleased.");
                }
                else if(!Ally(l.house) || l.favor<FriendAt(m.lord) && !Ruler && m.lord!=spouse) Tell(l.name+" read your letter and has other plans.");
                else {l.bid=day+8;Tell($"{l.name} is coming to you with {l.men} men.");}
            }
            for(int i=0;i<lords.Length;i++)
            {
                var l=lords[i];
                if(l.bid==0) continue;
                if(l.bid<=day || l.held>0 || !Ally(l.house)){l.bid=0;continue;}
                if(FightOf(i)!=null || !(l.at==here && !afield) && (l.At-Spot).sqrMagnitude>=70*70) continue;
                l.bid=0;l.follow=6;l.at=here;
                Tell(l.name+" has joined you with "+l.men+" men.");
            }
        }

        bool Lettered()
        {
            messengers??=new();
            messengers.RemoveAll(m=>m==null || (uint)m.lord>=lords.Length || !Enum.IsDefined(typeof(Word),m.word));
            foreach(var l in lords) l.bid=Mathf.Clamp(l.bid,0,day+8);
            return true;
        }
    }

    public sealed partial class BattleHud
    {
        int addressee;
        void MessengerPage()
        {
            var w=World;
            Overlay=true;land=null;
            var r=Page("Messengers",Middle,0,0,1150,650);
            Button(r,"Back",Top,-486,-49,130,WorldPage);
            Write(r,-48,"MESSENGERS",28,Accent);
            Write(r,-88,$"{Marches.MessengerFee} crowns for each rider   /   {w.messengers.Count} of {Marches.MostMessengers} on the road",16,Quiet);
            void Do(Action act){act();battle.SaveWorld();MessengerPage();}
            // One's own lords first.
            var list=Enumerable.Range(0,w.lords.Length).Where(i=>!w.lords[i].gone).OrderBy(i=>w.Ally(w.lords[i].house)?0:1).ThenBy(i=>w.lords[i].house).ToArray();
            if(!list.Contains(addressee)) addressee=list[0];
            int rows=(list.Length+1)/2;
            float step=Mathf.Min(40,470f/rows);
            for(int i=0;i<list.Length;i++)
            {
                int id=list[i];
                Slim(Button(r,w.lords[id].name+"   /   "+w.lords[id].house,Top,-428+i/rows*250,-132-i%rows*step,242,()=>{addressee=id;MessengerPage();},id==addressee),step-3);
            }
            var l=w.lords[addressee];
            var card=Box(r,Top,310,-336,500,440,"1C3944");
            Write(card,-34,l.name,24,Accent);
            Write(card,-70,w.TitleOf(Marches.LordBase+addressee),15,Quiet);
            Wrap(card,-120,l.held>0?"A prisoner gets no letters.":l.follow>0?"Rides with you.":w.Known(addressee)?$"Last seen on day {l.seen} near {w.places[Closest(new Vector2(l.sx,l.sy))].name} with {l.count} men.":"You have no word of this lord.",17,Cream,440,50);
            void Letter(int row,Word word,string text)
            {
                var why=w.Undeliverable(addressee,word);
                Slim(Button(card,text,Top,0,-184-row*78,440,()=>Do(()=>w.SendMessenger(addressee,word)),why==null),46);
                if(why!=null) Write(card,-218-row*78,why,13,Quiet);
            }
            Letter(0,Word.News,"Ask for news");
            Letter(1,Word.Come,"Ask to ride with you");
            Letter(2,Word.Gift,$"Send a gift of silk   /   +{w.GiftWorth(addressee)} favor");
            Report(r,-618);
        }
    }
}
