using System;
using UnityEngine;

namespace Briarwatch
{
    // Places on the open map that nobody owns, and the companions' own stories, which lead to four of them.
    public sealed partial class Marches
    {
        public const int MarkBase=200;
        public static readonly (string name,string about,Vector2 at)[] Marks={
            ("the Fever House","A farm that became a hospital",new(-352,-2)),
            ("the Charcoal Camp","Smoke without woodcutters",new(262,-84)),
            ("the Toll Stones","Nine stones and a barricade",new(66,-250)),
            ("the Hollow Barrow","A grave older than the keeps",new(398,96)),
            ("the Bell Shrine","A bell with no tower",new(-318,322)),
            ("the Drowned Chapel","Dry at low water",new(-142,-398)),
            ("the Old Mill","The wheel has stopped",new(4,268)),
            ("the Wreck","A hull on the strand",new(-520,120))
        };
        // 0 not found yet, 1 found, 2 finished.
        public int[] explored=new int[8];
        public int prayed;
        // The place whose defenders the company is fighting, or -1.
        public int duty=-1;
        // How far each companion's story has come: 0 not told, 1 asked for help, 2 done, 3 rewarded.
        public int[] bond=new int[4];

        void Reveal(int mark){if(explored[mark]==0) explored[mark]=1;}
        void Assail(int mark,int men)
        {
            duty=mark;raid=-1;hunted=true;ambush=Mathf.Clamp(men,4,40);
            message=$"{ambush} of them are ready for you.";
        }
        // The defenders of a place are beaten.
        void Cleared()
        {
            int mark=duty;
            duty=-1;explored[mark]=2;
            int found=90+level*10;
            crowns+=found;
            if(mark<3 && bond[mark]==1) bond[mark]=2;
            message+=$"   /   Found {found} crowns at {Marks[mark].name}";
        }

        Speech Explore(int mark)
        {
            var s=new Speech();
            bool open=explored[mark]!=2;
            Reveal(mark);
            void Done(string text){explored[mark]=2;message=text;}
            void Treasure(string text){var rng=new System.Random(day*31+mark);int slot=rng.Next(3);Done(text+" "+Stow(new Item(slot,slot<2?Weaponry.Find(rng,slot):rng.Next(3),Grade.Fine))+".");}
            bool Give(int item,int n)
            {
                if(cargo[item]<n){message=$"That needs {n} {Good(item)}. You hold {cargo[item]}.";return false;}
                cargo[item]-=n;return true;
            }
            switch(mark)
            {
                case 0:
                    s.Line=open?"Nine beds, eleven patients, and a girl of twelve who runs the place. She has stopped asking for a doctor.":"The windows are open and somebody has planted beans.";
                    if(!open) break;
                    if(bond[0]==1 && Has(0)) s.Add("Let Sela work.   2 salt and 1 wine",()=>
                    {
                        if(cargo[4]<2 || cargo[5]<1){message="Sela needs two loads of salt and one of wine.";return;}
                        cargo[4]-=2;cargo[5]--;bond[0]=2;Favor(1,15);
                        Done("It took her two nights. Everyone who could be saved was saved.");
                    });
                    s.Add("Leave them food.   3 grain",()=>{if(!Give(0,3)) return;Favor(1,8);Favor(9,8);renown+=2;if(bond[0]==1){message="They will last until spring. They still need a surgeon.";return;}Done("They will last until spring.   +2 renown");});
                    break;
                case 1:
                    s.Line=open?"A dozen fires, no axes, and too many swords. These people do not burn wood for a living.":"Cold ash and a broken cart.";
                    if(!open) break;
                    if(bond[1]==1 && Has(1)) s.Add("Let Orin talk to his brother.   100 crowns",()=>
                    {
                        if(!Pay(100)) return;
                        bond[1]=2;int n=Mathf.Clamp(Limit-Size,0,3);
                        if(n>0) troops.Add(1,n,n,0);
                        Done("They talked until the fires went out. The camp broke up by morning, and some of them stayed with you.");
                    });
                    s.Add("Drive them out.",()=>Assail(1,8+level+day/8));
                    break;
                case 2:
                    s.Line=open?"Old soldiers stand between the stones and ask for silver. Their boots match. So did their banner, once.":"The stones stand in the grass and ask for nothing.";
                    if(!open) break;
                    if(bond[2]==1 && Has(2)) s.Add("Let Bram call the roll.",()=>
                    {
                        if(renown<25){message="They listened to Bram and looked at you. They want a captain with a name. Come back with 25 renown.";return;}
                        bond[2]=2;int n=Mathf.Clamp(Limit-Size,0,5);
                        if(n>0) troops.Add(0,n,n,0);
                        Done("Bram read eleven names. Most of them answered, and the ones who could still march fell in behind you.");
                    });
                    s.Add("Pay the toll and ask for news.   20 crowns",()=>{if(!Pay(20)) return;message=Rumor();});
                    s.Add("Take the stones from them.",()=>Assail(2,9+level+day/8));
                    break;
                case 3:
                    s.Line=open?"The door is a single slab, and it hums. Something in there has been warm for a very long time.":"The hill is only a hill now.";
                    if(!open) break;
                    if(bond[3]==1 && Has(3))
                    {
                        s.Add("Let Vey take the star iron.   +2 focus",()=>{bond[3]=2;gear.focus+=2;Favor(13,-10);Favor(6,-5);Done("The humming stopped. In Lanternby every lamp went out at the same moment.");});
                        s.Add("Ask Vey to seal the door.   +8 renown",()=>{bond[3]=2;renown+=8;Favor(13,15);Favor(6,10);Done("Vey spoke to it for an hour. It hums a little lower now, like something falling asleep.");});
                    }
                    else s.Add("Take what lies by the door.",()=>Treasure("Somebody dropped this while running:"));
                    break;
                case 4:
                    s.Line="A bronze bell hangs from an oak. People tie ribbons to it when they set out, and cut them when they return.";
                    s.Add("Ring it for the company.   15 crowns",()=>
                    {
                        if(day<prayed){message="Your ribbon from last time is still there.";return;}
                        if(!Pay(15)) return;
                        prayed=day+8;morale=Mathf.Min(100,morale+20);message="The company marched off in step for once.   +20 morale";
                    });
                    break;
                case 5:
                    s.Line=open?"The altar is above water for an hour each day. This is the hour.":"The water is back over the altar.";
                    if(!open) break;
                    if(side==House.Ash && saga==4) s.Add("Take the glass from the altar.",()=>Done("The third piece was set into the altar like an eye. It came out easily."));
                    else s.Add("Search the silt.",()=>
                    {
                        // The glass belongs to the story of House Ash, so it stays where it is.
                        if(day<prayed){message="The tide is coming in. Try another week.";return;}
                        prayed=day+8;crowns+=45;message="Old offerings, worth 45 crowns. Something larger is set into the altar, and it will not move.";
                    });
                    break;
                case 6:
                    s.Line=open?"The miller left in a hurry. The grain did not leave at all.":"The wheel turns, and somebody else is baking.";
                    if(!open) break;
                    s.Add("Take the grain.   +4 grain",()=>{cargo[0]+=4;Favor(6,-4);Done("Four sacks, slightly mouse-eaten.");});
                    s.Add("Mend the wheel.   2 timber",()=>{if(!Give(3,2)) return;Favor(6,12);Favor(14,12);renown+=3;Done("By evening there was flour. By morning there was a queue.   +3 renown");});
                    break;
                default:
                    s.Line=open?"She came in on the last storm. The crew are gone, and the cargo is mostly crabs.":"Only ribs are left. The village has a great many new shelves.";
                    if(!open) break;
                    s.Add("Salvage the hull.",()=>{cargo[3]+=3;cargo[1]+=1;Done("Three loads of good timber and one of iron.");});
                    s.Add("Search the captain's cabin.",()=>Treasure("The sea chest was locked. It is not locked now:"));
                    break;
            }
            return s;
        }

        // Companions who travel with the company. Each has a story of their own.
        void Confide(int id,Speech s)
        {
            var h=heroes[id];
            if(id>=4)
            {
                s.Line=Fellows[id].Talk[(day/3+id)%Fellows[id].Talk.Length];
                Opine(id,s);
                if(!h.rides) s.Add("Would you ride, if I found you a horse?",()=>message="Give me one from your pack and I will not fall off more than once.");
                return;
            }
            int k=h.mood<Uneasy+10?-1:bond[id];
            if(k<0) {s.Line="";Opine(id,s);return;}
            if(k==0)
            {
                s.Line=id switch {
                    0=>"You walk like somebody with a question. I have one too, but mine is heavier.",
                    1=>"I count tracks when I cannot sleep. There is one set I keep finding, and I know the boots.",
                    2=>"Fine company you have. I had one once. I do not talk about it. Ask me anyway.",
                    _=>"Do you hear it? No. Nobody does. It is louder near the hills by Lanternby."
                };
                s.Add("Tell me.",()=>
                {
                    bond[id]=1;Reveal(id);
                    message=id switch {
                        0=>"There is a farm in the woods east of Clover where I left nine people with a fever and a promise. I was told to march on. Take me back, with salt and wine.",
                        1=>"My brother Tobin rides with the raiders at the Charcoal Camp, in the woods south of Ochre Bay. Take me there before a lord does.",
                        2=>"My old company deserted, and I let them. Now they take tolls at the stones north of Reed Ford. I would like to call the roll once more.",
                        _=>"A piece of the star fell before the keeps were built. They buried it in the barrow near Lanternby and hoped it would forget. Take me there."
                    };
                });
                Opine(id,s);
                return;
            }
            if(k==1)
            {
                s.Line=id switch {
                    0=>"The Fever House is in the woods east of Clover. Two salt, one wine, and whatever luck you carry.",
                    1=>"The Charcoal Camp. South of Ochre Bay. He will not listen to a sword, but he owes a hundred crowns to people who might.",
                    2=>"The Toll Stones. North of Reed Ford. They will want to know whose name they would be marching under.",
                    _=>"The Hollow Barrow, beside Lanternby. I have not decided what I will ask it."
                };
                Opine(id,s);
                return;
            }
            if(k==2)
            {
                s.Line=id switch {
                    0=>"I slept last night. All of it. I had forgotten that you wake up afterwards.",
                    1=>"There is only one set of tracks now, and it goes where I go.",
                    2=>"Eleven names. I had been carrying them in the wrong pocket.",
                    _=>"It is quiet. I thought I would miss it, and I do, the way you miss a toothache."
                };
                s.Add("I am glad you told me.",()=>
                {
                    bond[id]=3;h.level++;h.gear.power+=2;h.gear.skill+=2;h.gear.focus+=2;
                    morale=Mathf.Min(100,morale+10);
                    message=Notables.Pal(id)+" will follow you anywhere.   +1 level, +10 morale";
                });
                Opine(id,s);
                return;
            }
            int turn=(day/3+id)%4;
            s.Line=id switch {
                0=>new[]{"Two of them have blisters and one has poetry. I treated the blisters.","You should eat something that was not on a stick.","When this is over I want a house with one bed in it, and I want nobody to be in it.","I saved one yesterday who never learned my name. That is a good day."}[turn],
                1=>new[]{"The wind has turned. Whoever is out there can smell our cooking.","Roads are for people who want to be found.","Tobin wrote. He has a goat now. He has named it after you, and I am sorry.","A large band walks deep and a clever one walks in a line. Watch the grass."}[turn],
                2=>new[]{"They held the line today. It bent, but it held. I nearly said so.","A shield is a door. Teach them when to open it and the rest follows.","You lead from the front. It is stupid and they love it.","Eat, sleep, dig, march. Everything else is decoration."}[turn],
                _=>new[]{"The stars are where they should be. I check, in case somebody moves them.","Magic is only patience with better lighting.","I dreamed of three bells. In the dream you were the rope.","Rime works better if you think of somebody you dislike. Do not tell the others who I use."}[turn]
            };
            Opine(id,s);
            if(!h.rides) s.Add("Would you ride, if I found you a horse?",()=>message="Give me one from your pack and I will not fall off more than once.");
        }

        bool Wild()
        {
            if(explored?.Length!=8 || bond?.Length!=4) return false;
            for(int i=0;i<8;i++) explored[i]=Mathf.Clamp(explored[i],0,2);
            for(int i=0;i<4;i++) bond[i]=Mathf.Clamp(bond[i],0,3);
            if(ending==4) told|=8;
            saga=Mathf.Max(0,saga);
            if((uint)duty>=8 || ambush<=0) duty=-1;
            return true;
        }
    }
}
