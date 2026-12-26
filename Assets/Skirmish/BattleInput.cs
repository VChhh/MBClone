using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Briarwatch
{
    // One keyboard or mouse binding the player can change.
    public sealed class Bind
    {
        public string Id, Label, Pad;
        public InputAction Action;
        public int Index;
        public string Path=>Action.bindings[Index].effectivePath;
        public string Name=>Path switch {
            "<Mouse>/leftButton"=>"Left mouse", "<Mouse>/rightButton"=>"Right mouse", "<Mouse>/middleButton"=>"Middle mouse",
            _=>InputControlPath.ToHumanReadableString(Path,InputControlPath.HumanReadableStringOptions.OmitDevice)
        };
    }

    public sealed class BattleInput : IDisposable
    {
        static string Saved=>Options.Profile+"Keys";
        readonly InputActionMap map;
        readonly List<Bind> binds=new();
        InputActionRebindingExtensions.RebindingOperation rebinding;
        public IReadOnlyList<Bind> Binds=>binds;
        public Vector2 Move, Stick, Pointer;
        public bool Attack, Aim, Sprint, Mount, Order, Sword, Bow, Fire, Heavy, Start, Pause, Restart, Train, Back;
        public bool CycleWeapon;
        // Jump and Crouch are single presses. Rising and Sinking last as long as the key is down.
        public bool Jump, Crouch, Rising, Sinking, View, Face, Lead;
        public bool Held, Dodge, Kick, Split, CycleArt, GroupNext, Formation, Spacing, Focus, Tactics, Loose, PassOrder, Salvo, FireOrder, RideOrder;
        public int Command=-1;
        public bool Touch = Application.isMobilePlatform;
        // Pad: the last look or move came from a gamepad. Commanding: its left shoulder is held.
        public bool Pad, Commanding;

        public BattleInput()
        {
            map = InputSystem.actions.FindActionMap("Player", true).Clone();
            map["Move"].performed += c => { Pad=c.control.device is Gamepad; Move = c.ReadValue<Vector2>(); };
            map["Move"].canceled += _ => Move = Vector2.zero;
            map["Look"].performed += c =>
            {
                Pad=c.control.device is Gamepad;
                if (Pad) Stick = c.ReadValue<Vector2>();
                else if (!Touch) Pointer = c.ReadValue<Vector2>();
            };
            map["Look"].canceled += _ => Stick = Vector2.zero;
            map["Sprint"].performed += c => { if(!Ordered(c)) Sprint = true; };
            map["Sprint"].canceled += _ => Sprint = false;
            map["Attack"].performed += c =>
            {
                if (Ordered(c)) return;
                if (!(c.control.device is Touchscreen) && !(Touch && c.control.device is Mouse))
                    Attack = Held = true;
            };
            map["Attack"].canceled += _ => Held=false;
            map["Interact"].started += c => { if(!Ordered(c)) Mount = true; };
            map["Previous"].performed += c => { if(!Ordered(c)) Sword = true; };
            map["Next"].performed += c => { if(!Ordered(c)) Bow = true; };
            map["Jump"].performed += c => { if(!Ordered(c)) Jump = Rising = true; };
            map["Jump"].canceled += _ => Rising = false;
            map["Crouch"].performed += c => { if(!Ordered(c)) Crouch = Sinking = true; };
            map["Crouch"].canceled += _ => Sinking = false;

            foreach(var (part,label) in new[]{("Up","Forward"),("Down","Back"),("Left","Left"),("Right","Right")})
                Track(part,label,"Move","Left stick",part.ToLowerInvariant());
            Track("Sprint","Run","Sprint","L3");
            Track("Attack","Strike or shoot","Attack","X");

            InputAction Button(string name, string path, string pad, Action press)
            {
                var action = map.AddAction(name, InputActionType.Button, path);
                if (pad!=null) action.AddBinding("<Gamepad>/" + pad);
                action.performed += c => { if(!Ordered(c)) press(); };
                return action;
            }
            Button("Guard", "<Mouse>/rightButton", "leftTrigger", () => Aim = true).canceled += _ => Aim = false;
            Button("Strong","<Keyboard>/f","rightTrigger",() => Heavy = true);
            Button("Fireball","<Keyboard>/q","rightShoulder",() => Fire = true);
            Button("StartBattle","<Keyboard>/enter","buttonSouth",() => Start = true);
            Button("Training","<Keyboard>/t","buttonEast",() => Train = true);
            Button("Back","<Gamepad>/buttonEast",null,() => Back = true);
            Button("Pause","<Keyboard>/escape","start",() => Pause = true);
            Button("Restart","<Keyboard>/r","select",() => Restart = true);
            Button("Roll","<Keyboard>/leftCtrl","rightStickPress",() => Dodge=true);
            Button("Kick","<Keyboard>/x",null,() => Kick=true);
            Button("Arts","<Keyboard>/tab","dpad/up",() => CycleArt=true);
            // With the left trigger held, the map button of a pad changes the view.
            Button("Map","<Keyboard>/m","dpad/down",() => {if(Pad && Aim) View=true;else Tactics=true;});
            Button("View","<Keyboard>/p",null,() => View=true);
            Button("Rally","<Keyboard>/t",null,() => Order=true);
            Button("Face","<Keyboard>/k",null,() => Face=true);
            Button("Lead","<Keyboard>/l",null,() => Lead=true);
            Track("Guard","Guard or aim","Guard","LT");
            Track("Heavy","Heavy blow","Strong","RT");
            Track("Dodge","Dodge","Roll","R3");
            Track("Kick","Kick or bash","Kick","LT + RT");
            Track("Jump","Jump or rise","Jump","A");
            Track("Crouch","Crouch or sink","Crouch","B");
            Track("View","First person","View","LT + D-pad down");
            Track("Melee","Melee weapon","Previous","D-pad left");
            Track("Ranged","Ranged weapon","Next","D-pad right");
            Track("Spell","Cast spell","Fireball","RB");
            Track("Art","Next spell","Arts","D-pad up");
            Track("Ride","Use or ride","Interact","Y");
            Track("Map","Orders map","Map","D-pad down");
            Track("Rally","Rally or charge","Rally",null);
            for(int i=0;i<6;i++)
            {
                int n=i;
                Button("Order"+i,"<Keyboard>/f"+(i+1),null,()=>Command=n);
                Track("Order"+i,new[]{"Charge","Follow","Hold here","Advance","Fall back","Retreat"}[i],"Order"+i,null);
            }
            foreach(var (id,label,key,press) in new (string,string,string,Action)[]{
                ("Cohort","Next division","g",()=>GroupNext=true),("Ranks","Division shape","v",()=>Formation=true),
                ("RideThrough","Charge and regroup","f7",()=>PassOrder=true),("Salvo","Volley fire","f8",()=>Salvo=true),
                ("Gap","Division spacing","b",()=>Spacing=true),("Volley","Fire control","h",()=>FireOrder=true),
                ("Saddle","Riders dismount","j",()=>RideOrder=true),("Point","Hold where aimed","z",()=>Focus=true),("Split","Split or rejoin","n",()=>Split=true)})
            {
                Button(id,"<Keyboard>/"+key,null,press);
                Track(id,label,id,null);
            }
            Track("Face","Face where aimed","Face",null);
            Track("Lead","Hand over command","Lead",null);
            var command=map.AddAction("Command",InputActionType.Button,"<Gamepad>/leftShoulder");
            command.performed += _ => Commanding=Pad=true;
            command.canceled += _ => Commanding=false;
            Load();
            map.Enable();
        }

        // While the left shoulder is held, the rest of the pad gives orders to the troops.
        bool Ordered(InputAction.CallbackContext c)
        {
            if(c.control.device is not Gamepad pad || !pad.leftShoulder.isPressed) return false;
            return Give(c.control.name);
        }

        public bool Give(string control)
        {
            switch(control)
            {
                case "buttonWest": Command=0; break;
                case "buttonSouth": Command=1; break;
                case "buttonEast": Command=2; break;
                case "buttonNorth": Command=3; break;
                case "rightShoulder": Command=4; break;
                case "rightTrigger": Command=5; break;
                case "left": GroupNext=true; break;
                case "right": Formation=true; break;
                case "up": Spacing=true; break;
                case "down": FireOrder=true; break;
                case "leftStickPress": RideOrder=true; break;
                case "rightStickPress": Focus=true; break;
                case "select": Split=true; break;
                case "leftTrigger": Face=true; break;
                case "start": Lead=true; break;
                default: return false;
            }
            return true;
        }

        void Track(string id,string label,string action,string pad,string part=null)
        {
            var a=map[action];
            for(int i=0;i<a.bindings.Count;i++)
            {
                var b=a.bindings[i];
                if(part==null ? b.isComposite || b.isPartOfComposite : b.name!=part) continue;
                if(b.path.StartsWith("<Keyboard>") || b.path.StartsWith("<Mouse>"))
                {
                    binds.Add(new Bind{Id=id,Label=label,Pad=pad,Action=a,Index=i});
                    return;
                }
            }
        }

        // The name of a control on the device in use.
        public string Name(string id)
        {
            var bind=binds.Find(b=>b.Id==id);
            if(Touch && !Pad)
                return id switch {"Attack"=>"Strike","Ranged"=>"Weapon","Spell"=>"Fire","Guard"=>"Guard / Aim","Map"=>"Orders, then Map","RideThrough"=>"One pass","Salvo"=>"Volley fire",_=>id};
            return Pad && bind.Pad!=null?bind.Pad:bind.Name;
        }

        public void Rebind(Bind bind,Action done)
        {
            rebinding?.Cancel();
            map.Disable();
            string old=bind.Path;
            void Finish(bool changed)
            {
                rebinding?.Dispose();
                rebinding=null;
                if(changed) Assign(bind,bind.Path,old);
                ClearPresses();
                map.Enable();
                done();
            }
            rebinding=bind.Action.PerformInteractiveRebinding(bind.Index)
                .WithControlsExcluding("<Gamepad>").WithControlsExcluding("<Touchscreen>")
                .WithControlsExcluding("<Pointer>/position").WithControlsExcluding("<Pointer>/delta")
                .WithControlsExcluding("<Keyboard>/anyKey").WithControlsExcluding("<Pointer>/press")
                .WithCancelingThrough("<Keyboard>/escape")
                .OnComplete(_=>Finish(true)).OnCancel(_=>Finish(false)).Start();
        }

        // Two controls never share a key: the other one takes the key this one had.
        public void Assign(Bind bind,string path,string old=null)
        {
            old??=bind.Path;
            foreach(var other in binds)
                if(other!=bind && other.Path==path) other.Action.ApplyBindingOverride(other.Index,old);
            bind.Action.ApplyBindingOverride(bind.Index,path);
            var parts=new List<string>();
            foreach(var b in binds) if(b.Path!=b.Action.bindings[b.Index].path) parts.Add(b.Id+"="+b.Path);
            PlayerPrefs.SetString(Saved,string.Join("|",parts));
        }

        void Load()
        {
            foreach(string part in PlayerPrefs.GetString(Saved,"").Split('|'))
            {
                int at=part.IndexOf('=');
                var bind=at<0?null:binds.Find(b=>b.Id==part.Substring(0,at));
                if(bind==null) continue;
                // A key saved before a new control came to use it stays with its old control.
                string path=part.Substring(at+1),free=bind.Path;
                foreach(var other in binds) if(other!=bind && other.Path==path) other.Action.ApplyBindingOverride(other.Index,free);
                bind.Action.ApplyBindingOverride(bind.Index,path);
            }
        }

        public void ResetBinds()
        {
            foreach(var b in binds) b.Action.RemoveBindingOverride(b.Index);
            PlayerPrefs.DeleteKey(Saved);
        }

        public void ClearPresses()
        {
            Pointer = Vector2.zero;
            Command=-1;
            Jump=Crouch=View=Face=Lead=false;
            CycleWeapon=Dodge=Kick=Split=CycleArt=GroupNext=Formation=Spacing=Focus=Tactics=Loose=PassOrder=Salvo=FireOrder=RideOrder=false;
            Attack = Mount = Order = Sword = Bow = Fire = Heavy = Start = Pause = Restart = Train = Back = false;
        }

        public void Dispose()
        {
            rebinding?.Dispose();
            rebinding=null;
            map.Disable();
            map.Dispose();
        }
    }
}
