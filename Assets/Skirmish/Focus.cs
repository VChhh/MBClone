using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static Briarwatch.Models;

namespace Briarwatch
{
    // Menus with a gamepad or the arrow keys: something is always selected, and a frame shows what.
    public sealed partial class BattleHud
    {
        bool steering;
        string framedPage;
        Vector3 framedAt;
        RectTransform frame;
        public GameObject Selected=>steering && EventSystem.current?EventSystem.current.currentSelectedGameObject:null;

        public bool Steered=>steering || Gamepad.current is {} pad && pad.buttonSouth.isPressed;

        // Leave the current page: from a campaign page to the map, and from the map to the camp.
        public void Retreat()
        {
            if(menu && menu.name=="Custom kit"){Setup();return;}
            if(World!=null && World.Marching && Charting){World.Stop();World.message="You halted.";battle.SaveWorld();WorldPage();}
            else if(World!=null && menu && menu.name is "Conversation" or "Campaigns" or "Guide" or "Guild" or "Forge" or "Prices" or "Warehouse" or "Proficiency" or "Promotions" or "Campaign kit" or "Stake placement" or "Challenge" or "Militia" or "Intrigue" or "Ambitions") WorldPage();
            else Camp();
        }

        void Steer()
        {
            var es=EventSystem.current;
            if(!es || !menu || !menu.gameObject.activeInHierarchy) return;
            var pad=Gamepad.current;var keys=Keyboard.current;var mouse=Mouse.current;
            if(pad!=null && (pad.dpad.ReadValue().sqrMagnitude>.2f || pad.leftStick.ReadValue().sqrMagnitude>.3f || pad.buttonSouth.isPressed) ||
                keys!=null && (keys.upArrowKey.isPressed || keys.downArrowKey.isPressed || keys.leftArrowKey.isPressed || keys.rightArrowKey.isPressed)) steering=true;
            else if(mouse!=null && (mouse.delta.ReadValue().sqrMagnitude>9 || mouse.leftButton.isPressed)) steering=false;
            if(!steering){if(frame) frame.gameObject.SetActive(false);return;}
            var now=es.currentSelectedGameObject;
            if(!now || !now.activeInHierarchy || !now.transform.IsChildOf(menu)) es.SetSelectedGameObject(now=First());
            if(!now) return;
            framedPage=menu.name;framedAt=now.transform.position;
            if(Charting) Reveal(now.transform);
            if(!frame || frame.parent!=now.transform)
            {
                if(frame) Object.Destroy(frame.gameObject);
                frame=Stretch(now.transform,"Focus");
                frame.offsetMin=new(-4,-4);frame.offsetMax=new(4,4);
                for(int i=0;i<4;i++)
                {
                    var edge=Image(Stretch(frame,"Edge"),"FFFFFF").rectTransform;
                    bool level=i<2,high=i%2==0;
                    edge.anchorMin=level?new(0,high?1:0):new(high?1:0,0);
                    edge.anchorMax=level?new(1,high?1:0):new(high?1:0,1);
                    edge.offsetMin=new(-1.5f,-1.5f);edge.offsetMax=new(1.5f,1.5f);
                }
            }
            frame.gameObject.SetActive(true);
        }

        // Pages are rebuilt after every choice. Stay where the last one was made, or start at the main button.
        GameObject First()
        {
            Selectable best=null;
            float least=float.PositiveInfinity;
            foreach(var s in menu.GetComponentsInChildren<Selectable>())
            {
                if(!s.IsInteractable()) continue;
                bool main=s is Button && s.targetGraphic.color==Tint(Accent);
                float d=menu.name==framedPage?(s.transform.position-framedAt).sqrMagnitude:main?0:1;
                if(d<least){least=d;best=s;}
            }
            return best?best.gameObject:null;
        }
    }
}
