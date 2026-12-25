using UnityEngine;
using System.Collections.Generic;
using static Soratie.Art;
using static UnityEngine.Mathf;
namespace Soratie {
public partial class Game {
    readonly List<Transform>[] shelves={new(),new(),new(),new(),new()};
    readonly Transform[] shopping=new Transform[5],bargain=new Transform[5];
    readonly int[] visibleCount=new int[5];
    Transform kori;
    int carryingPacket=-1;
    float bagTime,bagRest,bagRaise;
    bool shoppingHands;
    Vector3 shelfEnd;
    void FitKori(){
        kori=Package(6,cam.transform,default);
        Vector3[] corners={V(.071f,.026f,-.125f),V(-.073f,.022f,-.069f),V(.074f,.021f,-.004f),V(-.068f,.022f,.133f),V(.061f,.019f,.132f)};
        for(int i=0;i<goods.Length;i++){
            var stock=shopping[i]=Package(i,kori,corners[i],i==3?142:175+i*4);
            stock.localScale=Vector3.one*(i==1?.745f:i==3?1:.764f);
            stock.gameObject.SetActive(false);
            var pack=bargain[i]=Package(i,cam.transform,default,180);
            SetLayer(pack,Interact);
            foreach(var r in pack.GetComponentsInChildren<Renderer>())r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            pack.gameObject.SetActive(false);
        }
        foreach(var r in kori.GetComponentsInChildren<Renderer>(true))r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        SetLayer(kori,Interact);
        kori.localScale=Vector3.one*.831f;
        kori.gameObject.SetActive(false);
    }
    void EndPurchase(){
        if(carryingPacket<0)return;
        bargain[carryingPacket].gameObject.SetActive(false);
        shopping[carryingPacket].gameObject.SetActive(goods[carryingPacket].count>0);
        carryingPacket=-1;
    }
    void RefreshGroceries(bool restore=false){
        if(!kori)return;
        if(restore)EndPurchase();
        for(int i=0;i<goods.Length;i++){
            int n=goods[i].count;
            if(!restore&&n==visibleCount[i])continue;
            bool picked=n>visibleCount[i];
            var items=shelves[i];
            for(int j=0;j<items.Count;j++)items[j].gameObject.SetActive(j>=n);
            if(!restore&&picked&&n<=items.Count&&shoppingHands){
                EndPurchase();
                carryingPacket=i;bagTime=0;
                var eye=cam.transform;
                var from=eye.InverseTransformPoint(items[n-1].position);
                shelfEnd=V(Clamp(from.x,-.29f,.4f),Clamp(from.y,-.235f,.172f),Clamp(from.z,.54f,.865f));
                bargain[i].gameObject.SetActive(true);
            }
            shopping[i].gameObject.SetActive(n>0&&(!picked||n>1||restore||!shoppingHands));
            visibleCount[i]=n;
            bagRest=2.8f;
        }
    }
    void ShoppingFrame(){
        UpdateDisplay();
        var eye=cam.transform;
        shoppingHands=bill>0&&handsVisible&&hand==null&&!spanner&&!rangefinder&&!ropeHeld&&!driving&&!onTractor&&!onBus&&!Fishing&&!afloat&&!dancing&&bodyTool<0&&!serviceMode;
        RefreshGroceries();
        if(kori.gameObject.activeSelf!=shoppingHands)kori.gameObject.SetActive(shoppingHands);
        if(!shoppingHands){EndPurchase();bagRaise=0;return;}
        bagRest-=dt;
        float h=bagRest>0?1:Mix(.16f,.66f,-eye.forward.y);
        h+=.68f*Mix(.28f,.77f,-eye.forward.y);
        bagRaise=Lerp(bagRaise,h,1-Exp(-dt*(h>bagRaise?12:3.88f)));
        float phase=showerTime*6.19f;
        float move=Min(1,smear.magnitude*.379f);
        float bob=reducedMotion?0f:.006f*Sin(phase*1.7f)*move;
        float offset=Tan(.5f*cam.fieldOfView*Deg2Rad)/.675f;
        kori.localPosition=V(-.257f*Min(1.11f,offset)+bob,(-.447f+.104f*bagRaise)*offset+Abs(bob),.51f);
        kori.localRotation=Q(-14f-5*bagRaise,9+7*move*Cos(phase),-4+bob*498);
        if(carryingPacket<0)return;
        bagTime+=dt;
        float t=Mix(0,.573f,bagTime);
        var pack=bargain[carryingPacket];
        Vector3 p1=V(.133f,-.082f,.397f),p2=V(-.027f,-.047f,.424f);
        var finish=eye.InverseTransformPoint(shopping[carryingPacket].position);
        float u=1-t;
        pack.localPosition=u*u*u*shelfEnd+3*u*u*t*p1+3*u*t*t*p2+t*t*t*finish;
        pack.localRotation=Quaternion.Slerp(Q(-4,151,-7),Quaternion.Inverse(eye.rotation)*shopping[carryingPacket].rotation,t);
        float scale=Lerp(.87f,.831f*shopping[carryingPacket].localScale.x,Mix(.09f,.9f,t));
        pack.localScale=Vector3.one*scale*Mix(.005f,.139f,bagTime);
        if(bagTime>=.573f){Cue(carryingPacket==3?"set":"loose",.15f);EndPurchase();}
    }
    void BasketHands(){
        Transform eye=cam.transform;
        var handhold=kori.TransformPoint(V(0,.311f,-.029f));
        leftGlove.Grip(handhold,kori.rotation*Q(4,11,94),.894f,eye.TransformPoint(V(-.367f,-.446f,-.149f)),dt,true);
        if(carryingPacket<0||bagTime<.079f||bagTime>.548f){rightGlove.Hide();return;}
        var pack=bargain[carryingPacket];
        Vector3 hold=pack.TransformPoint(V(carryingPacket==3?-.041f:-.084f,carryingPacket==1?.047f:.107f,.008f));
        hold-=eye.up*(.28f*(1-Mix(.078f,.177f,bagTime))+.18f*Mix(.48f,.55f,bagTime));
        rightGlove.Grip(hold,eye.rotation*Q(-33,-42,-76),.663f,eye.TransformPoint(V(.379f,-.407f,-.066f)),dt,true);
    }
}
}
