using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
using static Soratie.Art;

namespace Soratie {
public partial class Game
{
    sealed class Nut {
        public Vector3 seat,axis;
        public Transform model;
        public int mask;
        public float extension;
        public Part on;
        public bool tight=>(on.tightBits&mask)!=0;
        public Vector3 location=>on.model.TransformPoint(seat+axis*(.014f+.015f*extension));
        public Vector3 normal=>on.model.TransformDirection(axis);
    }
    sealed partial class Part {
        public List<Nut> nuts=new();
        public int tightBits;
    }
    static readonly int[] sizes={8,10,12,13,17,21};
    int socketNumber=1;
    bool exactSocket;
    Nut currentNut,turning;
    float turnClock;
    bool undo;
    void F(Part p,Vector3 at,Vector3 axis){
            var n=new Nut{on=p,seat=at,axis=axis,mask=1<<p.nuts.Count,extension=1};
            if(!p.plug){
                n.model=art.Model("Nut",p.model,at,0,Clamp(p.size/12f,.72f,1.18f));
                n.model.gameObject.layer=Loose;
            }
            p.nuts.Add(n);
    }
    void CreateFasteners(){
        Vector3 up=Vector3.up;
        for(int i=0;i<4;i++){
            var v=V(-.093f,.054f*Sin(i*PI*.5f),.054f*Cos(i*PI*.5f));
            F(wheel,v,Vector3.left);
        }
        foreach(int s in new[]{-1,1}){
            F(battery,V(.104f*s,.257f,.051f),up);
            F(rad,V(.402f*s,.427f,0),up);
            F(distributor,V(.062f*s,.078f,0),up);
            F(starterMotor,V(.07f*s,.028f,.016f),up);
            F(alternator,V(.061f*s,.098f,-.024f),up);
            foreach(int z in new[]{-1,1})F(carb,V(.066f*s,.064f,.067f*z),up);
        }
        F(filter,V(0,.129f,0),up);
        F(belt,V(.252f,.094f,.039f),Vector3.forward);
        F(hose,V(-.014f,.053f,.01f),up);
        F(hose,V(-.11f,.095f,.134f),up);
        foreach(var p in plugs)F(p,V(0,.064f,0),up);
        foreach(var p in parts){
            if(p.maxTurns!=p.nuts.Count)Debug.LogError("Unexpected fastener count for "+p.id);
            PoseNuts(p,true);
        }
    }
    void PoseNuts(Part p,bool snap){
        foreach(var b in p.nuts){
            float v=b.tight?0:1;
            if(snap)b.extension=v;else b.extension=MoveTowards(b.extension,v,dt*4.5f);
            if(b.model){
                if(b.model.gameObject.activeSelf!=p.installed)b.model.gameObject.SetActive(p.installed);
                if(!p.installed)continue;
                b.model.localPosition=b.seat+b.axis*(.017f*b.extension);
                b.model.localRotation=Quaternion.FromToRotation(Vector3.up,b.axis)*Q(0,-b.extension*485);
            }else if(p.plug&&p.installed){
                p.model.localPosition=p.socket+Vector3.up*.012f*b.extension;
                p.model.localRotation=Q(0,-b.extension*735);
            }
        }
    }
    Nut NearNut(Part p,bool release,out float distance){
        var eye=cam.transform.position;var fwd=cam.transform.forward;
        distance=1000;
        Nut result=null;
        foreach(var b in p.nuts){
            Vector3 diff=b.location-eye;
            float dist=Vector3.Cross(diff,fwd).magnitude;
            if(!exactSocket&&release!=b.tight)dist+=4;
            if(dist<distance){distance=dist;result=b;}
        }
        return result;
    }
    void FastenerPrompt(Part p){
        if(p.snapFit){
            prompt=p.title+"  /  на месте";hint="ПКМ   снять";currentNut=null;return;
        }
        prompt=p.title+"   "+p.turns+" / "+p.maxTurns;
        currentNut=NearNut(p,p.Fixed||Secondary,out float miss);
        if(!spanner){
            hint=p.Rim&&p.corner==liftCorner&&p.Fixed&&lifted?"[J]  опустить домкрат":"[R]  трещотка   •   "+p.size+" мм";
            return;
        }
        if(!exactSocket)socketNumber=Array.IndexOf(sizes,p.size);
        if(exactSocket&&sizes[socketNumber]!=p.size){
            hint="Нужна головка "+p.size+" мм    •    Колесо мыши  сменить";return;
        }
        if(exactSocket&&miss>.061f){hint="Наведи на крепёж    •    "+p.size+" мм";return;}
        if(p.Rim&&p.corner==liftCorner&&lifted&&p.Fixed)hint="[J]  опустить домкрат   •   ПКМ  ослабить";
        else if(p.Fixed)hint="Затянуто   •   ПКМ  ослабить";
        else hint=(exactSocket?"ЛКМ  затянуть":"ЛКМ  затягивать")+"    •    ПКМ  "+(p.turns==0?"снять":"ослабить");
    }
    void TurnNut(Part p,bool use,bool hold,bool secondary){
        if(p.snapFit){if(secondary)Take(p);return;}
        if(!spanner){if(use)ToggleTool();return;}
        float scroll=mouse.scroll.ReadValue().y;
        bool release=secondary||(!exactSocket&&scroll<0);
        if(!release&&!hold&&(exactSocket||scroll<=0))return;
        if(running){Say("Заглуши двигатель, пока не намотало рукав.");return;}
        if(exactSocket&&sizes[socketNumber]!=p.size){if(use||secondary)Say("Головка не подходит. Здесь "+p.size+" мм.");return;}
        if(p.Rim&&release&&(!brake||Abs(speed)>.061f||p.corner!=liftCorner||!lifted)){
            Say("Подними этот угол домкратом.   [J]    у колеса");return;
        }
        if(release&&p.turns==0){
            if(secondary&&CanLift(p))Take(p);
            return;
        }
        if(!release&&(boltTime>0||p.Fixed))return;
        if(release&&!CanLift(p))return;
        var nut=NearNut(p,release,out float miss);
        if(nut==null||exactSocket&&miss>.061f)return;
        if(nut.tight!=release)return;
        if(release){
            p.tightBits&=~nut.mask;p.turns--;
        }else{
            p.tightBits|=nut.mask;p.turns++;
        }
        Cue("ratchet");undo=release;turnClock=boltTime=.318f;turning=nut;
        if(p.Fixed){
            Say(p.Rim&&p.corner==liftCorner&&lifted?"Колесо затянуто.  [J]   опустить домкрат":p.title+"   •   затянуто",p.Rim?4.1f:1.6f);
            Cue("set");
        }
    }
    void TorqueFrame(){
        if(Down(Key.T)&&hand==null){
            exactSocket=!exactSocket;
            Say(exactSocket?"Точный режим. Выбирай головку колёсиком, целься в каждую гайку.":"Подбор головки и следующего крепления автоматический.",4.5f);
            Cue("click");
        }
        if(spanner&&exactSocket){
            float scroll=mouse.scroll.ReadValue().y;
            int shift=scroll>0||Down(Key.RightBracket)?1:scroll<0||Down(Key.LeftBracket)?-1:0;
            if(shift!=0){if(notice!=null&&notice.StartsWith("Головка не подходит"))noticeTime=0;socketNumber=(socketNumber+sizes.Length+shift)%sizes.Length;Cue("click");}
        }
        foreach(var p in parts)if(!p.fluid)PoseNuts(p,false);
        turnClock=Max(0,turnClock-dt);
        if(!spanner)return;
        var home=V(.233f,-.151f,.467f);
        var atRest=Q(-52,-28,8);
        var b=turning;
        if(turnClock<=0||b==null||!b.on.installed||Vector3.Distance(cam.transform.position,b.location)>3.05f){
            ratchet.localPosition=home;ratchet.localRotation=atRest;
            return;
        }
        float t=1-turnClock/.318f;
        float reach=Mix(0,.195f,t)*Mix(1,.765f,t);
        float torque=SmoothStep(-19,29,Mix(.21f,.84f,t))*(undo?-1:1);
        Vector3 normal=b.normal;
        // Approach from the lower right, so the handle never points back toward the shoulder.
        var view=cam.transform;
        var diagonal=-.82f*view.right+.545f*view.up+.319f*view.forward;
        Vector3 forward=Vector3.ProjectOnPlane(diagonal,normal).normalized;
        if(forward.sqrMagnitude<.1f)forward=Vector3.ProjectOnPlane(-view.right,normal).normalized;
        if(forward.sqrMagnitude<.1f)forward=Vector3.forward;
        Quaternion oriented=Quaternion.LookRotation(forward,normal)*Q(0,torque);
        // For long reaches project the fastener to the arm's working radius.
        // The socket stays on the exact same screen pixel as the hardware.
        Vector3 toward=b.location-cam.transform.position;
        var projected=cam.transform.position+Vector3.ClampMagnitude(toward,.787f);
        var goal=projected-oriented*V(0,-.072f,.123f);
        ratchet.SetPositionAndRotation(Vector3.Lerp(cam.transform.TransformPoint(home),goal,reach),
            Quaternion.Slerp(cam.transform.rotation*atRest,oriented,reach));
    }
    void WrenchHUD(){
        if(!spanner||driving)return;
        string text="Головка   "+sizes[socketNumber]+" мм    •    T   "+(exactSocket?"точный режим":"автоподбор");
        Type(text,27,screenH-77,490,15,paper,true,TextAnchor.MiddleLeft,true);
        if(action!=ActionType.Tighten||targetPart==null)return;
        foreach(var b in targetPart.nuts){
            var pt=cam.WorldToScreenPoint(b.location);
            if(pt.z<.04f)continue;
            float x=pt.x/uiScale,y=screenH-pt.y/uiScale;
            Color c=b.tight?mint:amber;
            float r=exactSocket?4.9f:3.1f;
            if(b==currentNut)r+=1.5f;
            RectFill(x-r*.5f-1,y-r*.5f-1,r+2,r+2,Dark(.8f));
            RectFill(x-r*.5f,y-r*.5f,r,r,c);
            if(b==currentNut&&!b.tight){
                for(int i=0;i<12;i++){
                    float a=i*2*PI/12,k=(i+1)*2*PI/12;
                    Line2D(new Vector2(x+8*Cos(a),y+8*Sin(a)),new Vector2(x+8*Cos(k),y+8*Sin(k)),1.3f,c);
                }
            }
        }
    }
    sealed partial class Record {public int[] tight;public bool precise;public int toolSize;}
    void WriteFasteners(Record r){
        r.overhaul=overhaul;r.tight=parts.ConvertAll(p=>p.tightBits).ToArray();r.precise=exactSocket;r.toolSize=socketNumber;
    }
    void ReadFasteners(Record r){
        LoadCore(r);
        exactSocket=r.precise;socketNumber=Clamp(r.toolSize,0,sizes.Length-1);turning=null;turnClock=boltTime=0;
        for(int i=0;i<parts.Count;i++){
            var p=parts[i];
            p.tightBits=r.tight!=null&&i<r.tight.Length?r.tight[i]:(1<<p.turns)-1;
            int n=0;foreach(var b in p.nuts)if(b.tight)n++;
            if(n!=p.turns)p.tightBits=(1<<p.turns)-1;
            PoseNuts(p,true);
        }
    }
}
}
