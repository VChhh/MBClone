using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Briarwatch
{
    public enum Phase { Ready, Practice, Fighting, Paused, Won, Lost, Visiting }

    // TerrainLoader runs first. This scene owns the complete lifetime of one encounter.
    [DefaultExecutionOrder(100)]
    public sealed partial class Skirmish : MonoBehaviour
    {
        [SerializeField] Shader lit;
        [SerializeField] Shader unlit;
        [SerializeField] Camera worldCamera;
        [SerializeField, Range(0, 8)] int companions = 5;
        [SerializeField, Range(1, 10)] int opponents = 6;
        readonly List<Fighter> units = new();
        public IReadOnlyList<Fighter> Units => units;
        public Fighter Player { get; private set; }
        public Fighter Dummy { get; private set; }
        public Steed Horse { get; private set; }
        public Battlefield Field { get; private set; }
        public Phase State { get; private set; }
        public BattleInput Controls { get; private set; }
        public int Ammo { get=>Player.Shots; private set=>Player.Shots=value; }
        public int Kills { get; private set; }
        public float Mana { get; private set; }
        public float SpellDelay { get; private set; }
        public bool Regroup { get; private set; }
        public bool Playing => State is Phase.Fighting or Phase.Practice or Phase.Visiting;
        public bool CanRide => Player.Mounted || Nearest!=null;
        public float HitMarker { get; private set; }
        public float Elapsed { get; private set; }
        Phase beforePause;
        Models models;
        Projectiles projectiles;
        public Projectiles Missiles=>projectiles;
        ChaseCamera chase;
        BattleHud hud;
        CombatAudio cues;
        float rideSpeed;
        bool reloading;

        void Start()
        {
            var ground = Terrain.activeTerrain;
            if (!ground || !lit || !unlit || !worldCamera)
            {
                Debug.LogError("Skirmish requires a loaded terrain, both URP shaders and a camera.", this);
                enabled = false;
                return;
            }
            Arsenal=Resources.Load<Armory>("BriarwatchArmory");
            if(!Arsenal) { Arsenal=ScriptableObject.CreateInstance<Armory>(); ownsArmory=true; }
            ResetPlan();
            Options.Apply();
            models = new Models(lit, unlit);
            Field = new Battlefield(ground, models);
            Controls = new BattleInput();
            cues=new CombatAudio(gameObject,worldCamera.transform);
            projectiles = new Projectiles(models, this);
            chase = new ChaseCamera(worldCamera, Field);
            Player = Spawn(Company.Guard, Role.Captain, 0, -12);
            cues.Ear = Player.transform;
            Horse = new Steed(models, Field.Point(2.45f, -11.5f));
            Horse.Root.gameObject.SetActive(false);
            Mana = 100;
            hud = new BattleHud(this, worldCamera);
            SetPhase(Phase.Ready);
            if(returnSlot>0){ChooseSlot(returnSlot);returnSlot=0;hud.OpenWorld();}
            chase.Frame(Player, true, false, 0);
        }

        Fighter Spawn(Company team, Role role, float x, float z, Loadout kit=null, int tier=0, string dress=null, House? folk=null)
        {
            var go = new GameObject(team + " " + role);
            go.transform.SetPositionAndRotation(Field.Point(x,z) + Vector3.up*.04f,
                Quaternion.Euler(0, team == Company.Guard ? 0 : 180, 0));
            var unit = go.AddComponent<Fighter>();
            Loadout gear = role==Role.Captain ? Plan.captain : new Loadout();
            if (role==Role.Cavalry) gear.Choose(Calling.Lancer);
            if (role==Role.Mage) gear.Choose(Calling.Seer);
            if (role==Role.Infantry && units.Count%4==0) gear.weapon=Weapon.Pike;
            if(team==Company.Guard && role!=Role.Captain)
            {
                var group=Plan.formation[CompanySetup.Index(role)];
                if(Plan.deploy)gear=group.Outfit(tier);
                else
                {
                    var issue=group.Equipment(tier);
                    if(issue.field.chosen)
                    {
                        gear.field=issue.field;
                        gear.weapon=issue.weapon;
                        gear.ranged=issue.missile;
                    }
                }
            }
            var army=team==Company.Guard?Plan.allied:Plan.opposing;
            var house=folk??army;
            if(kit==null && team==Company.Guard && role!=Role.Captain) Coach(gear,Trainer(Plan.formation[CompanySetup.Index(role)],out int coach),coach);
            if(kit!=null) gear=kit.Copy();
            else if(tier>0)
            {
                // Rank brings skill and better armor. Houses differ from veteran rank up.
                gear.power+=2*tier+(house==House.Thorn?tier:0);
                gear.skill+=3*tier;
                gear.focus+=Loadout.RankFocus(house,tier);
                gear.weaponGrade=gear.rangedGrade=tier==2?Grade.Fine:Grade.Plain;
                if(role==Role.Infantry && gear.mail==Mail.Leather) gear.mail=tier==2?Mail.Plate:Mail.Chain;
                if(role==Role.Cavalry && tier==2) gear.breed=Breed.Destrier;
            }
            // Soldiers of the company bring the arms of their own people until the captain chooses others.
            if(folk!=null && !Plan.deploy && kit==null && !Plan.formation[CompanySetup.Index(role)].Equipment(tier).field.chosen)
            {
                int same=0;
                foreach(var u in units) if(u.Team==team && u.Job==role && u.Champion<0) same++;
                HouseArms.Issue(gear,role,house,tier,same);
            }
            // At the gentlest skill the enemy keeps to the basic weapons of each role.
            if(team==Company.Raider && kit==null && Plan.difficulty!=Temper.Recruit)
            {
                int comrades=0;
                foreach(var u in units) if(u.Team==team && u.Job==role) comrades++;
                HouseArms.Issue(gear,role,house,tier,comrades);
                // Where three mages or more march together, the first trained one knows the ritual.
                if(role==Role.Mage && tier>0 && Plan.enemies.mystics>=RiteLeast && !units.Exists(u=>u.Team==team && u.Gear.field.Has(Art.Comet))) gear.field.reserve=Art.Comet;
            }
            unit.Tier=tier;unit.Dress=dress;
            unit.Setup(team,role,models,gear,Arsenal,house,Livery(army) ?? (house==army?null:BattlePlan.Color(army)));
            unit.Folk=house;
            if(tier>0) unit.Train(12*tier+(house==House.Tide?5*tier:0));
            unit.Brain=new SoldierBrain(units.Count);
            if (role==Role.Cavalry)
            {
                unit.Ride=new Steed(models,unit.Position,gear.breed,gear.breedGrade);
                unit.Mount(true);
            }
            units.Add(unit);
            return unit;
        }

        public int Count(Company team)
        {
            int n = 0;
            foreach (var unit in units) if (unit.Present && unit.Team == team && !unit.Summoned) n++;
            return n;
        }

        void SetPhase(Phase state)
        {
            State = state;
            cues.Pause(state==Phase.Paused);
            if(Finished){cues.Stop();cues.Play(state==Phase.Won?"Victory":"Defeat");}
            cues.Score(Tune);
            Cursor.lockState = Playing && !Controls.Touch ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !Playing;
            Controls.ClearPresses();
            hud.SetScreen(state);
        }

        void ResetPlan()
        {
            Plan=new BattlePlan {
                friends=new Roster(Mathf.Max(0,companions-2),Mathf.Min(2,companions)),
                enemies=new Roster(Mathf.Max(0,opponents-2),Mathf.Min(2,opponents))
            };
            SelectArt(Art.Ember);
        }

        // Bring back the last custom battle. Quick play never sees these choices.
        public void RecallPlan()
        {
            var saved=BattlePlan.Recall();
            if(saved==null) return;
            Plan=saved;
            SelectArt(Plan.art);
        }

        public void Click()=>cues.Play("Click");
        string Tune=>State switch {
            Phase.Fighting or Phase.Practice=>"Battle", Phase.Visiting=>"Town", Phase.Ready=>"Camp",
            Phase.Paused=>beforePause==Phase.Visiting?"Town":"Battle", _=>null
        };

        public void Quick(bool practice=false,bool duel=false)
        {
            if(State!=Phase.Ready) return;
            ResetPlan();
            if(duel) Plan.goal=Goal.Duel;
            Begin(practice);
        }

        public void Begin(bool practice)
        {
            if (State != Phase.Ready) return;
            Plan.Validate();
            Player.Equip(Plan.captain,Arsenal,Plan.allied,Livery(Plan.allied));
            Player.ManualGuard=Plan.manualBlock;
            if(Player.Gear.Has(Perk.Stout)) Player.Train(15);
            if(OnExpedition && !Plan.arena) Player.Tire(World.vigor);
            var mount=Plan.captain;
            if(mount.breed!=Breed.Cob || mount.breedGrade!=Grade.Plain)
            {
                Destroy(Horse.Root.gameObject);
                Horse=new Steed(models,Field.Point(2.45f,-11.5f),mount.breed,mount.breedGrade);
            }
            Player.Ride=Horse;
            if(Plan.goal==Goal.Hold && !practice)
            {
                Player.transform.SetPositionAndRotation(Field.Point(0,9)+Vector3.up*.04f,Quaternion.Euler(0,180,0));
                Horse.Root.position=Field.Point(3,12);
                chase.Face(180);
            }
            if(Plan.arena && !practice) Player.Teleport(Field.Point(0,-7),0);
            Spell=Player.Gear.field.opening;
            Ammo=Player.Gear.field.Capacity(Player.Gear.ranged,Player.Gear.calling);
            if(Player.Gear.Has(Perk.DeepQuiver)) Ammo=Mathf.RoundToInt(Ammo*1.4f);
            quiver=Ammo;
            Horse.Root.gameObject.SetActive(Plan.goal!=Goal.Duel || Plan.lists==Lists.Mounted || practice);
            if (practice)
                Dummy = Spawn(Company.Target, Role.Dummy, 0, -7);
            else
            {
                Field.Prepare(Plan);
                Field.SetWeather(Plan.weather,Plan.hour,worldCamera);
                if(Plan.goal is not (Goal.Hold or Goal.Duel))
                {
                    Player.Teleport(Field.Point(0,-4-Field.South),0);
                    Horse.Root.position=Field.Point(2.45f,-3.5f-Field.South);
                }
                cues.Carry=Field.Open?60:30;
                PrepareSiege();
                if(Plan.goal==Goal.Duel)
                {
                    reserves=Plan.waves;
                    if(Plan.arena) NextRival();
                    else
                    {
                        var duelist=Spawn(Company.Raider,Role.Infantry,0,-5);
                        duelist.Train(65);
                        duelist.ManualGuard=true;
                    }
                }
                else
                {
                    ManTheCamp();
                    Deploy(Company.Guard, Plan.friends);
                    DeployVeterans();
                    DeployHeroes();
                    Deploy(Company.Raider, Garrison());
                    DeployLords();
                    ReserveStreet();
                    FormDetails();
                    reserves=Plan.waves;
                    if(UnderOrders)ReceiveOrders();
                    else if(Plan.waylay) SpringTrap();
                    else StandReady();
                    if(Plan.raidWorks && Plan.goal==Goal.Hold)BeginRaid();
                    else StartChallenge();
                    StartInspection();
                }
            }
            Physics.SyncTransforms();
            SetPhase(practice ? Phase.Practice : Phase.Fighting);
            chase.Frame(Player, false, false, 0);
        }

        public void TogglePause()
        {
            if (State == Phase.Paused) SetPhase(beforePause);
            else if (Playing)
            {
                beforePause = State;
                SetPhase(Phase.Paused);
            }
        }

        // Clear the settlement away so that a tournament can be fought on the same ground.
        public void LeaveTown()
        {
            if(!InTown) return;
            Enter(Room.Street);
            foreach(var p in folk) Destroy(p.Body.gameObject);
            folk.Clear();spots.Clear();
            Near=null;NearSpot=null;
            Field.Raze();
            InTown=false;
            Player.Sheathed=false;
            Player.Teleport(Field.Point(0,-12),0);
            chase.Face(0);
            State=Phase.Ready;
        }

        public void Restart()
        {
            if (reloading) return;
            reloading = true;
            if(InTown) returnSlot=Slot;
            if(OnExpedition)
            {
                if(!Finished && !brokenOff) Conclude(false);
                returnSlot=Slot;
            }
            SceneManager.LoadScene(gameObject.scene.path);
        }

        public void ToggleMount()
        {
            if (!Playing || !CanRide || Player.Aloft && !Player.Floating) return;
            bool mount = !Player.Mounted;
            Vector3 right = Player.transform.right;
            if (mount)
            {
                Player.Ride = Nearest;
                Player.Ride.Root.SetPositionAndRotation(Player.Position, Player.transform.rotation);
            }
            else
            {
                var side = Vector3.Dot(Player.Position - Field.Center, right) > 0 ? -right : right;
                Player.Ride.Root.position = Field.Clamp(Player.Position + side*1.7f);
            }
            Player.Mount(mount);
            rideSpeed = 0;
        }

        void Update()
        {
            if (reloading) return;
            var c = Controls;
            if (c.View && Playing) {Options.First=!Options.First;c.View=false;}
            if(hud.Overlay && !Finished)
            {
                Journey(Mathf.Min(.067f,Time.deltaTime));
                if(c.Pause || c.Back)
                {
                    if(State==Phase.Ready) hud.Retreat();
                    else if(State==Phase.Visiting) hud.Dismiss();
                    else hud.SetScreen(State);
                }
                c.ClearPresses();
                return;
            }
            // With a selected button, confirm belongs to that button.
            if (!Playing && hud.Steered) c.Start = c.Train = false;
            // Leaving an expedition costs a defeat, so the first press only opens the pause screen.
            if (c.Restart && OnExpedition && Playing) TogglePause();
            else if (c.Restart && State != Phase.Ready) Restart();
            else if (c.Pause || State == Phase.Paused && c.Start) TogglePause();
            else if (State == Phase.Ready && (c.Start || c.Train)) Quick(c.Train);
            else if (Playing)
            {
                // Run speeds up a battle that is only being watched.
                int pace = Leaderless && c.Sprint ? 3 : 1;
                for (int i = 0; i < pace && Playing; i++) Simulate(Mathf.Min(.067f, Time.deltaTime));
            }
            else if (State is Phase.Won or Phase.Lost)
            {
                if (c.Start) Restart();
                else Aftermath(Time.deltaTime);
            }
            c.ClearPresses();
        }

        void LateUpdate() => hud?.Refresh();

        public void Simulate(float dt)
        {
            if (!Playing || dt <= 0) return;
            if(Inspecting){InspectStep(dt);return;}
            if(Challenging){ChallengeStep(dt);return;}
            Elapsed += dt;
            if(Plan.goal==Goal.Rout)BringRelief(dt);
            HitMarker = Mathf.Max(0,HitMarker-dt);
            SpellDelay = Mathf.Max(0,SpellDelay-dt);
            if(!Player.Floating) Mana = Mathf.Min(100, Mana + dt*((Player.Gear.Has(Perk.Wellspring)?9:6)+(Player.Gear.weapon.Has(Trait.Channels) && !Player.Bow?3:0)));
            spared = Mathf.Max(0,spared-dt);
            if (InTown) { SimulateVisit(dt); return; }
            RecoverStandards(dt);
            if(Raiding)RaidStep();else UpdateSiege(dt);
            if(Leaderless) {Watch(dt);if(Finished) return;Direct(dt);}
            else {UpdateCommand(dt);Hover(dt);DrivePlayer(dt);}
            if(Learning) Teach(dt);
            IndexSoldiers();
            Meet(dt);
            foreach (var unit in units)
            {
                if(unit.Routed || unit.Away) continue;
                if (unit.Alive && unit != Player && unit != Dummy) DriveSoldier(unit,dt);
                if(unit.Mounted && unit.Present) RideContact(unit,dt);
                if(unit==Player && unit.Mounted && unit.Alive && State==Phase.Fighting) Exert(3,unit.Speed*dt/7);
                if (unit.Burning) Smoulder(unit,dt);
                if (unit.Lunged(dt)) LandShove(unit);
                if (unit.Advance(dt)) Strike(unit);
                if (unit.Alive || unit.Fall<1 || unit.Flash>0) unit.Pose(dt);
            }
            projectiles.Tick(dt);
            if(Plan.caravan!=null)GuardCargo(dt);
            Field.Thaw(dt);
            UpdateRites(dt);
            Conjure(dt);
            ResolveBattle(dt);
            if(Withdrawing && CanBreakOff && AtRear && !Pressed)BreakOff();
        }

        void OnApplicationFocus(bool focused)
        {
            if (!focused && Playing && !Application.isBatchMode) TogglePause();
        }

        void OnDestroy()
        {
            hud?.Dispose();
            Field?.Dispose();
            if(ownsArmory) Destroy(Arsenal);
            Controls?.Dispose();
            models?.Dispose();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}
