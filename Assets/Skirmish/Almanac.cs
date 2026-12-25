using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Briarwatch.Models;

namespace Briarwatch
{
    public sealed partial class Marches
    {
        public static int Worth(int item)=>worth[item];
        public int LandsOf(House h)=>places.Count(p=>p.owner==h);
    }

    // The encyclopedia. It reads the rules and the current campaign, so it cannot fall out of date.
    public sealed partial class BattleHud
    {
        static readonly string[] chapters={"Settlements","Lords","Houses","Soldiers","Goods","Weapons","Spells","Armor","Companions"};
        static readonly House[] great={House.Tide,House.Thorn,House.Ash};
        const string Bar3="   /   ";

        string[] Entries(int chapter)=>chapter switch {
            0=>World.places.Select(p=>p.name).ToArray(),
            1=>World.lords.Select(l=>l.name).ToArray(),
            2=>great.Select(h=>"House "+h).ToArray(),
            3=>Enumerable.Range(0,16).Select(i=>Marches.RankName((House)(i/4),i%4,2)).ToArray(),
            4=>Enumerable.Range(0,Marches.Goods).Select(i=>((TradeGood)i).ToString()).ToArray(),
            5=>Enumerable.Range(0,Weaponry.Melee+Weaponry.Ranged).Select(ArmName).ToArray(),
            6=>Enumerable.Range(0,Arts.Count).Select(i=>((Art)i).ToString()).ToArray(),
            7=>Enumerable.Range(0,13).Select(i=>i<4?(Mail)i+" armor":Item.Pieces[(i-4)/3,(i-4)%3]).ToArray(),
            _=>Enumerable.Range(0,Marches.Friends).Select(Notables.Pal).ToArray()
        };
        static string ArmName(int i)=>i<Weaponry.Melee?((Weapon)i).ToString():((Launcher)(i-Weaponry.Melee)).ToString();
        static string Holder(House h)=>h==House.Free?"Independent":"House "+h;

        List<(string label,string text)> Entry(int chapter,int n)
        {
            var w=World;
            var lines=new List<(string label,string text)>();
            void Add(string label,string text){if(!string.IsNullOrEmpty(text)) lines.Add((label,text));}
            switch(chapter)
            {
                case 0:
                    var p=w.places[n];
                    Add("Type",p.type.ToString());
                    Add("Held by",Holder(p.owner)+(w.fief[n]?Bar3+"Your fief":""));
                    Add("Garrison",p.troops+" soldiers");
                    Add("Local goods",string.Join(Bar3,Enumerable.Range(0,Marches.Goods).Where(i=>Marches.Exports(n,p.type,i)).Select(i=>((TradeGood)i).ToString())));
                    Add("Speak to",Notables.Name(Notables.Of(n))+Bar3+Notables.Title(Notables.Of(n)));
                    Add("Roads to",string.Join(Bar3,Enumerable.Range(0,Marches.Sites).Where(i=>Marches.Linked(n,i)).Select(i=>w.places[i].name)));
                    Add("Standing",w.standing[n].ToString());
                    Add("People",Marches.PeopleName(Marches.Origin(n))+Bar3+Marches.MoodOf(w.loyal[n]));
                    Add("Walls",p.type==SiteType.Village?"None":p.type==SiteType.Keep || w.Built(n,Works.Walls)?"Strong walls and a ballista":"Walls and a gate");
                    break;
                case 1:
                    var l=w.lords[n];
                    var nature=Marches.NatureOf(n);
                    Add("House",Holder(l.house)+(w.spouse==n?Bar3+"Your spouse":""));
                    Add("Nature",nature.ToString());
                    Add("Advice",nature switch {
                        Nature.Kind=>"Becomes a friend sooner than others. Do not burn villages or keep prisoners.",
                        Nature.Bold=>"Attacks at bad odds. Respects those who fight, and nobody who runs.",
                        Nature.Proud=>"Gifts mean little. Hard to win over, and harder to persuade.",
                        _=>"Gifts mean a lot. Changes sides early, for a high price."});
                    Add("Favor",l.favor.ToString());
                    Add("Friends",string.Join(Bar3,w.Near(n,true).Select(i=>w.lords[i].name)));
                    Add("Rivals",string.Join(Bar3,w.Near(n,false).Select(i=>w.lords[i].name)));
                    Add("Last seen",l.gone?"Left the country":l.cell>0?"Your prisoner":l.held>0?"In captivity":w.Known(n)?$"Day {l.seen}{Bar3}{w.places[Closest(new Vector2(l.sx,l.sy))].name}{Bar3}{l.count} soldiers":"Nobody can say");
                    break;
                case 2:
                    var h=great[n];
                    Add("Fate",w.Gone(h)?$"House {h} ended on day {w.FellOn(h)}.":"");
                    Add("Settlements",w.LandsOf(h).ToString());
                    Add("Lords",string.Join(Bar3,w.lords.Where(x=>x.house==h).Select(x=>x.name)));
                    Add("At war with",string.Join(Bar3,great.Where(x=>x!=h && w.AtWar(h,x)).Select(x=>"House "+x)));
                    Add("Soldiers",h switch {
                        House.Tide=>"Crossbows, shields and healing magic. Trained ranks are hard to kill.",
                        House.Thorn=>"Axes, javelins and quick riders. Trained ranks hit harder.",
                        _=>"Mauls and strong magic. Their best foot soldiers know a spell."});
                    Add("Your bounty",w.bounty[(int)h]>0?w.bounty[(int)h]+" crowns":"None");
                    break;
                case 3:
                    var house=(House)(n/4);int kind=n%4;
                    int[] body={80,55,105,60};
                    Add("House",Holder(house));
                    Add("Branch",DivisionName(kind));
                    string[] places={"First rank","Second rank","Third rank"};
                    for(int t=0;t<3;t++) Add(places[t],Marches.RankName(house,kind,t)+Bar3+(body[kind]+12*t+(house==House.Tide?5*t:0))+" health");
                    for(int t=0;t<2;t++) Add(t==0?"Recruits can also become":"Veterans can also become",Marches.RankName(house,Marches.Branch(kind,t),t+1));
                    Add("Hiring",Marches.HireCost(kind)+" crowns");
                    break;
                case 4:
                    Add("Usual price",Marches.Worth(n)+" crowns");
                    Add("Cheapest in",string.Join(Bar3,Enumerable.Range(0,Marches.Sites).Where(i=>Marches.Exports(i,w.places[i].type,n)).Select(i=>w.places[i].name)));
                    Add("Use",Marches.Edible(n)?"The company eats it. Each kind of food beyond the first adds one morale a day.":(TradeGood)n switch {
                        TradeGood.Iron=>"Weapons at the forge, and work for a smithy.",TradeGood.Timber=>"Weapons at the forge, and siege engines.",
                        TradeGood.Wine=>"Feasts, and orders from lords.",_=>"Trade, workshops and orders."});
                    break;
                case 5: if(n<Weaponry.Melee) Describe(0,n,Add);else Describe(1,n-Weaponry.Melee,Add);break;
                case 6:
                    var art=(Art)n;
                    Add("Effect",Arts.Note(art));
                    Add("Magic power",Arts.Required(art).ToString());
                    Add("Mana",Arts.Cost(art)+(art==Art.Float?" and more every second":""));
                    Add("Next spell after",Arts.Rest(art).ToString("0.#")+" seconds");
                    Add("Known to",Arts.Alone(art)?"Only for the captain":"The captain, mages and trained soldiers");
                    break;
                case 7: Protection(n,Add);break;
                default:
                    int who=Notables.Friend(n);
                    Add("Work",Notables.Title(who));
                    Add("Found in",w.VassalOf(n)>=0?"Your vassal":w.Has(n)?"":w.places[w.Lodging(n)].name);
                    Add("Craft",Marches.Fellows[n].Craft+Bar3+Marches.OfficeUse(Marches.Fellows[n].Craft));
                    if(n<4)
                        Add("Help",n switch {0=>"Saves one casualty in every battle.",1=>"Faster marches, longer sight, better aim and riding.",2=>"One more training point for each victory.",_=>"Stronger spells for the captain."});
                    Add("Likes",Marches.ActName(Marches.Fellows[n].Likes));
                    Add("Cannot stand",Marches.ActName(Marches.Fellows[n].Hates));
                    Add("Now",w.Has(n)?$"With the company{Bar3}Level {w.heroes[n].level}":"Not with you");
                    break;
            }
            return lines;
        }

        int Closest(Vector2 at)
        {
            int best=0;
            for(int i=1;i<Marches.Sites;i++) if((Marches.Map[i]-at).sqrMagnitude<(Marches.Map[best]-at).sqrMagnitude) best=i;
            return best;
        }

        // Slot 0 is melee and slot 1 is ranged.
        // "Fire" is also the word on the spell button, so the kind of damage has its own.
        static string Harm(Wound w)=>w==Wound.Fire?"Burning":w==Wound.Frost?"Freezing":w.ToString();
        void Describe(int slot,int n,Action<string,string> add)
        {
            if(slot==0)
            {
                var tool=battle.Arsenal.weapons[n];
                add("Damage",Harm(tool.wound));
                add("Light and heavy blow",tool.light+Bar3+tool.heavy);
                add("Reach",tool.length.ToString("0.0#")+" metres");
                add("Time for a blow",tool.recovery.ToString("0.0#")+" seconds");
                add("Shield",tool.shield?"Yes":"No");
                add("Family",Weaponry.Families[Marches.Track((Weapon)n)]);
            }
            else
            {
                var kind=Weaponry.Of((Launcher)n);
                add("Damage",Harm(kind.wound)+Bar3+kind.damage);
                add("Shots in a bundle",kind.bundle.ToString());
                add("Time for a shot",kind.reload.ToString("0.0#")+" seconds");
                add("Carried",kind.thrown?"The first bundle is included.":"It needs a bundle of ammunition.");
                add("Family",Weaponry.Families[kind.track]);
            }
            add("Price",Weaponry.Price(slot,n)+" crowns");
            add("Note",Weaponry.Note(slot,n));
        }

        void Protection(int n,Action<string,string> add)
        {
            if(n<4)
            {
                var worn=new Loadout{mail=(Mail)n};
                string Against(Wound hit)=>Armory.Protection(worn,Zone.Torso,hit).ToString();
                add("Against cuts",Against(Wound.Cut));
                add("Against points",Against(Wound.Pierce));
                add("Against blunt blows",Against(Wound.Blunt));
                add("Against magic",Against(Wound.Fire));
                add("Note",worn.mail==Mail.Plate?"Slows you on foot by 15%.":"");
            }
            else
            {
                int part=(n-4)/3,index=(n-4)%3;
                add("Protects",new[]{"The head","The arms, for blows to the body","The legs"}[part]);
                add("Takes off",Armory.Guard(part+4,index,Grade.Plain).ToString());
                add("Price",Marches.PiecePrice(index)+" crowns");
            }
        }

        void Almanac(int chapter=0,int entry=0)
        {
            Overlay=true;land=null;
            var r=Page("Encyclopedia",Middle,0,0,1150,670);
            Write(r,-36,"ENCYCLOPEDIA",28);
            for(int i=0;i<chapters.Length;i++)
            {
                int n=i;
                Slim(Button(r,chapters[i],Top,-482+i*120.5f,-86,116,()=>Almanac(n),i==chapter),42);
            }
            var names=Entries(chapter);
            // Long chapters use two columns.
            int columns=names.Length>16?2:1;
            float wide=columns==2?138:250;
            for(int i=0;i<names.Length;i++)
            {
                int n=i,row=i%((names.Length+columns-1)/columns),column=i/((names.Length+columns-1)/columns);
                Slim(Button(r,names[i],Top,(columns==2?-490:-430)+column*142,-130-row*31,wide,()=>Almanac(chapter,n),i==entry),29);
            }
            var box=Box(r,Top,140,-346,810,460,"1A3540");
            Write(box,-34,names[entry],24,Accent);
            var facts=Entry(chapter,entry);
            float y=-88,step=Mathf.Min(46,372f/facts.Count);
            foreach(var (label,text) in facts)
            {
                Label(box,Top,-280,y,220,step-2,16,Quiet).text=label;
                Wrap(box,y,text,17,Cream,540,step).rectTransform.anchoredPosition=new(120,y);
                y-=step;
            }
            Slim(Button(r,"Back",Top,140,-618,300,()=>HelpPage(0),true),48);
        }
    }
}
