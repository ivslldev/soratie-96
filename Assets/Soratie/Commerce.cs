using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;
using static Soratie.Art;

namespace Soratie {
public partial class Game
{
    sealed partial class Local {
        public Transform root,head,larm,rarm,lleg,rleg;
        public float talk,tempo;
        public Quaternion gaze;
    }
    sealed class Good {
        public string id,title;
        public int price,count;
        public Good(string id,string title,int price){this.id=id;this.title=title;this.price=price;}
        public int Cost=>count*price;
    }
    readonly Good[] goods={
        new("milk","Молоко",5),new("sausages","Колбаски",11),new("beans","Кофе",18),
        new("soda","Лимонад",6),new("oilrefill","Масло • 4 л",32)};
    int empties,oilPacks,bill;
    Transform market,station,ailas,jetty,shopSign;
    Local seppo,aila;
    List<Local> villagePeople=new();
    bool trading=>hour>=8&&hour<22;
    bool storeDirty;
    int chat;
    Local Neighbor(string id,Transform parent,Vector3 p,float yaw,float scale=1){
        Transform body=art.Model(id,parent,p,yaw,scale);
        Transform Limb(string label,float x,float y)=>art.Model(id+label,body,V(x,y,0));
        Local local=new(){
            root=body,head=Limb("Head",0,1.513f),
            larm=Limb("LeftArm",-.218f,1.38f),rarm=Limb("RightArm",.218f,1.38f),
            lleg=Limb("LeftLeg",-.108f,.85f),rleg=Limb("RightLeg",.108f,.85f),
            tempo=villagePeople.Count*2.362f,gaze=Quaternion.identity
        };
        Box(body,V(0,.93f,0),V(.465f,1.84f,.343f));
        FacialRig(local,id);villagePeople.Add(local);return local;
    }
    void UpdatePeople(){
        foreach(var n in villagePeople){
            if(!n.root.gameObject.activeInHierarchy)continue;
            Vector3 eye=n.head.position;
            Vector3 target=cam.transform.position-eye;
            if(target.sqrMagnitude>2400)continue;
            float time=Time.time+n.tempo;
            float dis=target.magnitude;
            FaceAction(n,dis,time);
            n.talk=Max(0,n.talk-dt);
            bool talking=n.talk>.2f;
            var look=n.root.InverseTransformDirection(target.normalized);
            float nod=1.24f*Sin(time*1.78f)+n.travel*(1.91f*Sin(n.spoken*7.673f)+2.38f)+n.accent*5.21f;
            float glance=3*Sin(time*.61f);
            if(dis<6&&look.z>-.4f){
                glance+=Clamp(Atan2(look.x,look.z)*Rad2Deg,-53,53);
                nod-=Clamp(Asin(look.y)*Rad2Deg,-27,27);
            }else nod+=6;
            n.gaze=Quaternion.Slerp(n.gaze,Q(nod,glance,.73f*Sin(time*1.58f)+n.travel*3.86f*Sin(n.spoken*2.51f)),dt*5.68f);
            n.head.localRotation=n.gaze;
            n.larm.localRotation=Q(1.67f*Sin(2.13f*time)-3-8*n.accent,0,-1.93f-5.36f*n.accent);
            n.rarm.localRotation=Quaternion.Slerp(n.rarm.localRotation,
                Q(talking?-18-11*Sin(4*n.spoken)-18*n.accent:-4+1.32f*Sin(1.88f*time),-9*n.travel,talking?10+7*n.accent:1.68f),dt*5);
        }
    }
    partial void MakeCommerce(){
        market=Place("Market",E(204,160,.154f),180);
        Print(market,12,V(0,3.981f,5.917f),5.689f,1.064f,180,true);
        Print(market,25,V(1.462f,1.637f,4.224f),.958f,.322f,180);
        Print(market,16,V(-2.118f,2.131f,-3.088f),1.89f,.313f,180,true);
        Print(market,17,V(-5.43f,2.154f,1.948f),2.266f,.376f,-90);
        Place("RedCrate",V(-5.268f,-.055f,5.063f),13,market);
        Place("RedCrate",V(-5.097f,-.055f,5.58f),-5,market);
        station=Place("Station",E(218,154,.043f));
        foreach(int s in new[]{-1,1}){
            Print(station,13,V(0,.831f,s*1.57f),.579f,.286f,s>0?180:0);
            Print(station,13,V(0,.831f,s*1.04f),.579f,.286f,s>0?0:180);
            Print(station,13,V(0,3.904f,s*3.592f),2.315f,.327f,s>0?180:0,true);
        }
        seppo=Neighbor("Seppo",market,V(3.56f,.005f,1.19f),-9);
        Target("seppo","Сеппо",seppo.root,V(0,1.472f,0),.562f,3.61f);
        ailas=Place("Ailas",E(-128,166,.321f),-90);
        aila=Neighbor("Aila",ailas,V(1.449f,0,1.609f),-33,.94f);
        Target("aila","Поговорить с Айлой",aila.root,V(0,1.41f,0),.54f,2.95f);
        for(int s=-1;s<=1;s+=2){
            for(int i=0;i<3;i++)Place("Fence",E(-134.11f,166.1f+s*(3.71f+2.83f*i)),90);
        }
        Place("Postbox",E(-134.85f,164.49f),-83);
        GravelLot(201.24f,157.83f,26.94f,16.47f);MakeKatsastus();
        GravelLot(-134,166,5,3.29f);
    }
    void Tell(Local who,string line,float time=4.4f,string response=null){
        Reply(who,response??(who==seppo?(who.times%2==0?"s_joo":"s_no"):"a_no"),time);
        Say((who==seppo?"Сеппо":"Айла")+"   «"+line+"»",time);
    }
    Good Product(string key){
        foreach(var g in goods)if(g.id==key)return g;
        return null;
    }
    string Bill()=>bill+" mk";
    partial void AdjustPrompt(){
        var s=activeSpot;string k=s.key;
        if(Product(k) is Good g){
            prompt="[E]   В корзину   /   "+g.title+"    "+g.price+" mk";
            hint=g.count>0?"В корзине   "+g.count+"   •   ПКМ  вернуть":"Оплата у входа";
            return;
        }
        switch(k){
            case "till":case "seppo":
                prompt=trading?bill>0?"[E]   Оплатить   /   "+Bill():"[E]   Поговорить с Сеппо":"Касса закрыта";
                if(trading&&bill<=0&&fishBasket>0)prompt="[E]   Продать окуней   /   "+fishBasket*8+" mk";
                hint="KUIKKA   •   08:00 – 22:00";
                break;
            case "aila":
                prompt=errand==1?"[E]   Передать покупки":"[E]   Поговорить с Айлой";
                hint=errand==1?"Колбаски   "+Min(1,sausages)+"/1     Молоко   "+Min(1,milk)+"/1":"";
                break;
            case "returns":
                prompt="[E]   Сдать бутылки   /   "+empties+" шт.";
                hint="1 mk за бутылку из-под лимонада";
                break;
            case "pump":
                prompt="[E]   Заправить машину";
                hint="95   •   4 mk/л   •   до 5 л за раз";break;
        }
        MoreLocalPrompts();
    }
    partial void MoreLocalPrompts();
    void PutBack(){
        if(activeSpot!=null&&Product(activeSpot.key) is Good g&&g.count>0){
            g.count--;bill-=g.price;Cue("take",.44f);
        }
    }
    void PayAtCounter(){
        if(!trading){Say("На кассе табличка. Магазин работает с 8 до 22.");return;}
        if(bill<=0&&fishBasket>0){cash+=8*fishBasket;Tell(seppo,"Уже чистил? Ладно, сам. Держи "+fishBasket*8+" марок.");fishBasket=0;Cue("set");return;}
        if(bill<=0){
            Tell(seppo,(chat++%4) switch {
                0=>"Молоко в синем холодильнике. Колбаски рядом, у красной полосы.",
                1=>"За каждую бутылку марка. Автомат за дверью справа.",
                2=>"Мужик залил в бак керосин. Спрашивает, почему не летает.",
                _=>"Если едешь к Айле, спроси, где моя лодка."
            });return;
        }
        if(cash<bill){tooShort=2.26f;Tell(seppo,"Не хватает "+(bill-cash)+" mk. Верни лишнее на полку.",4.4f,"s_ei");return;}
        ChangeTill(bill);cash-=bill;
        milk+=goods[0].count;sausages+=goods[1].count;coffeePacks+=goods[2].count;
        sodas+=goods[3].count;oilPacks+=goods[4].count;
        Cue("click");Tell(seppo,"С тебя "+Bill()+". Чек? Бумага кончилась в четверг.",4.4f,"s_kiitos");
        ClearBasket();showNeeds=4;
    }
    void ClearBasket(){foreach(var g in goods)g.count=0;bill=0;}
    void BuyPetrol(){
        if(Vector3.Distance(activeSpot.Position,car.position)>7.28f){Say("Шланг коротковат. Подгони машину под навес.");return;}
        if(running){Say("Сначала заглуши двигатель.");return;}
        if(fuel>31.96f){Say("Бак уже полный.");return;}
        float litres=Min(5,Min(32-fuel,cash/4f));
        int cost=CeilToInt(litres*4-.0001f);
        if(cost<=0){Say("На бензин не осталось ни марки.");return;}
        fuel=Min(32,fuel+litres);cash-=cost;
        Cue("pour");Say("Залито "+litres.ToString("0.0")+" л   •   –"+cost+" mk   •   в баке "+fuel.ToString("0.0")+" л");
    }
    partial void UseBusiness(string key){
        if(Product(key) is Good g){
            if(!trading){Say("Касса закрыта до 8 утра.");return;}
            if(g.count>=6){Say("По шесть упаковок в одни руки.");return;}
            g.count++;bill+=g.price;Cue("take",.56f);return;
        }
        switch(key){
            case "seppo":case "till":PayAtCounter();break;
            case "pump":BuyPetrol();break;
            case "returns":
                if(empties>0){cash+=empties;Say("Автомат проглотил бутылки.  +"+empties+" mk");empties=0;Cue("clunk");}
                else Say("В карманах нет пустых бутылок.");
                break;
            case "aila":
                if(errand==0){
                    errand=1;Tell(aila,"Раз зашёл, заскочи за колбасками и молоком. Деньги отдам.",5.1f);
                }else if(errand==1){
                    if(milk<1||sausages<1){Tell(aila,sausages<1?"Колбаски забыл. Какую ты мне теперь уху предлагаешь?":"В кофе чего налить? Воды из озера?",4.4f,sausages<1?"a_voi":"a_kahvi");break;}
                    errand=2;--milk;--sausages;cash+=82;Cue("set");
                    Tell(aila,"На, 82 марки. За сдачу заберёшь лодку у Сеппо. Или наоборот.",6.1f,"a_kiitos");
                }else Tell(aila,"Ты молодец. Ещё бы отмылся в бане, совсем бы цены тебе не было.");
                break;
        }
    }
    partial void WorldEvents(){
        UpdatePeople();DancersStep();
        if(bill>0&&!InRoom(market,7.46f,5.21f)){
            ClearBasket();Tell(seppo,"Корзину оставь в магазине. Товар разложу обратно.",4.4f,"s_hei");
        }
        if(seppo.root.gameObject.activeSelf!=trading)seppo.root.gameObject.SetActive(trading);
        if(Down(Key.O)&&!driving&&oilPacks>0){
            if(hand!=null){Say("Для канистры нужна свободная рука.");}
            else if(oil.litres>.02f){Say("В гаражной канистре ещё осталось масло.");}
            else{oil.litres=4;oilPacks--;Take(oil);Say("Канистра масла   •   4 л");}
        }
        MoreEvents();
    }
    partial void MoreEvents();
    partial void OtherHUD(){
        if(bill>0){
            float x=screenW-242,y=81;
            int n=0;foreach(var g in goods)if(g.count>0)n++;
            RectFill(x-12,y-18,224,72+24*n,Dark(.78f));
            Type("KUIKKA    /    КОРЗИНА",x,y,206,14,amber,true);
            foreach(var g in goods)if(g.count>0){
                y+=24;
                Type(g.count+"   "+g.title,x,y,154,15,paper);
                Type(g.Cost+" mk",x,y,198,15,paper,true,TextAnchor.MiddleRight);
            }
            y+=30;Type("К оплате",x,y,110,15,paper,true);
            Type(Bill(),x,y,198,15,cash>=bill?mint:amber,true,TextAnchor.MiddleRight);
        }
        if(showNeeds>0||Held(Key.V)){
            RectFill(22,347,237,oilPacks>0?54:28,Dark(.77f));
            Type("Пустых бутылок   "+empties,35,358,211,14,paper);
            if(oilPacks>0)Type("O    Масло   /   "+oilPacks+" кан.",35,382,211,14,amber,true);
        }
        MoreHUD();
    }
    partial void MoreHUD();
    sealed partial class Record {public int empties,oilPacks;public int[] basket;}
    partial void BeforeWriting(Record data){
        data.empties=empties;data.oilPacks=oilPacks;data.basket=Array.ConvertAll(goods,g=>g.count);
        WritePower(data);SaveLift(data);SaveChart(data);AdditionalSave(data);
    }
    partial void AfterReading(Record data){
        empties=data.empties;oilPacks=data.oilPacks;ClearBasket();
        if(data.basket!=null&&data.basket.Length==goods.Length)for(int i=0;i<goods.Length;i++){
            goods[i].count=Clamp(data.basket[i],0,6);bill+=goods[i].Cost;
        }
        SilenceVoices();tillGlow=tooShort=0;RefreshGroceries(true);ReadPower(data);LoadLift(data);LoadChart(data);AdditionalLoad(data);
    }
    partial void AdditionalSave(Record data);
    partial void AdditionalLoad(Record data);
}
}
