using System;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using static Soratie.Art;

namespace Soratie {
public partial class Game
{
    // One skinned renderer per hand. Blender supplies the wrist, phalanx pivots
    // and a normalized pair of bone influences for each indexed vertex.
    sealed class Glove {
        public Transform root,sleeve,cuff,upper,eye;
        public Transform[] bones;
        public int side;
        public float curl;
        public Vector3 grip;
        public Quaternion gripRotation;
        public void Grip(Vector3 hold,Quaternion rot,float fist,Vector3 elbow,float elapsed,bool snap,bool pinch=false,Transform cab=null){
            if(!root.gameObject.activeSelf){root.gameObject.SetActive(true);snap=true;}
            float mix=snap?1f:1-Exp(-elapsed*31);
            grip=Vector3.Lerp(grip,hold,mix);
            gripRotation=Quaternion.Slerp(gripRotation,rot,mix);
            curl=Lerp(curl,fist,mix);
            var wrist=grip-gripRotation*(pinch?V(-.033f,-.049f,.104f):V(0,-.032f,.089f));
            root.SetPositionAndRotation(wrist,gripRotation);
            for(int i=0;i<4;i++){
                float f=Clamp(curl*(.988f+.018f*i),0,1.1f);
                float spread=side*(i-1.5f)*(1-f)*2.62f;
                int j=i*3+1;
                if(pinch){
                    bones[j].localRotation=Q(i==0?17:i==1?26:i==2?53:61,side*(i-1.2f)*1.4f,0);
                    bones[j+1].localRotation=Q(i==0?57:i==1?56:86);
                    bones[j+2].localRotation=Q(i==0?43:i==1?40:58);
                }else{
                    bones[j].localRotation=Q(7+36*f,spread,0);
                    bones[j+1].localRotation=Q(7+65*f);
                    bones[j+2].localRotation=Q(4+44*f);
                }
            }
            float thumb=Clamp01(curl);
            bones[13].localRotation=pinch?Q(8,-9,25):Q(6+6*thumb,side*(3-8*thumb),side*(4+11*thumb));
            bones[14].localRotation=pinch?Q(22,26,4):Q(3+27*thumb,side*(13-3*thumb),side*(3*thumb));
            bones[15].localRotation=pinch?Q(5,43,-1):Q(10*thumb,side*(4+46*thumb));
            ArmPose(wrist,elbow,cab);
        }
        void ArmPose(Vector3 wrist,Vector3 pole,Transform cab){
            // Two rigid sections meet at an actual elbow. The old single mesh
            // used to stretch across the entire engine bay during a reach.
            const float radius=.303f,humerus=.319f;
            // In the car the shoulders belong to the seat. Looking in a mirror
            // or leaning out of the window should not rotate the elbows.
            var basis=cab?cab:eye;
            Vector3 shoulder=cab?cab.TransformPoint(driver+V(.181f*side,-.251f,-.073f)):
                eye.TransformPoint(V(.184f*side,-.246f,-.094f));
            Vector3 axis=wrist-shoulder;
            float d=Max(.0001f,axis.magnitude);
            axis/=d;
            Vector3 away=basis.right*side;
            Vector3 down=-basis.up;
            Vector3 cue=Vector3.ProjectOnPlane(pole-shoulder+away*.061f,axis);
            if(cue.sqrMagnitude<.001f)cue=Vector3.ProjectOnPlane(down+away*.377f,axis);
            Vector3 tangent=cue.normalized;
            float span=Clamp(d,.108f,humerus+radius-.028f);
            float along=(span*span+radius*radius-humerus*humerus)/(2f*span);
            float reach=Sqrt(Max(.0001f,radius*radius-along*along));
            var forearm=(axis*along-tangent*reach).normalized;
            // When leaning over a distant fastening, bring the virtual shoulder
            // forward, keeping the forearm its measured length.
            float extension=cab?0:Mix(.535f,.95f,d);
            var pull=(basis.forward*.649f-down*.618f-away*.449f).normalized;
            forearm=Vector3.Slerp(forearm,pull,extension).normalized;
            var elbow=wrist-forearm*radius;
            var up=Vector3.ProjectOnPlane(gripRotation*Vector3.up,forearm);
            if(up.sqrMagnitude<.034f)up=Vector3.ProjectOnPlane(basis.up,forearm);
            if(up.sqrMagnitude<.034f)up=Vector3.ProjectOnPlane(basis.right,forearm);
            var lower=Quaternion.LookRotation(forearm,up);
            cuff.SetPositionAndRotation(wrist,lower);
            sleeve.SetPositionAndRotation(wrist-forearm*.047f,lower);
            Vector3 upperAxis=elbow-shoulder;
            var end=eye.InverseTransformPoint(elbow);
            float outOfFrame=Max(.121f,end.y+Max(.08f,end.z)*.773f+.105f);
            var extended=(eye.up+.359f*eye.forward-away*.237f).normalized;
            upperAxis=Vector3.Lerp(upperAxis,extended*Max(.299f,outOfFrame),extension);
            if(upperAxis.sqrMagnitude<.001f)upperAxis=eye.up*.29f;
            Vector3 refUp=Vector3.ProjectOnPlane(up,upperAxis);
            if(refUp.sqrMagnitude<.004f)refUp=Vector3.ProjectOnPlane(eye.forward,upperAxis);
            if(refUp.sqrMagnitude<.004f)refUp=Vector3.ProjectOnPlane(eye.right,upperAxis);
            upper.SetPositionAndRotation(elbow,Quaternion.LookRotation(upperAxis,refUp));
            float spread=1+.137f*Mix(.47f,.93f,upperAxis.magnitude);
            upper.localScale=V(spread,spread,Clamp(upperAxis.magnitude/.351f,.84f,3.55f));
        }
        public void Hide(){if(root.gameObject.activeSelf)root.gameObject.SetActive(false);}
    }
    Glove leftGlove,rightGlove;
    bool handsVisible=true;
    Glove ReadGlove(string key,int side){
        var g=new Glove{side=side,eye=cam.transform,root=Root(key,world,default)};
        using var rd=new BinaryReader(new MemoryStream(Resources.Load<TextAsset>("Rigs/"+key).bytes));
        if(rd.ReadInt32()!=0x31474952)throw new InvalidDataException(key);
        int count=rd.ReadByte();
        g.bones=new Transform[count];var bind=new Matrix4x4[count];
        for(int j=0;j<count;j++){
            string name=rd.ReadString();int parent=rd.ReadSByte();
            var p=V(rd.ReadSingle(),rd.ReadSingle(),rd.ReadSingle());
            var t=Root(name,parent<0?g.root:g.bones[parent],default);
            t.position=g.root.TransformPoint(p);g.bones[j]=t;
            bind[j]=t.worldToLocalMatrix*g.root.localToWorldMatrix;
        }
        var model=art.library[key];
        var w=new BoneWeight[rd.ReadInt32()];
        if(w.Length!=model.vertexCount)throw new InvalidDataException("Missing weights "+key);
        for(int j=0;j<w.Length;j++){
            var a=rd.ReadByte();var b=rd.ReadByte();var amount=rd.ReadSingle();
            if(a>=count||b>=count||!(amount>=0&&amount<=1))throw new InvalidDataException(key+" bad weight "+j);
            if(amount>=.5f)w[j]=new BoneWeight{boneIndex0=a,boneIndex1=b,weight0=amount,weight1=1-amount};
            else w[j]=new BoneWeight{boneIndex0=b,boneIndex1=a,weight0=1-amount,weight1=amount};
        }
        model.bindposes=bind;model.boneWeights=w;
        var sk=g.root.gameObject.AddComponent<SkinnedMeshRenderer>();
        sk.sharedMesh=model;sk.sharedMaterial=art.solid;
        sk.bones=g.bones;sk.rootBone=g.bones[0];sk.quality=SkinQuality.Bone2;
        sk.localBounds=new Bounds(V(0,-.036f,.062f),V(.36f,.31f,.392f));
        sk.updateWhenOffscreen=true;
        sk.shadowCastingMode=ShadowCastingMode.Off;
        g.sleeve=art.Model("Sleeve",g.root,default);
        g.upper=art.Model("Ylahiha",g.root,default);
        g.upper.GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
        g.cuff=Root("Lower sleeve",g.root,default);
        // One elastic mesh bridges the rotating cuff and the wrist. Each end
        // follows the surface to which it is actually stitched.
        var collar=art.library["Cuff"];
        if(collar.bindposeCount==0){
            var weight=new BoneWeight[collar.vertexCount];
            var pos=collar.vertices;
            for(int i=0;i<pos.Length;i++){
                float f=SmoothStep(0,1,InverseLerp(-.026f,.003f,pos[i].z));
                weight[i]=f>=.5f?
                    new BoneWeight{boneIndex0=0,weight0=f,boneIndex1=1,weight1=1-f}:
                    new BoneWeight{boneIndex0=1,weight0=1-f,boneIndex1=0,weight1=f};
            }
            collar.bindposes=new[]{Matrix4x4.identity,Matrix4x4.identity};collar.boneWeights=weight;
        }
        var rib=Root("Fisherman's rib",g.root,default).gameObject.AddComponent<SkinnedMeshRenderer>();
        rib.sharedMesh=collar;rib.sharedMaterial=art.solid;
        rib.bones=new[]{g.root,g.cuff};rib.rootBone=g.root;rib.quality=SkinQuality.Bone2;
        rib.localBounds=new Bounds(Vector3.zero,Vector3.one*.28f);
        rib.updateWhenOffscreen=true;rib.shadowCastingMode=ShadowCastingMode.Off;
        g.sleeve.GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
        SetLayer(g.root,Interact);
        g.Hide();return g;
    }
    void FitGloves(){
        leftGlove=ReadGlove("GloveL",-1);rightGlove=ReadGlove("GloveR",1);
        FitDriver();
    }
    // The two hands share the steering column angle with the spokes. For
    // small corrections the grips stay fixed on the rim. At larger angles
    // one hand takes the load as the opposite palm slides up to take over.
    float columnDegrees,columnRate;
    void SpinColumn(float roadAngle){
        var desired=roadAngle*6.38f;
        var old=columnDegrees;
        float delta=Abs(desired-old);
        float rate=Abs(desired)<Abs(old)?622:464;
        columnDegrees=delta<.22f?desired:MoveTowards(old,desired,Min(dt*rate,delta*(1-Exp(-dt*29))));
        columnRate=Lerp(columnRate,(columnDegrees-old)/Max(.001f,dt),1-Exp(-dt*31));
        steering.localRotation=Q(16,0,-columnDegrees);
    }
    float RimPosition(int s,out float sliding){
        float x=Abs(columnDegrees);
        int sense=columnDegrees>=0?1:-1;
        bool pull=s==sense;
        float start=s>0?64:59;
        sliding=0;
        if(x<19)return s*start+columnDegrees;
        float a,b,t;
        if(x<61){
            if(pull)return s*(start+x);
            a=start-19;b=109;t=(x-19)/42;
        }else{
            float cycle=(x-61)/72;
            t=Repeat(cycle,1);
            bool returning=(FloorToInt(cycle)&1)==0;
            float high=pull?start+61:109;
            a=returning?high:high-72;
            b=returning?high-72:high;
        }
        float ramp=Sin(t*PI);
        if(s*(b-a)*columnRate<0)sliding=Mix(29,377,Abs(columnRate))*ramp;
        float phase=Lerp(t,SmoothStep(0,1,t),.519f);
        return s*Lerp(a,b,phase);
    }
    float releaseGrip,touchClock;
    Control touching;
    void ControlPose(){
        if(driving&&(Down(Key.Space)||Clicked(Control.Brake))){touching=Control.Brake;touchClock=.57f;}
        else if(driving&&(Down(Key.I)||Clicked(Control.Ignition)||starting)){touching=Control.Ignition;touchClock=.45f;}
        else if(driving&&(Clicked(Control.Wipers)||Down(Key.Y))){touching=Control.Wipers;touchClock=.43f;}
        else if(driving&&(Clicked(Control.Light)||Down(Key.L))){touching=Control.Light;touchClock=.43f;}
        else if(driving&&Clicked(Control.Radio)){touching=Control.Radio;touchClock=.52f;}
        touchClock=Max(0,touchClock-dt);
        float lowering=InverseLerp(13,28,pitch)*InverseLerp(0,13,yaw);
        float release=touchClock>.13f||shiftTime>.184f?1:lowering;
        releaseGrip=MoveTowards(releaseGrip,release,dt*5.7f);
    }
    void SteerGrip(Glove g){
        int s=g.side;
        float degrees=RimPosition(s,out float sliding);
        var around=Q(16,0,-degrees);
        var anchor=steering.localPosition+around*V(0,.181f+sliding*.009f,-sliding*.014f);
        float low=Mix(73,126,Abs(degrees));
        var elbow=V(-.364f+s*(.214f+low*.068f),.635f-low*.037f,-.312f);
        var fingerAngle=car.rotation*around*Q(-43+low*20-sliding*8,0,0);
        float curl=.961f-sliding*.375f;
        if(s>0&&releaseGrip>0){
            bool pressing=touchClock>0;
            var target=pressing?touching:shiftTime>0?Control.Gear:Control.None;
            var aim=target switch{
                Control.Ignition=>V(-.181f,.736f,.258f),Control.Light=>V(-.084f,.799f,.316f),
                Control.Wipers=>V(-.012f,.799f,.322f),Control.Radio=>V(.112f,.709f,.324f),
                Control.Brake=>parking.localPosition+parking.localRotation*V(0,.057f,.246f),
                Control.Gear=>shift.localPosition+shift.localRotation*V(0,.176f,-.021f),
                _=>V(-.199f,.535f,-.037f)
            };
            var rot=target==Control.Ignition?Q(-17,-6,-48+keyTwist*.47f):
                target==Control.Gear?Q(9,12,-47):target==Control.None?Q(26,-13,-18):
                target==Control.Brake?Q(7,16,-32):Q(-12,11,-31);
            float f=SmoothStep(0,1,releaseGrip);
            anchor=Vector3.Lerp(anchor,aim,f)+V(.054f,0,-.042f)*Sin(f*PI);
            elbow+=V(.026f,-.02f,0)*f;
            fingerAngle=Quaternion.Slerp(fingerAngle,car.rotation*rot,f);
            curl=Lerp(curl,target==Control.None?.24f:target==Control.Ignition?.54f:target==Control.Gear?.67f:.62f,f);
        }
        ReachHandle(g,ref anchor,ref elbow,ref fingerAngle,ref curl);
        g.Grip(car.TransformPoint(anchor),fingerAngle,curl,car.TransformPoint(elbow),dt,s<0||releaseGrip==0,false,car);
    }
    void CarryGrip(Glove g,Part moving=null,Transform prop=null){
        int s=g.side;
        var p=moving??hand;
        var eye=cam.transform;
        var elbow=eye.TransformPoint(V(.293f*s,-.46f,-.128f));
        var obj=prop?prop:p.model;
        Vector3 anchor;
        Quaternion rot;
        float strength=.46f;
        if(p.fluid&&jugTilt>.001f){
            float angle=Mix(.188f,.967f,jugTilt);
            elbow+=eye.right*(s*.256f*angle);
            if(p==petrol||p==coolant){
                bool fuelJug=p==petrol;
                if(s<0){
                    if(angle<.452f||!fuelJug){g.Hide();return;}
                    anchor=obj.TransformPoint(V(.023f,.451f,-.033f));
                    rot=eye.rotation*Q(14,-15,84);strength=.851f;
                    elbow=eye.TransformPoint(V(-.712f,-.193f,.11f));
                }else{
                    var take=fuelJug?V(.034f,.452f,0):V(.055f,.308f,0);
                    var lower=fuelJug?V(.018f,.002f,-.039f):V(.046f,.01f,-.022f);
                    anchor=obj.TransformPoint(Vector3.Lerp(take,lower,angle));
                    rot=Quaternion.Slerp(eye.rotation*Q(19,-11,-9),eye.rotation*Q(-16,-20,-109),angle);
                    strength=Lerp(.855f,.391f,angle);
                }
            }else{
                if(s<0){g.Hide();return;}
                var take=p.center+V(p.collider.size.x*.445f,.03f,-.008f);
                anchor=obj.TransformPoint(Vector3.Lerp(take,V(.043f,.032f,-.028f),angle));
                rot=Quaternion.Slerp(obj.rotation*Q(-12,-19,-95),eye.rotation*Q(-17,-14,-98),angle);
                strength=.42f;
            }
        }else if(p.span){
            anchor=obj.TransformPoint(p.center+V(.024f,-Min(.07f,p.collider.size.y*.362f),s*.205f));
            rot=eye.rotation*Q(-13,-s*14,-s*124);strength=.561f;
        }else if(p==lemonade){
            anchor=obj.TransformPoint(V(s*.143f,.086f,-.054f));
            rot=eye.rotation*Q(-22,s*-8,-s*117);
            strength=.51f;
        }else if(p.Rim||p==rad){
            var mid=obj.TransformPoint(p.center);
            Vector3 spanAxis=p.Rim?-obj.forward:obj.right;
            // Keep both palms in contact with the actual side walls, including
            // the depth difference made by the tilt of a carried radiator.
            var front=p.Rim?obj.right:obj.forward;
            if(Vector3.Dot(spanAxis,eye.right)<0){spanAxis=-spanAxis;front=-front;}
            anchor=mid+spanAxis*(s*(p.Rim?.282f:.436f))+obj.up*(p.Rim?.014f:-.042f)+front*(p.Rim?.005f:.028f);
            rot=Quaternion.LookRotation(front,spanAxis*s)*Q(-8,0,s*-5);
            strength=p.Rim?.307f:.52f;
        }else if(p==belt){
            if(s<0){g.Hide();return;}
            anchor=obj.TransformPoint(V(.273f,.149f,0));
            rot=obj.rotation*Q(13,14,-19);
            strength=1;
        }else if(p==petrol||p==coolant){
            if(s<0){g.Hide();return;}
            anchor=obj.TransformPoint(p==petrol?V(.034f,.452f,0):V(.055f,.308f,0));
            rot=Quaternion.Slerp(eye.rotation*Q(19,-11,-9),obj.rotation*Q(-8,4,5),jugTilt);
            strength=.855f;
        }else if(p.plug){
            if(s<0){g.Hide();return;}
            anchor=obj.TransformPoint(V(0,.0295f,0));
            rot=obj.rotation*Q(0,0,-90);
            strength=.28f;
        }else{
            bool two=p==battery||p==filter||p==distributor;
            if(!two&&s<0){g.Hide();return;}
            float w=p==distributor?.071f:p.collider.size.x*.445f;
            float h=p==oil?.03f:-p.collider.size.y*.294f;
            anchor=obj.TransformPoint(p.center+V(w*s,h,p==distributor?-.086f:-.008f));
            rot=obj.rotation*Q(-12,-s*19,-s*(p==oil?95:136));
            strength=p==oil?.44f:.4f;
        }
        // Let go as a part travels beyond the natural reach of the hands.
        var offset=anchor-eye.position;
        float depth=eye.InverseTransformPoint(obj.TransformPoint(p.center)).z;
        float retract=Mix(.84f,1.38f,depth);
        if(retract>0){
            anchor=eye.position+Vector3.Lerp(offset,Vector3.ClampMagnitude(offset,.72f),retract)+eye.TransformVector(V(s*.069f,-.46f,-.06f))*retract;
            rot=Quaternion.Slerp(rot,eye.rotation*Q(0,-s*14,-s*58),retract);
            strength=Lerp(strength,.14f,retract);
        }
        g.Grip(anchor,rot,strength,elbow,dt,true,p.plug);
    }
    void HandFrame(){
        if(Down(Key.K)){handsVisible=!handsVisible;StoreOptions();}
        DriverPose();
        if(shiftingPart!=null)ReachHands();
        else if(Tossing)TossGlove();
        else if(raisedFood)SnackGrip();
        else if(rangefinder)FilmHands();
        else if(shoppingHands)BasketHands();
        else if(handsVisible&&airTask!=0)TyreHands();
        else if(handsVisible&&boating){RowHands(leftGlove);RowHands(rightGlove);}
        else if(handsVisible&&onTractor){FarmerGlove(leftGlove);FarmerGlove(rightGlove);}
        else if(handsVisible&&ropeHeld)HookHand();
        else if(handsVisible&&serviceMode){JetHands();}
        else if(handsVisible&&driving){
            ControlPose();
            SteerGrip(leftGlove);SteerGrip(rightGlove);
        }else if(handsVisible&&Fishing){RodHands();
        }else if(handsVisible&&afloat&&hand==null&&!spanner){
            SwimHand(leftGlove);SwimHand(rightGlove);
        }else if(handsVisible&&hand!=null){
            CarryGrip(leftGlove);CarryGrip(rightGlove);
        }else if(handsVisible&&bodyTool>=0){ToolHand();
        }else if(handsVisible&&spanner){
            var spot=ratchet.TransformPoint(V(0,0,-.093f));
            var shaft=ratchet.forward;
            var view=cam.transform;
            var approach=view.forward+view.up*.138f-view.right*.22f;
            var pointing=Vector3.ProjectOnPlane(approach,shaft).normalized;
            if(pointing.sqrMagnitude<.0001f)pointing=Vector3.ProjectOnPlane(view.up,shaft).normalized;
            var normal=Vector3.Cross(pointing,-shaft);
            var rot=pointing.sqrMagnitude>.0001f?Quaternion.LookRotation(pointing,normal):cam.transform.rotation;
            var elbow=cam.transform.TransformPoint(V(.349f,-.479f,-.072f));
            rightGlove.Grip(spot,rot,.975f,elbow,dt,true);
            leftGlove.Hide();
        }else{
            leftGlove.Hide();rightGlove.Hide();
        }
    }
}
}
