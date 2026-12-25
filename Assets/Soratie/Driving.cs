using UnityEngine;
using UnityEngine.InputSystem;
using static Soratie.Art;
using static UnityEngine.Mathf;

namespace Soratie {
public partial class Game
{
    Transform person;
    CharacterController motor;
    float yaw=141,pitch=16,vertical,bob,stride,lookSpeed=.103f;
    float speed,rpm,steer,spin,heading,crank,reverseTime,bump,roll,surge;
    float km,heat=19,damage;
    bool running,brake=true,starting;
    int gear;
    bool listOpen,mapOpen;
    float distanceFromRoad;
    float fov=68;
    Vector3 lastSafe;
    int cash=146;
    bool firstFire,didDrive;
    partial void CreateActor(){
        person=Root("Mechanic",world,V(-2.642f,.026f,3.589f));
        person.gameObject.layer=Person;
        motor=person.gameObject.AddComponent<CharacterController>();
        motor.radius=.254f;motor.height=1.769f;motor.center=Vector3.up*.887f;
        motor.skinWidth=.02f;motor.stepOffset=.29f;motor.slopeLimit=53;
        Physics.IgnoreLayerCollision(Person,Loose,true);
        Physics.IgnoreLayerCollision(Person,Interact,true);
        cam.transform.position=person.position+Vector3.up*1.622f;
        cam.transform.rotation=Q(pitch,yaw);
        lastSafe=car.position;
        Lock(true);
    }
    void Lock(bool value){
        if(value)steadyFrame=Time.frameCount+2;
        Cursor.lockState=value?CursorLockMode.Locked:CursorLockMode.None;
        Cursor.visible=!value;
    }
    void Pause(bool value){
        paused=value;confirmingNew=false;SyncModal();
    }
    void SyncModal(){
        bool modal=paused||listOpen||mapOpen||atAlbum;
        Lock(!modal&&!serviceMode);
        Time.timeScale=modal?0:1;
        AudioListener.pause=modal;
    }
    partial void InputFrame(){
        if(kb==null||mouse==null)return;
        if(atAlbum){AlbumKeys();return;}
        bool prior=mapOpen||listOpen;
        if(Down(Key.Escape)){
            if(optionScreen){ToggleOptions(false);return;}
            if(rangefinder&&!listOpen&&!mapOpen&&!paused){if(viewing){viewing=false;ChooseFilm(0,printWeight);}else DropVilke();return;}
            if(serviceMode&&!listOpen&&!mapOpen&&!paused){EndCalibration();return;}
            if(listOpen||mapOpen){listOpen=mapOpen=false;}
            else Pause(!paused);
        }
        if(paused){if(Down(Key.O)&&!optionScreen)ToggleOptions(true);else OptionInput();return;}
        if(Down(Key.Tab)){listOpen=!listOpen;mapOpen=false;}
        if(Down(Key.M)){mapOpen=!mapOpen;listOpen=false;}
        if(prior!=(mapOpen||listOpen))SyncModal();
        BookInput();
        if(prior||mapOpen||listOpen)return;
        if(Down(Key.F6)){ViewAlbum();return;}
        if(Down(Key.F4)){LiftVilke();return;}
        if(Down(Key.F9)){if(rangefinder)DropVilke();if(serviceMode)EndCalibration();Rescue();}
        if(Down(Key.F2))HUD=!HUD;
        if(Down(Key.F3)){reducedMotion=!reducedMotion;ClearAir();StoreOptions();Say(reducedMotion?"Спокойная камера":"Обычная камера");}
        ExtraKeys();
    }
    partial void ExtraKeys();
    void Rescue(){
        onBus=stopNow=false;PutToolAway();ResetTravel();
        glasses=dancing=false;ClearAir();ResetSwim();ResetField();EmptyBoot();ladderTrip=0;StoreRod();ToBerth();
        if(driving){speed=0;ExitSeat();}
        running=false;speed=0;crank=0;heading=0;steer=0;rpm=0;brake=true;gear=0;slipTime=0;
        car.position=V(0,.006f,0);car.rotation=Quaternion.identity;
        liftCorner=Max(0,Trouble);RestoreLift(!ReadyWheels,car.position,car.rotation);
        if(hand!=null)Drop();
        foreach(var p in parts){
            if(p.installed)continue;
            p.rb.isKinematic=true;
            p.model.position=p.home;p.model.rotation=p.homeRotation;
            p.collider.enabled=true;
        }
        motor.enabled=false;person.position=V(-2.642f,.026f,3.589f);motor.enabled=true;
        yaw=141;pitch=16;vertical=0;Say("Трактор дяди вернул машину и детали в гараж.",4);
    }
    partial void TickActor(){
        noticeTime-=dt;
        if(mouse==null||kb==null)return;
        if(serviceMode){CalibrationInput();return;}
        var delta=Time.frameCount<=steadyFrame||Cursor.lockState!=CursorLockMode.Locked?Vector2.zero:mouse.delta.ReadValue();
        if(Cursor.lockState!=CursorLockMode.Locked && mouse.leftButton.wasPressedThisFrame)Lock(true);
        float sens=lookSpeed*(rangefinder&&viewing?Min(1,32f/barrels[objective]):Held(Key.LeftAlt)?.45f:1);
        yaw+=Clamp(delta.x*sens,-73,73);
        pitch=Clamp(pitch-Clamp(delta.y*sens*(invertView?-1:1),-65,65),-84,85);
        fov=Lerp(fov,Held(Key.LeftAlt)?(AtTV?TVAngle():38):(driving||onTractor)?fieldAngle+2:fieldAngle,1-Exp(-11*dt));
        cam.fieldOfView=fov;
        if(onTractor){TractorInput();return;}
        if(driving){
            yaw=Clamp(yaw,-178,178);
            if(Down(Key.F)){ExitSeat();return;}
            if(Down(Key.C)){yaw=0;pitch=5;}
            DriveInput();return;
        }
        if(onBus){CoachKeys();return;}
        if(glasses){ThroughGlass();return;}
        if(dancing){DanceInput();return;}
        if(TripStep())return;
        if(boating){BoatInput();return;}
        if(Fishing){FishInput();return;}
        if(!rangefinder&&Down(Key.F)&&BesideTractor()){FieldSeat();return;}
        if(!rangefinder&&Down(Key.F)&&AtBus()){EnterCoach();return;}
        if(!rangefinder&&Down(Key.F)&&AtSkiff()){Board();return;}
        if(!rangefinder&&LadderStep())return;
        var crouch=!afloat&&(Held(Key.LeftCtrl)||Held(Key.C));
        motor.height=MoveTowards(motor.height,crouch?1.115f:1.769f,dt*4);
        motor.center=Vector3.up*(motor.height*.5f+.004f);
        Vector3 axes=V((Held(Key.D)?1:0)-(Held(Key.A)?1:0),0,(Held(Key.W)?1:0)-(Held(Key.S)?1:0)).normalized;
        bool sprint=Held(Key.LeftShift)&&hand==null&&!crouch;
        float pace=crouch?1.53f:sprint?5.8f:hand!=null?2.61f:3.57f;
        if(motor.isGrounded)vertical=Down(Key.Space)?4.808f:-2;
        vertical=Max(-28,vertical-15.8f*dt);
        SwimStep(ref pace,axes);
        Vector3 desired=Q(0,yaw)*axes*pace;
        motor.Move((desired+Vector3.up*vertical)*dt);
        if(person.position.y< -4.8f||Abs(person.position.z)>735||Abs(person.position.x)>735)ReturnShore();
        if(axes.sqrMagnitude>0&&motor.isGrounded&&!wetFeet){
            stride+=pace*dt;
            bob+=pace*dt*3.74f;
            if(stride>.69f+pace*.073f){stride=0;Cue("step");}
        }
        var lift=reducedMotion?0:Sin(bob*2)*.016f;
        cam.transform.position=person.position+V(0,motor.height-.149f+lift,0);
        cam.transform.rotation=Q(pitch,yaw,reducedMotion?0:Sin(bob)*.2f);
        if(rangefinder)return;
        LeanOverWing();UseGarage();SwimPrompt();CoachPrompt();
        if(BesideTractor()&&action==ActionType.None&&prompt==""){prompt="[F]   Сесть в трактор";hint="VEIKKO    /    K64";}
        if(AtSkiff()&&action==ActionType.None&&!atLadder){prompt="[F]   Сесть в лодку";hint="SAUKKO   /   6 л. с.";}
    }
    void ReturnShore(){
        motor.enabled=false;person.position=V(-1.29f,1.7f,6.6f);motor.enabled=true;vertical=0;
        Say("Рыбак Пекка вытащил тебя на берег.");
    }
    void Sit(){
        if(winched||ropeHeld){Say("Сначала отцепи трос");return;}
        motor.enabled=false;driving=true;yaw=0;pitch=6;
        spanner=false;ratchet.gameObject.SetActive(false);doorOpen=false;
        prompt=hint="";focus=default;
        Cue("clunk");Say("Удерживайте [I]   зажигание     •     [Пробел]   ручник",4);
    }
    void ExitSeat(){
        if(Abs(speed)>1.2f){Say("Притормозите перед выходом");return;}
        brake=true;speed=0;crank=0;starting=false;gear=0;slipTime=0;
        driving=false;doorOpen=true;
        Vector3 place=car.TransformPoint(V(-1.37f,.13f,-.24f));
        foreach(var delta in new[]{V(-1.37f,0,-.23f),V(-1.36f,0,-1.04f),V(-1.38f,0,.82f),V(1.42f,0,-.16f),V(0,0,-2.55f)}){
            Vector3 pt=car.TransformPoint(delta)+Vector3.up*.24f;
            if(Physics.CheckCapsule(pt+Vector3.up*.29f,pt+Vector3.up*1.41f,.265f,WalkMask))continue;
            place=pt;break;
        }
        person.position=place;motor.enabled=true;
        vertical=0;yaw=heading+41;pitch=17;Cue("clunk");
    }
    string Fault(){
        if(!battery.Fixed)return !battery.installed?"Нет питания. Нужен аккумулятор.":"Проверьте клеммы аккумулятора.";
        if(Flat)return "Разряжен аккумулятор. Зарядник у тисков.";
        if(!starterMotor.Fixed)return "Реле щёлкает. Стартер не закреплён.";
        if(!BlockDone)return TornioFault();
        if(!Ignition)return "Нет искры. Проверь свечи и трамблёр.";
        if(!carb.Fixed)return "Смесь не поступает. Проверь карбюратор.";
        if(fuel<.05f)return "Стартер крутит, но бак пуст.";
        if(oilLevel<2.1f)return "Щуп сухой. Залейте хотя бы 2,1 л масла.";
        if(!filter.Fixed)return "Подсос воздуха. Проверьте корпус фильтра.";
        if(!Charging)return "Проверь генератор и натяжение ремня.";
        if(!rad.Fixed)return "Не закреплён радиатор.";
        if(damage>=1)return "Двигатель перегрелся. Дайте ему остыть.";
        return "";
    }
    void Off(string msg){
        running=false;starting=false;rpm=0;crank=0;
        Cue("shutdown");Say(msg,2.6f);
    }
    void DriveInput(){
        DashTarget();
        bool useKey=Held(Key.I)||dashAim==Control.Ignition&&HoldPrimary;
        if(Down(Key.Space)||Clicked(Control.Brake)){
            if(!ReadyWheels){Say("Затяни гайки.   "+wheelNames[Trouble]+" колесо.");return;}
            if(JackActive){Say("Машина на домкрате. Заглуши мотор и нажми J у колеса.",4);return;}
            brake=!brake;Cue("brake");Say(brake?"Ручник затянут":"Ручник отпущен",1.5f);
        }
        if(Power&&(Down(Key.H)||Clicked(Control.Horn))){Cue("horn");WarnVappu();if(testState==Survey.Alarm)heardHorn=true;}
        TurnKey(useKey,Down(Key.I)||Clicked(Control.Ignition));
        if(Down(Key.B)){hoodOpen=!hoodOpen;Cue("clunk");}
        if(Down(Key.G)){doorOpen=!doorOpen;Cue("clunk");}
        AdditionalDriveKeys();
    }
    void TurnKey(bool useKey,bool tap){
        if(tap&&running){Off("Зажигание выключено");return;}
        if(!running){
            if(useKey&&!SafeCrank){crank=0;starting=false;rpm=0;Say("Выжми сцепление   /   Shift, или включи нейтраль   /   N");}
            else if(useKey&&crank>=0){
                if(!starting)Cue("click");
                starting=true;crank+=dt;
                rpm=CrankPower?232+32*Sin(crank*33):0;
                if(crank>(CrankPower?1.39f:.29f)){
                    var fault=Fault();
                    if(fault==""){
                        running=true;firstFire=true;starting=false;crank=0;rpm=1852;
                        Cue("catch");Say(serviceMode?"Кнопка пуска   /   двигатель работает":!ReadyWheels?"Мотор ожил. Теперь закрепите колесо.":hoodOpen?"Завелась! Закройте капот перед выездом.":"Завелась!  [Пробел]  ручник    [W]  ехать",4);
                    }else{Say(fault,3.6f);crank=-1;starting=false;rpm=0;Cue("click");}
                }
            }else if(!useKey){crank=0;rpm=0;starting=false;}
        }
    }
    partial void AdditionalDriveKeys();
    partial void TickCar(){
        bonnet=MoveTowards(bonnet,hoodOpen?1:0,dt*1.75f);
        opening=MoveTowards(opening,doorOpen?1:0,dt*2.01f);
        hood.localRotation=Q(-66*SmoothStep(0,1,bonnet));
        door.localRotation=Q(0,65*SmoothStep(0,1,opening));
        AnimateTornio();
        if(running&&(!BlockDone||!battery.Fixed||!rad.Fixed||!filter.Fixed||fuel<=0||oilLevel<1.5f))Off(Fault());
        FittingsFrame();
        LiftStep();TyreStep();if(!ReadyWheels||JackActive)brake=true;
        float v0=speed;
        float left=driving&&Held(Key.A)?1:0,right=driving&&Held(Key.D)?1:0;
        float target=Clamp(right-left+(AlignmentPull+tyrePull)*Mix(2.76f,11,Abs(speed)),-1,1);
        steer=MoveTowards(steer,target,dt*(target==0?3.6f:2.8f));
        float wheelAngle=steer*Lerp(33,6,InverseLerp(1,25,Abs(speed)));
        bool gas=driving&&Held(Key.W),back=driving&&Held(Key.S);
        if(back&&speed<=.21f)reverseTime+=dt;else reverseTime=0;
        if(stickShift)ManualStep(gas,back);
        else if(brake)speed=MoveTowards(speed,0,10.3f*dt*WetGrip);
        else if((gas&&speed<-.1f)||(back&&speed>.05f))speed=MoveTowards(speed,0,9.4f*dt*WetGrip);
        else if(running&&gas)speed+=dt*Max(0,4.4f-Abs(speed)*.117f)*PullFactor;
        else if(running&&back&&reverseTime>.28f)speed=MoveTowards(speed,-7.25f,dt*3.07f);
        else speed=MoveTowards(speed,0,dt*(.682f+Abs(speed)*.048f));
        distanceFromRoad=RoadAt(car.position);
        bool rough=distanceFromRoad>4.06f;
        if(rough)speed=MoveTowards(speed,0,dt*Abs(speed)*.31f);
        // Hill load and friction on a loose shoulder.
        if(!back&&!brake&&Abs(speed)>1.47f&&distanceFromRoad<8)
            speed-=Clamp(car.forward.y,-.19f,.19f)*dt*5.25f;
        if(maxFlat>.001f)speed=MoveTowards(speed,0,dt*maxFlat*(1.332f+.586f*Abs(speed)));
        float da=LateralStep(wheelAngle,rough,back,gas,v0);
        if(Abs(speed)>.001f){
            float turn=heading+da;
            Quaternion rotation=Q(0,turn);
            Vector3 travel=Q(0,turn-sideSlip)*Vector3.forward*speed*dt;
            Vector3 next=car.position+travel;
            float elevation=Surface(next.x,next.z);
            if(elevation< -1.96f||Abs(next.x)>712||Abs(next.z)>712){
                speed=0;brake=true;Off("Глубоко!   [F9]  вызвать трактор");
            }else{
                Vector3 ahead=rotation*Vector3.forward*1.22f,across=rotation*Vector3.right*.723f;
                float nose=Surface(next.x+ahead.x,next.z+ahead.z),rear=Surface(next.x-ahead.x,next.z-ahead.z);
                float r=Surface(next.x+across.x,next.z+across.z),l=Surface(next.x-across.x,next.z-across.z);
                float gradeX=-Atan2(nose-rear,2.44f)*Rad2Deg,gradeZ=Atan2(r-l,1.446f)*Rad2Deg;
                next.y=Max(elevation,(nose+rear+r+l)*.25f)+.006f;
                Quaternion align=Q(gradeX,turn,gradeZ);
                bool collision=Physics.CheckBox(next+align*V(0,.694f,0),V(.805f,.393f,2.013f),align,1|(1<<TractorLayer),QueryTriggerInteraction.Ignore);
                if(collision){
                    if(Abs(speed)>1.6f){Cue("crash");bump=1;Say("Ну вот. Только покрасил…");CollisionCrate(Abs(speed),false);Crumple(next,align,speed);}
                    turnRate=sideSlip=0;speed=-speed*.116f;
                }else{
                    heading=turn;
                    car.SetPositionAndRotation(next,align);
                    if(!rough&&Abs(speed)<10)lastSafe=next;
                    km+=Abs(speed)*dt*.001f;
                    spin+=speed*dt/.302f*Rad2Deg;
                    if(!didDrive&&next.z>12){didDrive=true;Say("Первая поездка   •   [M]  карта окрестностей",4);}
                }
            }
        }
        RideStep(v0,rough);
        Shader.SetGlobalMatrix("_CarInverse",car.worldToLocalMatrix);
        Shader.SetGlobalVector("_MissingTyres",new Vector4(wheels[0]?0:1,wheels[1]?0:1,wheels[2]?0:1,wheels[3]?0:1));
        var wheelPos=wheel.model.position;
        Shader.SetGlobalVector("_LooseWheel",new Vector4(wheelPos.x,wheelPos.y,wheelPos.z,!wheel.installed&&hand!=wheel?1:0));
        float a=Abs(speed);
        if(!stickShift)gear=a<.21f?0:speed<0?-1:a<8.5f?1:a<15.4f?2:a<23?3:4;
        StepGearbox();
        if(running){
            float desire=Max(IdleRev(),a*(gear<=1?535:gear==2?291:gear==3?191:132)+(gas||back?385:0));
            if(stickShift)desire=ManualRevs(a,gas);
            else if(brake&&gas)desire=4921;
            if(blip)desire=3823+(PullFactor-1)*1407+67*Sin(Time.time*32);
            rpm=Lerp(rpm,desire*(1+driveSlip),1-Exp(-dt*6.8f));
            fuel=Max(0,fuel-dt*(.0018f+rpm*.0000017f+(gas||blip?.0042f:0))*BurnRate);
        }
        TuneResponse();CalibrationFrame();
        for(int i=0;i<4;i++)if(wheels[i]){
            bool opposite=i%2==1;
            wheels[i].localRotation=Q(0,WheelYaw(i,wheelAngle)+(opposite?180:0))*Q(opposite?-spin:spin);
        }
        SpinColumn(wheelAngle);
        needle.localRotation=Q(0,0,130-a*3.6f*260/160);
        bump=MoveTowards(bump,0,dt*3);
        if(driving){
            roll=Lerp(roll,Clamp(-cornerForce*.081f,-1.38f,1.38f),1-Exp(-dt*6.3f));
            surge=Lerp(surge,Clamp((speed-v0)/Max(.005f,dt),-8,5),1-Exp(-dt*5));
            float shake=(running?.0014f:.0002f)+bump*.031f+Min(a,21)*(rough?.0014f:.00026f);
            if(reducedMotion){roll=0;shake=0;surge=0;}
            float shoulder=Mix(83,141,Abs(yaw));
            float lean=yaw>0?.321f:-.265f;
            var local=driver+V(-Sin(yaw*Deg2Rad)*.025f+shoulder*lean,.035f*shoulder+Sin(Time.time*33)*shake,-.004f*surge+shoulder*.024f);
            // The head pivots about the neck when looking down at the lever.
            if(!reducedMotion){
                var nod=Mix(29,72,pitch);
                local+=V(.028f*Sin(yaw*Deg2Rad),-.017f,.067f)*nod;
            }
            LeanOut(ref local);
            cam.transform.SetPositionAndRotation(car.TransformPoint(local),car.rotation*Q(pitch+surge*.083f,yaw,roll+shake*Cos(Time.time*38)*10));
        }
    }
}
}
