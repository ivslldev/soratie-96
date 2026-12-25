using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

namespace Soratie {
public partial class Game {
    // Some virtual keyboards only send key events to the active window. Use
    // those events when the Input System did not receive a hardware keystroke.
    readonly HashSet<Key> queuedKeys=new HashSet<Key>();
    readonly HashSet<Key> windowKeys=new HashSet<Key>();
    readonly HashSet<Key> taps=new HashSet<Key>();
    int rawFrame=-3,steadyFrame;
    bool activeOnce;
    static Key WindowKey(KeyCode k){
        if(k>=KeyCode.A&&k<=KeyCode.Z)return Key.A+(k-KeyCode.A);
        if(k>=KeyCode.Alpha1&&k<=KeyCode.Alpha9)return Key.Digit1+(k-KeyCode.Alpha1);
        if(k>=KeyCode.F1&&k<=KeyCode.F12)return Key.F1+(k-KeyCode.F1);
        switch(k){
            case KeyCode.Escape:return Key.Escape;
            case KeyCode.LeftArrow:return Key.LeftArrow;
            case KeyCode.UpArrow:return Key.UpArrow;
            case KeyCode.RightArrow:return Key.RightArrow;
            case KeyCode.DownArrow:return Key.DownArrow;
            case KeyCode.Space:return Key.Space;
            case KeyCode.Tab:return Key.Tab;
            case KeyCode.Return:return Key.Enter;
            case KeyCode.LeftShift:return Key.LeftShift;
            case KeyCode.LeftControl:return Key.LeftCtrl;
            case KeyCode.LeftAlt:return Key.LeftAlt;
            case KeyCode.Comma:return Key.Comma;
            case KeyCode.Period:return Key.Period;
            case KeyCode.Minus:return Key.Minus;
            case KeyCode.Equals:return Key.Equals;
            default:return Key.None;
        }
    }
    void WindowInput(){
        if(!Application.isFocused)return;
        var e=Event.current;
        if(!e.isKey||e.keyCode==KeyCode.None)return;
        var k=WindowKey(e.keyCode);
        if(k==Key.None)return;
        if(e.type==EventType.KeyUp){windowKeys.Remove(k);return;}
        if(e.type==EventType.KeyDown&&rawFrame<Time.frameCount-1&&windowKeys.Add(k))queuedKeys.Add(k);
    }
    void ReadTaps(){
        taps.Clear();
        if(Application.isFocused)activeOnce=true;
        if(kb!=null&&(kb.anyKey.isPressed||kb.anyKey.wasPressedThisFrame)){
            rawFrame=Time.frameCount;
            windowKeys.Clear();
        }else if(queuedKeys.Count!=0)taps.UnionWith(queuedKeys);
        queuedKeys.Clear();
    }
    void OnApplicationFocus(bool value){
        steadyFrame=Time.frameCount+3;
        if(value)return;
        queuedKeys.Clear();windowKeys.Clear();taps.Clear();
        if(activeOnce&&person&&!paused&&!listOpen&&!mapOpen)Pause(true);
    }
}
}
