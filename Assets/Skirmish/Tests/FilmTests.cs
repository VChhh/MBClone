#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor.Media;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace Briarwatch.Tests
{
    // Records a short film of a campaign battle. A script holds the controls and the game runs as it does for a player.
    // Optional: pass -battlePreviews and filter for CampaignFilm. The film goes to Logs/Previews/campaign-battle.mp4.
    public partial class BattleTests
    {
        sealed class Film : IDisposable
        {
            public const int Rate=30, Wide=1920, High=1080;
            readonly RenderTexture smooth, flat;
            readonly Texture2D frame;
            readonly MediaEncoder encoder;
            readonly Canvas canvas;
            readonly RectTransform pointer;
            readonly Text caption;
            public int Frames {get;private set;}
            public bool Pointing;

            public Film(string path)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                smooth=new RenderTexture(Wide,High,24){antiAliasing=4};
                flat=new RenderTexture(Wide,High,0);
                frame=new Texture2D(Wide,High,TextureFormat.RGBA32,false);
                encoder=new MediaEncoder(path,new VideoTrackEncoderAttributes(new H264EncoderAttributes{gopSize=30,numConsecutiveBFrames=0,profile=UnityEditor.VideoEncodingProfile.H264High})
                    {frameRate=new MediaRational(Rate),width=Wide,height=High,targetBitRate=9000000});
                canvas=GameObject.Find("Briarwatch HUD").GetComponent<Canvas>();
                // What the film shows now, in the free corner.
                caption=new GameObject("Film caption").AddComponent<Text>();
                caption.transform.SetParent(canvas.transform,false);
                caption.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                caption.fontSize=26;caption.fontStyle=FontStyle.Bold;caption.alignment=TextAnchor.UpperRight;caption.raycastTarget=false;
                caption.gameObject.AddComponent<Outline>().effectColor=new Color(0,0,0,.8f);
                var r=caption.rectTransform;
                r.anchorMin=r.anchorMax=r.pivot=Vector2.one;r.anchoredPosition=new(-22,-16);r.sizeDelta=new(400,40);
                // A mouse pointer, as the pages would show it.
                var shape=new Texture2D(24,24,TextureFormat.RGBA32,false);
                for(int y=0;y<24;y++) for(int x=0;x<24;x++)
                {
                    int down=23-y;
                    bool inside=x<=down*.72f && down<21-x*.35f, edge=inside && (x<2 || x>down*.72f-2 || down>19-x*.35f);
                    shape.SetPixel(x,y,!inside?Color.clear:edge?Color.black:Color.white);
                }
                shape.Apply();
                var image=new GameObject("Film pointer").AddComponent<RawImage>();
                image.texture=shape;image.raycastTarget=false;
                pointer=image.rectTransform;pointer.SetParent(canvas.transform,false);
                pointer.pivot=new(0,1);pointer.sizeDelta=new(26,26);pointer.anchoredPosition=new(120,-60);
            }
            public void Say(string text)=>caption.text=text;
            public Vector3 Pointer {get=>pointer.position;set=>pointer.position=value;}
            public float Press {set=>pointer.localScale=Vector3.one*(1-.25f*value);}

            public void Shoot()
            {
                var camera=Camera.main;
                caption.transform.SetAsLastSibling();pointer.SetAsLastSibling();
                pointer.gameObject.SetActive(Pointing);
                var before=RenderTexture.active;
                try
                {
                    camera.targetTexture=smooth;
                    canvas.renderMode=RenderMode.ScreenSpaceCamera;
                    canvas.worldCamera=camera;
                    canvas.planeDistance=camera.nearClipPlane+.02f;
                    Canvas.ForceUpdateCanvases();
                    camera.Render();
                    Graphics.Blit(smooth,flat);
                    RenderTexture.active=flat;
                    frame.ReadPixels(new Rect(0,0,Wide,High),0,0);
                    frame.Apply(false);
                    encoder.AddFrame(frame);
                    if(Frames%75==0) File.WriteAllBytes($"Logs/Previews/film-{Frames/75:00}.jpg",frame.EncodeToJPG(80));
                    Frames++;
                }
                finally
                {
                    RenderTexture.active=before;
                    camera.targetTexture=null;
                    canvas.renderMode=RenderMode.ScreenSpaceOverlay;
                }
            }
            public void Dispose()
            {
                encoder.Dispose();
                smooth.Release();flat.Release();
                Object.Destroy(frame);
            }
        }

        [UnityTest]
        public IEnumerator CampaignFilm()=>Render(FilmBattle);

        IEnumerator FilmBattle()
        {
            const string path="Logs/Previews/campaign-battle.mp4";
            foreach(string old in Directory.Exists("Logs/Previews")?Directory.GetFiles("Logs/Previews","film-*.jpg"):new string[0]) File.Delete(old);
            ((UniversalRenderPipelineAsset)QualitySettings.renderPipeline).msaaSampleCount=4;
            bool first=Options.First;
            Options.First=false;

            // A captain some weeks into a campaign, with a full company.
            game.ChooseSlot(1);
            Press("Campaign");Press("Begin");
            var w=game.World;
            w.learned=Lesson.All;w.trial=Temper.Recruit;w.level=9;w.renown=30;w.crowns=640;w.day=26;w.vigor=100;
            for(int i=0;i<4;i++) w.troops[i]=new[]{13,7,3,2}[i];
            w.troops.veterans[0]=4;w.troops.veterans[1]=2;w.troops.elites[2]=1;
            w.cargo[0]=18;w.cargo[(int)TradeGood.Timber]=2;w.craft[0]=2;
            Assert.AreEqual(Weather.Clear,w.Sky);
            var gear=w.gear;
            gear.power=5;gear.skill=5;gear.focus=6;gear.riding=3;gear.mail=Mail.Chain;gear.cloak=3;
            gear.weapon=Weapon.Soulscythe;gear.ranged=Launcher.Frostbow;
            w.purchased[0]|=1<<(int)Weapon.Soulscythe;w.purchased[1]|=1<<(int)Launcher.Frostbow;w.purchased[2]|=1<<(int)Mail.Chain;
            gear.perks=1<<(int)Perk.HeavyHands|1<<(int)Perk.SteadyAim|1<<(int)Perk.Wellspring|1<<(int)Perk.Unbroken;
            gear.field=FieldKit.Standard(Role.Captain);
            gear.field.opening=Art.Ember;gear.field.reserve=Art.Float;
            w.here=0;w.afield=false;w.quietUntil=0;
            w.bands.Clear();
            // Put the band on the same road heading towards us. A band already at
            // its destination chooses a new route on its first map tick.
            var start=Marches.Map[0];
            var end=Marches.Map[Array.FindIndex(w.places,p=>p.name=="Eelbank")];
            w.bands.Add(new Band{At=Vector2.Lerp(start,end,.7f),tx=start.x,ty=start.y,men=29});
            foreach(var l in w.lords) l.At=Marches.Map[l.at];
            Press("Marches");

            var film=new Film(path);
            var c=game.Controls;
            var log=new System.Text.StringBuilder();
            void Mark(string what)=>log.Append($"{what} {film.Frames/(float)Film.Rate:0.0}s   ");
            try
            {
                Time.captureDeltaTime=1f/Film.Rate;
                IEnumerator Roll(int frames,Action each=null,Func<bool> until=null)
                {
                    for(int i=0;i<frames && (until==null || !until());i++)
                    {
                        each?.Invoke();
                        yield return null;
                        Hud.Refresh();
                        film.Shoot();
                    }
                }
                // Move the pointer to a button and press it.
                IEnumerator Click(string name,int travel=20)
                {
                    var target=Object.FindObjectsByType<Button>(FindObjectsSortMode.None).FirstOrDefault(b=>b.name==name) ??
                        Object.FindObjectsByType<Button>(FindObjectsSortMode.None).FirstOrDefault(b=>b.name.StartsWith(name));
                    Assert.IsNotNull(target,"No button "+name+". "+w.message);
                    var from=film.Pointer;
                    var to=target.transform.position+new Vector3(12,-6,0);
                    int n=0;
                    yield return Roll(travel,()=>{float t=Mathf.SmoothStep(0,1,++n/(float)travel);film.Pointer=Vector3.Lerp(from,to,t);});
                    yield return Roll(6);
                    film.Press=1;yield return Roll(4);film.Press=0;
                    target.onClick.Invoke();
                    yield return Roll(4);
                }

                // 1. On the road.
                film.Pointing=true;
                yield return Roll(30);
                yield return Click("Eelbank",28);
                yield return Roll(300,null,()=>w.ambush>0);
                Mark("ambush");
                Assert.Greater(w.ambush,0,"No encounter: "+w.message);
                yield return Roll(50);
                yield return Click("Fight from a camp");
                Assert.IsTrue(game.Playing,w.message);
                film.Pointing=false;
                Mark("battle");

                var me=game.Player;
                float half=Options.Look*.105f;
                Fighter Nearest(float beyond=0)=>game.Units.Where(u=>u.Present && u.Team==Company.Raider && (u.Position-me.Position).magnitude>beyond)
                    .OrderBy(u=>(u.Position-me.Position).sqrMagnitude).FirstOrDefault();
                Vector3 Crowd()
                {
                    var near=Nearest();
                    if(!near) return me.Position+me.transform.forward*20;
                    var group=game.Units.Where(u=>u.Present && u.Team==Company.Raider && (u.Position-near.Position).sqrMagnitude<30).ToArray();
                    return group.Aggregate(Vector3.zero,(s,u)=>s+u.Position)/group.Length;
                }
                // Turn the view towards a point, as a hand on a mouse would.
                void Look(Vector3 at,float ease=.16f,float most=5)
                {
                    var eye=Camera.main.transform;
                    var way=at-eye.position;
                    float yaw=Mathf.Atan2(way.x,way.z)*Mathf.Rad2Deg, pitch=-Mathf.Asin(way.normalized.y)*Mathf.Rad2Deg;
                    var turn=new Vector2(Mathf.DeltaAngle(eye.eulerAngles.y,yaw),-Mathf.DeltaAngle(eye.eulerAngles.x,pitch))*ease;
                    c.Pointer=Vector2.ClampMagnitude(turn,most)/half*(c.Aim && me.Bow?2:1);
                }
                bool On(Vector3 at,float degrees=2.2f)=>Vector3.Angle(Camera.main.transform.forward,at-Camera.main.transform.position)<degrees;

                // 2. Orders.
                film.Say("Orders");
                yield return Roll(16,()=>Look(Crowd()+Vector3.up));
                c.Tactics=true;yield return Roll(12,()=>Look(Crowd()+Vector3.up));
                IEnumerator Order(Action press,int hold){press();yield return Roll(hold,()=>Look(Crowd()+Vector3.up));}
                yield return Order(()=>c.Command=(int)Briarwatch.Order.Hold,28);
                for(int i=0;i<6 && game.Selected!=Group.Foot;i++) yield return Order(()=>c.GroupNext=true,10);
                yield return Order(()=>c.Face=true,28);
                c.Tactics=true;yield return Roll(8,()=>Look(Crowd()+Vector3.up));
                Mark("orders done");

                // 3. Spells: fire into the crowd, then up into the air and fire again from above.
                film.Say("Spells");
                IEnumerator Ember(float range)
                {
                    yield return Roll(150,()=>Look(Crowd()+Vector3.up*.6f),()=>Nearest() && (Nearest().Position-me.Position).magnitude<range && On(Crowd()+Vector3.up*.6f,3) && game.SpellDelay<=0);
                    c.Fire=true;
                    yield return Roll(20,()=>Look(Crowd()+Vector3.up*.6f));
                }
                yield return Ember(24);
                Mark("ember");
                c.CycleArt=true;yield return Roll(8,()=>Look(Crowd()));
                yield return Roll(60,()=>Look(Crowd()),()=>game.SpellDelay<=0);
                yield return Roll(60,()=>{Look(Crowd());c.Fire=!me.Floating;},()=>me.Floating);
                Assert.IsTrue(me.Floating,"mana "+game.Mana);
                c.Rising=true;
                yield return Roll(36,()=>{Look(Crowd());c.Move=new Vector2(.15f,.6f);});
                c.Rising=false;
                c.CycleArt=true;c.Move=Vector2.zero;
                yield return Roll(6,()=>Look(Crowd()));
                yield return Ember(40);
                Mark("ember from above, mana "+(int)game.Mana);
                yield return Roll(14,()=>{Look(Crowd());c.Move=new Vector2(-.5f,-.4f);});
                c.Move=Vector2.zero;c.Sinking=true;
                yield return Roll(120,()=>Look(Crowd()+Vector3.up),()=>!me.Aloft);
                c.Sinking=false;
                Mark("landed");

                // 4. The frost bow, while the company charges.
                film.Say("Ranged weapon");
                c.Bow=true;yield return Roll(8,()=>Look(Crowd()+Vector3.up));
                c.Aim=true;
                for(int shot=0;shot<3 && Nearest();shot++)
                {
                    var prey=Nearest(5) ?? Nearest();
                    Vector3 Spot()=>prey.Chest+prey.Motion*((prey.Position-me.Position).magnitude/38);
                    yield return Roll(48,()=>{if(!prey.Present) prey=Nearest(5) ?? Nearest() ?? prey;Look(Spot(),.24f,7);},()=>me.CanAttack && On(Spot(),1.2f));
                    c.Attack=true;
                    yield return Roll(9,()=>Look(Spot(),.24f,7));
                }
                c.Aim=false;
                Mark("shots");

                // 5. Steel.
                film.Say("Melee weapon");
                c.Command=(int)Briarwatch.Order.Charge;
                yield return Roll(60,()=>{Look(Crowd()+Vector3.up);c.Sword=me.Bow;},()=>!me.Bow);
                Assert.IsFalse(me.Bow);
                var route=new UnityEngine.AI.NavMeshPath();
                int blows=0;
                // The approach to Eelbank crosses a ford. After the camp is
                // secure the company can still be chasing archers on the far bank.
                // Record through the result, with a finite cap for a stalled fight.
                yield return Roll(75*Film.Rate,()=>
                {
                    var foe=Nearest();
                    if(!foe) return;
                    var to=foe.Position-me.Position;to.y=0;
                    Look(foe.Chest-Vector3.up*.1f+Vector3.Cross(Vector3.up,to.normalized)*.45f,.2f,7);
                    float gap=to.magnitude;
                    // Around the stakes to the enemy, and a step to the side when close.
                    var way=game.Field.NextCorner(me.Position,foe.Position,route)-me.Position;way.y=0;
                    way=Quaternion.Inverse(Quaternion.Euler(0,Camera.main.transform.eulerAngles.y,0))*way.normalized;
                    c.Move=gap>me.Reach*.72f?new Vector2(way.x,way.z):gap<1.2f?new Vector2(.4f,-.5f):new Vector2(.35f,0);
                    c.Sprint=gap>7;
                    if(gap<me.Reach*.95f && me.CanAttack){if(blows++%3==2) c.Heavy=true;else c.Attack=true;}
                },()=>!game.Playing);
                Mark($"end {game.State}, allies {game.Count(Company.Guard)}, enemies {game.Count(Company.Raider)}, health {me.Health}, kills {game.Kills}");
                c.Move=Vector2.zero;c.Sprint=false;
                film.Say("");
                yield return Roll(84);
            }
            finally
            {
                Time.captureDeltaTime=0;
                Options.First=first;
                film.Dispose();
                Debug.Log("## film "+film.Frames+" frames   "+log);
            }
            Assert.Greater(new FileInfo(path).Length,1000000);
            Assert.AreEqual(Phase.Won,game.State);
        }
    }
}
#endif
