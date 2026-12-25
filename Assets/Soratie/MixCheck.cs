using System.IO;
using System.Text;
using System.Threading;
using UnityEngine;

namespace Soratie {
    // Installed only by the local review harness, on our own camera AudioListener.
    // No capture of desktop audio, other applications or microphone.
    public sealed class MixCheck : MonoBehaviour {
        float[] samples;
        volatile int cursor;
        int rate;
        public void Begin(){
            rate=AudioSettings.outputSampleRate;
            cursor=0;
            Interlocked.Exchange(ref samples,new float[rate*32]);
        }
        void OnAudioFilterRead(float[] data,int channels){
            var x=Volatile.Read(ref samples);
            if(x==null)return;
            int at=cursor;
            for(int i=0;i<data.Length&&at<x.Length;i+=channels){
                float value=data[i];
                if(channels>=2)value=(value+data[i+1])*.5f;
                x[at++]=value;
            }
            cursor=at;
        }
        public void Finish(string path){
            var x=Interlocked.Exchange(ref samples,null);
            int n=cursor;
            if(x==null||n==0)return;
            using var w=new BinaryWriter(File.Create(path));
            void Id(string value){w.Write(Encoding.ASCII.GetBytes(value));}
            Id("RIFF");w.Write(36+n*2);Id("WAVE");Id("fmt ");w.Write(16);w.Write((short)1);w.Write((short)1);
            w.Write(rate);w.Write(rate*2);w.Write((short)2);w.Write((short)16);Id("data");w.Write(n*2);
            float peak=0;
            for(int i=0;i<n;i++){
                peak=Mathf.Max(peak,Mathf.Abs(x[i]));
                w.Write((short)(Mathf.Clamp(x[i],-1,1)*32767));
            }
            Debug.Log("Mix review "+n+" samples at "+rate+", peak "+peak);
        }
    }
}
