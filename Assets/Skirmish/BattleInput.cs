using UnityEngine;
using UnityEngine.InputSystem;

namespace Briarwatch
{
    public sealed class BattleInput : System.IDisposable
    {
        readonly InputActionMap map;
        public Vector2 Move, Stick, Pointer;
        public bool Attack, Aim, Sprint, Mount, Order, Sword, Bow, Fire, Heavy, Start, Pause, Restart, Train;
        public bool Held, Dodge, CycleArt, GroupNext, Formation, Spacing, Focus, Tactics, Loose, FireOrder, RideOrder;
        public int Command=-1;
        public bool Touch = Application.isMobilePlatform;

        public BattleInput()
        {
            map = InputSystem.actions.FindActionMap("Player", true).Clone();
            map["Move"].performed += c => Move = c.ReadValue<Vector2>();
            map["Move"].canceled += _ => Move = Vector2.zero;
            map["Look"].performed += c =>
            {
                if (c.control.device is Gamepad) Stick = c.ReadValue<Vector2>();
                else if (!Touch) Pointer = c.ReadValue<Vector2>();
            };
            map["Look"].canceled += _ => Stick = Vector2.zero;
            map["Sprint"].performed += _ => Sprint = true;
            map["Sprint"].canceled += _ => Sprint = false;
            map["Attack"].performed += c =>
            {
                if (!(c.control.device is Touchscreen) && !(Touch && c.control.device is Mouse))
                    Attack = Held = true;
            };
            map["Attack"].canceled += _ => Held=false;
            map["Interact"].started += _ => Mount = true;
            map["Previous"].performed += _ => Sword = true;
            map["Next"].performed += _ => Bow = true;
            map["Jump"].performed += _ => Order = true;

            InputAction Button(string name, string path, string pad)
            {
                var action = map.AddAction(name, InputActionType.Button, path);
                action.AddBinding("<Gamepad>/" + pad);
                return action;
            }
            var aim = Button("Guard", "<Mouse>/rightButton", "leftTrigger");
            aim.performed += _ => Aim = true;
            aim.canceled += _ => Aim = false;
            Button("Fireball","<Keyboard>/q","rightShoulder").performed += _ => Fire = true;
            Button("Strong","<Keyboard>/f","rightTrigger").performed += _ => Heavy = true;
            Button("StartBattle","<Keyboard>/enter","buttonSouth").performed += _ => Start = true;
            Button("Training","<Keyboard>/t","buttonEast").performed += _ => Train = true;
            Button("Pause","<Keyboard>/escape","start").performed += _ => Pause = true;
            Button("Restart","<Keyboard>/r","select").performed += _ => Restart = true;
            Button("Roll","<Keyboard>/leftCtrl","rightStickPress").performed += _ => Dodge=true;
            Button("Arts","<Keyboard>/tab","dpad/up").performed += _ => CycleArt=true;
            Button("Map","<Keyboard>/m","dpad/down").performed += _ => Tactics=true;
            void Key(string name,string key,System.Action press) =>
                map.AddAction(name,InputActionType.Button,"<Keyboard>/"+key).performed += _ => press();
            for(int i=0;i<6;i++)
            {
                int n=i;
                Key("Order"+i,"f"+(i+1),()=>Command=n);
            }
            Key("Cohort","g",()=>GroupNext=true);
            Key("Ranks","v",()=>Formation=true);
            Key("Gap","b",()=>Spacing=true);
            Key("Volley","h",()=>FireOrder=true);
            Key("Saddle","j",()=>RideOrder=true);
            Key("Point","z",()=>Focus=true);
            map.Enable();
        }

        public void ClearPresses()
        {
            Pointer = Vector2.zero;
            Command=-1;
            Dodge=CycleArt=GroupNext=Formation=Spacing=Focus=Tactics=Loose=FireOrder=RideOrder=false;
            Attack = Mount = Order = Sword = Bow = Fire = Heavy = Start = Pause = Restart = Train = false;
        }

        public void Dispose()
        {
            map.Disable();
            map.Dispose();
        }
    }
}
