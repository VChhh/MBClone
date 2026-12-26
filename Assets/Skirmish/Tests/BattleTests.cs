using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Briarwatch.Tests
{
    public partial class BattleTests
    {
        Skirmish game;
        const float Dt = 1f / 60;

        [UnitySetUp]
        public IEnumerator Load()
        {
            SceneManager.LoadScene("Assets/Scenes/Briarwatch.unity");
            yield return null;
            yield return null;
            game = Object.FindFirstObjectByType<Skirmish>();
            Assert.IsNotNull(game);
            Assert.IsNotNull(game.Player);
            Assert.AreEqual(Phase.Ready,game.State);
            Assert.IsNotNull(Terrain.activeTerrain.GetComponent<TerrainCollider>());
        }

        void Tick(int frames)
        {
            for (int i = 0; i < frames; i++)
            {
                game.Simulate(Dt);
                game.Controls.ClearPresses();
            }
        }

        [UnityTest]
        public IEnumerator InputActionsReachThePlayer()
        {
            // Batch-mode Editors have no focused Game view. Route the test devices
            // like a player for the duration of this test only.
#if UNITY_EDITOR
            var routing = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            var background = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var mouse = InputSystem.AddDevice<Mouse>();
            var pad = InputSystem.AddDevice<Gamepad>();
            string keys=PlayerPrefs.GetString(Options.Profile+"Keys","");
            game.Controls.ResetBinds();
            try
            {
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.T));
                InputSystem.Update();
                Assert.IsTrue(keyboard.tKey.isPressed,"Synthetic input was not routed to the game.");
                Assert.IsTrue(game.Controls.Train,"T must bind to the Training action.");
                yield return null;
                yield return null;
                Assert.AreEqual(Phase.Practice,game.State);
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.W,Key.Digit2));
                yield return null;
                yield return null;
                Assert.IsTrue(game.Player.Bow);
                Assert.Greater(game.Controls.Move.y,.9f);
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                InputSystem.QueueStateEvent(mouse,new MouseState().WithButton(MouseButton.Left));
                yield return null;
                yield return null;
                Assert.AreEqual(17,game.Ammo);
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Escape));
                yield return null;
                yield return null;
                Assert.AreEqual(Phase.Paused,game.State);
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                yield return null;

                // Rebinding listens for the next key, and swaps with whatever used it.
                var heavy=game.Controls.Binds.First(b=>b.Id=="Heavy");
                bool changed=false;
                game.Controls.Rebind(heavy,()=>changed=true);
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.K));
                for(int i=0;i<60 && !changed;i++) yield return new WaitForSecondsRealtime(.02f);
                Assert.IsTrue(changed);
                Assert.AreEqual("K",heavy.Name);
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                InputSystem.QueueStateEvent(mouse,new MouseState());
                yield return null;
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.K));
                InputSystem.Update();
                Assert.IsTrue(game.Controls.Heavy);
                yield return null;

                // The left shoulder turns pad buttons into troop orders.
                InputSystem.QueueStateEvent(pad,new GamepadState().WithButton(GamepadButton.LeftShoulder));
                InputSystem.Update();
                Assert.IsTrue(game.Controls.Commanding);
                InputSystem.QueueStateEvent(pad,new GamepadState().WithButton(GamepadButton.LeftShoulder).WithButton(GamepadButton.East));
                InputSystem.Update();
                Assert.AreEqual((int)Order.Hold,game.Controls.Command);
                Assert.IsFalse(game.Controls.Train);
                InputSystem.QueueStateEvent(pad,new GamepadState());
                InputSystem.Update();
                Assert.IsFalse(game.Controls.Commanding);
            }
            finally
            {
                PlayerPrefs.SetString(Options.Profile+"Keys",keys);
                InputSystem.RemoveDevice(pad);
                InputSystem.RemoveDevice(mouse);
                InputSystem.RemoveDevice(keyboard);
                InputSystem.settings.backgroundBehavior = background;
#if UNITY_EDITOR
                InputSystem.settings.editorInputBehaviorInPlayMode = routing;
#endif
            }
        }

        [UnityTest]
        public IEnumerator MissesDoNotDamageAndSpellHasCooldown()
        {
            game.Begin(true);
            game.Controls.Pointer = new(865,0);
            game.Controls.Fire = true;
            Tick(50);
            game.Controls.Fire = true;
            Tick(10);
            Assert.AreEqual(100,game.Dummy.Health);
            Assert.AreEqual(71,game.Mana,.2f);
            Assert.Greater(game.SpellDelay,1.8f);
            yield return null;
        }

        [UnityTest]
        public IEnumerator LightComboAlternatesAndResets()
        {
            game.Begin(true);
            game.Controls.Attack = true;
            Tick(38);
            Assert.IsFalse(game.Player.Backhand);
            game.Controls.Attack = true;
            Tick(1);
            Assert.IsTrue(game.Player.Backhand);
            Tick(75);
            game.Controls.Attack = true;
            Tick(1);
            Assert.IsFalse(game.Player.Backhand);
            yield return null;
        }

        [UnityTest]
        public IEnumerator WalkAndStrikeDummyThenRestart()
        {
            game.Begin(true);
            var start = game.Player.Position;
            game.Controls.Attack = true;
            Tick(40);
            Assert.AreEqual(100,game.Dummy.Health,"Out of reach");
            game.Controls.Move = Vector2.up;
            Tick(40);
            game.Controls.Move = Vector2.zero;
            Assert.Greater(game.Player.Position.z - start.z,2.4f);
            game.Controls.Attack = true;
            Tick(6);
            Assert.AreEqual(100,game.Dummy.Health,"Windup");
            Tick(32);
            Assert.AreEqual(62,game.Dummy.Health,"Exactly one hit");
            game.Controls.Heavy = true;
            Tick(60);
            Assert.AreEqual(Phase.Won,game.State);
            Assert.AreEqual(1,game.Kills);
            game.Restart();
            yield return null;
            yield return null;
            var next = Object.FindFirstObjectByType<Skirmish>();
            Assert.AreEqual(Phase.Ready,next.State);
            Assert.AreEqual(1,next.Units.Count);
            Assert.AreEqual(0,next.Kills);
            next.Begin(false);
            Assert.AreEqual(12,next.Units.Count);
        }

        [UnityTest]
        public IEnumerator BowAndSpellHitAtRange()
        {
            game.Begin(true);
            game.Controls.Pointer = new(-39,54);
            game.Controls.Bow = game.Controls.Attack = true;
            Tick(50);
            Assert.AreEqual(17,game.Ammo);
            Assert.AreEqual(52,game.Dummy.Health);
            game.Controls.Fire = true;
            Tick(35);
            Assert.Less(game.Mana,75);
            Assert.Greater(game.SpellDelay,2);
            Assert.AreEqual(Phase.Won,game.State);
            yield return null;
        }

        [UnityTest]
        public IEnumerator ShotsIgnoreEnemiesBehindTheCaptain()
        {
            game.Begin(true);
            game.Controls.Bow = true;
            Tick(1);
            // The aim ray starts at the shoulder camera, so these spots lie on it
            // between the camera and the captain.
            foreach (float behind in new[] { 1.5f, .3f })
            {
                game.Dummy.transform.position = game.Field.Ground(game.Player.Position
                    - game.Player.transform.forward*behind + game.Player.transform.right*.64f);
                Physics.SyncTransforms();
                int ammo = game.Ammo;
                game.Controls.Attack = true;
                Tick(60);
                Assert.AreEqual(ammo-1,game.Ammo);
                Assert.AreEqual(100,game.Dummy.Health,$"Arrow hit a target {behind} m behind");
            }
            game.Controls.Fire = true;
            Tick(60);
            Assert.Less(game.Mana,75);
            Assert.AreEqual(100,game.Dummy.Health,"Fireball hit a target behind");
            yield return null;
        }

        [UnityTest]
        public IEnumerator HorseOrdersPauseAndDefense()
        {
            game.Begin(false);
            Assert.AreEqual(6,game.Count(Company.Guard));
            Assert.AreEqual(6,game.Count(Company.Raider));
            var ally = game.Units[1];
            var enemy = game.Units.Last();
            game.Damage(ally,game.Player,100);
            Assert.AreEqual(180,game.Player.Health);
            game.Controls.Aim = game.Controls.Order = game.Controls.Mount = true;
            Tick(1);
            Assert.IsTrue(game.Player.Mounted && game.Regroup);
            game.Damage(enemy,game.Player,40);
            Assert.AreEqual(170,game.Player.Health);
            var start = game.Player.Position;
            game.Controls.Move = Vector2.up;
            game.Controls.Sprint = true;
            game.TogglePause();
            Tick(15);
            Assert.AreEqual(start,game.Player.Position);
            game.TogglePause();
            Tick(65);
            Assert.Greater(game.Player.Position.z - start.z,3);
            Assert.Less(Vector3.Distance(game.Player.Position, game.Horse.Root.position),.1f);
            game.ToggleMount();
            Assert.IsFalse(game.Player.Mounted);
            game.Damage(enemy,game.Player,2000);
            Tick(1);
            Assert.IsTrue(game.Leaderless,"The company fights on without its captain");
            Assert.AreEqual(Phase.Fighting,game.State);
            foreach(var u in game.Units.Where(u=>u.Team==Company.Guard).ToArray()) game.Damage(enemy,u,2000);
            Tick(1);
            Assert.AreEqual(Phase.Lost,game.State);
            yield return null;
        }

        [UnityTest]
        public IEnumerator SquadFightsAndMatchEnds()
        {
            game.Begin(false);
            Tick(270);
            Assert.IsTrue(game.Units.Any(u => u.Health < u.MaxHealth));
            Assert.IsTrue(game.Units.Any(u => u.Job == Role.Archer && u.Cooldown > 0));
            for (int i = 0; i < 70 && game.Playing; i++)
            {
                Tick(60);
                if (i % 10 == 0) yield return null;
            }
            Assert.IsTrue(game.State == Phase.Lost || game.State == Phase.Won,
                $"Stalemate with {game.Count(Company.Guard)} guards and {game.Count(Company.Raider)} raiders.");
        }

        [UnityTest]
        public IEnumerator VictoryRequiresLastRaider()
        {
            game.Begin(false);
            var enemies = game.Units.Where(u => u.Team == Company.Raider).ToArray();
            for (int i=0; i<5; i++) game.Damage(game.Player,enemies[i],1000);
            Tick(1);
            Assert.AreEqual(Phase.Fighting,game.State);
            game.Damage(game.Player,enemies[5],1000);
            Tick(1);
            Assert.AreEqual(Phase.Won,game.State);
            yield return null;
        }

        [UnityTest]
        public IEnumerator Preview()=>Render(ReviewFrames);

        IEnumerator Render(System.Func<IEnumerator> review,string flag="-battlePreviews")
        {
            if (!System.Array.Exists(System.Environment.GetCommandLineArgs(), s => s == flag))
                Assert.Ignore("Optional rendered review. Pass -battlePreviews with a graphics device.");
            // Manual off-screen renders in a batch Editor lack a normal presentation
            // loop to release BatchRendererGroup jobs. Use a private pipeline copy.
            var original = QualitySettings.renderPipeline;
            var capture = Object.Instantiate((UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline);
            int quality = QualitySettings.GetQualityLevel();
            try
            {
                capture.gpuResidentDrawerMode = GPUResidentDrawerMode.Disabled;
                QualitySettings.renderPipeline = capture;
                yield return review();
            }
            finally
            {
                QualitySettings.SetQualityLevel(quality);
                QualitySettings.renderPipeline = original;
                Object.Destroy(capture);
            }
            Assert.AreEqual(quality,QualitySettings.GetQualityLevel());
            Assert.AreSame(original,QualitySettings.renderPipeline);
            yield return null;
        }

        IEnumerator ReviewFrames()
        {
            yield return null;
            Capture("camp");
            GameObject.Find("Custom battle").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            yield return null;
            Capture("setup");
            GameObject.Find("Set formation").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            yield return null;
            Capture("placement");
            GameObject.Find("Use defaults").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            GameObject.Find("Camp").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            GameObject.Find("Campaign").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            yield return null;
            Capture("origin");
            Press("Begin");
            yield return null;
            Capture("world");
            GameObject.Find("Captain").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            yield return null;
            Capture("gear");
            var w=game.World;
            w.scout=w.marshal=true;w.troops.veterans[0]=2;w.renown=40;
            for(int i=0;i<7;i++) w.Stow(new Item(i%4,i%3,(Grade)(i%4)));
            for(int i=0;i<30;i++){w.foe=-1;w.quietUntil=99;w.crowns=400;w.cargo[0]=9;w.Travel(w.here);}
            foreach(string page in new[]{"Company","Market","Pack","Council","Holdings"})
            {
                Press(page);
                yield return null;
                Capture(page.ToLowerInvariant());
            }
            w.here=5;w.foe=-1;w.ambush=0;w.sortie=false;w.places[5].owner=House.Thorn;w.peaceUntil=new[]{0,0,0};
            w.Encamp();w.cargo[3]=4;w.Make(Engines.Ram);
            Press("Marches");
            yield return null;
            Capture("camp-siege");
            w.here=2;w.foe=3;
            Press("Marches");
            yield return null;
            Capture("lords");
            Press("Camp");Press("Options");
            yield return null;
            Capture("options");
            Press("Controls");
            yield return null;
            Capture("controls");
            Press("Done");
            yield return null;
            Press("Campaign");
            GameObject.Find("Camp").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            game.Begin(false);
            yield return null;
            Tick(110);
            yield return null;
            Capture("field");
            game.Controls.Tactics=true;
            Tick(1);
            yield return null;
            Capture("map");
            game.Controls.Tactics=true;
            game.Controls.Move = Vector2.up;
            Tick(105);
            game.Controls.Move = Vector2.zero;
            game.Controls.Fire = true;
            Tick(6);
            yield return null;
            Capture("combat");
            yield return null;
            yield return Reload();
            game.ChooseSlot(3);
            game.World.chapter=2;game.World.begun=true;
            game.World.contracts.Add(game.World.Offer(0));
            Press("Campaign");Press("People");
            yield return null;
            Capture("people");
            Press("Ilyse");
            yield return null;
            Capture("talk");
            Press("Farewell");Press("Company");Press("Formation");
            yield return null;
            Capture("drill");
            foreach(var (site,name) in new[]{(0,"town"),(1,"village"),(2,"keep")})
            {
                yield return Reload();
                game.ChooseSlot(3);
                game.World.here=site;
                game.World.day=site+1;
                game.Visit();
                Tick(90);
                yield return null;
                Capture(name);
                game.Enter(site==2?Room.Hall:Room.Tavern);
                Tick(40);
                yield return null;
                Capture(name+"-inside");
            }
            yield return Reload();
            game.Plan.goal=Goal.Duel;game.Plan.arena=true;game.Plan.waves=2;
            game.Begin(false);
            Tick(60);
            yield return null;
            Capture("arena");
            yield return Reload();
            game.Plan.goal=Goal.Hold;game.Plan.friends=new Roster(8,10,1,1);game.Plan.enemies=new Roster(16,5,1,2);
            for(int i=0;i<4;i++){game.Plan.friends.veterans[i]=game.Plan.friends[i]/2;game.Plan.enemies.elites[i]=game.Plan.enemies[i]/2;}
            game.Begin(false);
            game.Player.transform.position=game.Field.Ladders[0].landing;
            Physics.SyncTransforms();
            game.Controls.Mount=true;Tick(1);
            Tick(420);
            yield return null;
            Capture("hold");
            yield return Reload();
            game.Learn();Tick(2);
            yield return null;
            Capture("lesson");
            var hud=typeof(Skirmish).GetField("hud",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).GetValue(game);
            hud.GetType().GetMethod("TouchButtons",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).Invoke(hud,null);
            Press("Orders");
            yield return null;
            Capture("touch");
            yield return Reload();
            // A line of house troops, side by side, to compare ranks and gear.
            game.Plan.friends=new Roster(4,3,2,3);game.Plan.enemies=new Roster(4,3,2,3);game.Plan.opposing=House.Ash;
            for(int i=0;i<4;i++){game.Plan.enemies.elites[i]=1;game.Plan.enemies.veterans[i]=1;}
            game.Begin(false);
            int n=0;
            foreach(var u in game.Units.Where(u=>u.Team==Company.Raider)) u.transform.position=game.Field.Ground(game.Field.Point(-6.5f+n++*1.15f,-6.5f))+Vector3.up*.04f;
            Physics.SyncTransforms();
            Tick(3);
            yield return null;
            Capture("ranks");
            yield return Reload();
            game.Plan.region=Region.Quarry;game.Plan.hour=Hour.Dusk;
            game.Plan.goal=Goal.Siege;game.Plan.friends=new Roster(12,5,2,1);game.Plan.enemies=new Roster(10,8,1,1);
            game.Begin(false);
            Tick(500);
            yield return null;
            Capture("siege");
            game.Player.transform.position=game.Field.Point(-8,-4);
            for(int i=0;i<30 && !game.Units.Any(u=>u.Climbing);i++){Tick(60);game.Player.Heal(200);}
            Tick(40);
            yield return null;
            Capture("escalade");
            foreach(var (name,region,hour,weather) in new[]{("ford",Region.Ford,Hour.Noon,Weather.Rain),("night",Region.Hamlet,Hour.Night,Weather.Clear),
                ("snow",Region.Pass,Hour.Dawn,Weather.Snow),("fog",Region.Orchard,Hour.Noon,Weather.Fog),("hamlet",Region.Hamlet,Hour.Noon,Weather.Clear)})
            {
                yield return Reload();
                game.Plan.region=region;game.Plan.hour=hour;game.Plan.weather=weather;
                game.Plan.friends=new Roster(9,4,2,1);game.Plan.enemies=new Roster(9,4,2,1);
                game.Begin(false);
                Tick(150);
                yield return new WaitForSecondsRealtime(name is "ford" or "snow"?1.2f:0);
                Capture(name);
            }
            int language=Options.Language;
            Options.Language=1;
            yield return Reload();
            yield return null;
            Capture("zh-camp");
            game.ChooseSlot(2);
            Press("Campaign");Press("Begin");
            foreach(string page in new[]{"Marches","Council","Market"}){Press(page);yield return null;Capture("zh-"+page.ToLowerInvariant());}
            Press("Camp");game.Begin(false);Tick(60);
            yield return null;
            Capture("zh-battle");
            Options.Language=language;Words.Choose(language);
            Options.Text=1.4f;
            yield return Reload();
            yield return null;
            Capture("large-camp");
            Press("Options");yield return null;Capture("large-options");Press("Controls");yield return null;Capture("large-controls");Press("Done");
            game.ChooseSlot(1);Press("Campaign");
            foreach(string page in new[]{"Marches","Market","Company","Council"}){Press(page);yield return null;Capture("large-"+page.ToLowerInvariant());}
            Press("Camp");game.Begin(false);Tick(60);yield return null;
            Capture("large-battle");
            Options.Text=1;
            yield return Reload();
            game.Begin(false);Tick(30);
            QualitySettings.SetQualityLevel(0);
            yield return null;
            Assert.AreEqual(0,QualitySettings.GetQualityLevel());
            Capture("low");
        }

        static void Capture(string name)
        {
            var camera = Camera.main;
            var canvas = GameObject.Find("Briarwatch HUD").GetComponent<Canvas>();
            var rt = RenderTexture.GetTemporary(1280,720,24);
            var prev = RenderTexture.active;
            var frame = new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
            try
            {
                camera.targetTexture = rt;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 1;
                Canvas.ForceUpdateCanvases();
                camera.Render();
                camera.Render();
                RenderTexture.active = rt;
                frame.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);
                frame.Apply();
                Directory.CreateDirectory("Logs/Previews");
                File.WriteAllBytes($"Logs/Previews/{name}.png",frame.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active = prev;
                camera.targetTexture = null;
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                RenderTexture.ReleaseTemporary(rt);
                Object.Destroy(frame);
            }
        }
    }
}
