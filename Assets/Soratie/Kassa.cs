using UnityEngine;
using static UnityEngine.Mathf;
using static Soratie.Art;
namespace Soratie{
public partial class Game{
    Material tillDisplay;
    int paidSum,displayState=-123;
    float tillGlow,tooShort;
    void RegisterDisplay(){
        Transform face=Root("KASSA 1",market,V(3.053f,1.292f,2.311f));
        var mesh=new Mesh{name="Vacuum fluorescent display"};
        const float w=.156f,h=.039f;
        mesh.vertices=new[]{V(w,-h,0),V(w,h,0),V(-w,-h,0),V(-w,h,0)};
        mesh.uv=new[]{Vector2.zero,Vector2.up,Vector2.right,Vector2.one};
        mesh.triangles=new[]{0,1,2,2,1,3};
        wrapperMeshes.Add(mesh);
        tillDisplay=new Material(Resources.Load<Shader>("Kassa"));
        Draw(face,mesh,tillDisplay,false);
        UpdateDisplay();
    }
    void UpdateDisplay(){
        tillGlow=Max(0,tillGlow-dt);
        tooShort=Max(0,tooShort-dt);
        bool error=tooShort>0&&bill>cash;
        int value=bill>0?bill:tillGlow>0?paidSum:0;
        bool off=!trading||error&&Repeat(tooShort,.476f)<.123f;
        int token=(off?10000:0)+(error?1000:0)+value;
        if(displayState==token)return;
        tillDisplay.SetFloat("_Flash",error?1:0);
        tillDisplay.SetFloat("_Sum",value);
        tillDisplay.SetFloat("_Active",off?0:1);
        displayState=token;
    }
    void ChangeTill(int value){
        tooShort=0;
        paidSum=value;tillGlow=6.1f;
        Cue("checkout",.332f);
    }
}
}
