using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Profiling;
using Unity.Profiling;
using V=UnityEngine.Vector2;

public partial class GardenGame {
    bool testing,bench;
    string output;
    int step,pass;
    float clock,period;
    long peak,alloc,previousBytes,threadBytes;
    ProfilerRecorder gc;
    readonly List<float> frames=new List<float>(60000);
    void SetupDiagnostics(){
        bench=Flag("-loadTest");
        testing=bench||Flag("-tour")||Flag("-playDemo")||Flag("-resumeDemo")||Flag("-journeyTest")||Flag("-manualQA");
        if(!testing)return;
        output=Path.GetFullPath(Path.Combine(Application.dataPath,"../../..","Docs","QA"));
        Directory.CreateDirectory(output);
        if(bench)gc=ProfilerRecorder.StartNew(ProfilerCategory.Memory,"GC Allocated In Frame");
        Debug.Log("QA DEVICE "+SystemInfo.graphicsDeviceName+" / "+SystemInfo.processorType+" / "+Screen.width+"x"+Screen.height+" "+output);
    }
    void Shot(string id){
        ScreenCapture.CaptureScreenshot(Path.Combine(output,id+".png"));
        Debug.Log("Capture "+id);
    }
    void Measure(){
        long current=GC.GetAllocatedBytesForCurrentThread();
        long diff=current-previousBytes;previousBytes=current;
        if(clock<6)return;
        threadBytes+=diff;
        float dt=Time.unscaledDeltaTime;
        period+=dt;frames.Add(dt*1000);
        if(gc.Valid)alloc+=gc.LastValue;
        if(frames.Count%60==0)peak=Math.Max(peak,Profiler.GetTotalAllocatedMemoryLong());
        if(period<60)return;
        frames.Sort();
        string row=$"Trial {++pass}, {Screen.width}x{Screen.height}, {frames.Count/period:F2} FPS, median {frames[frames.Count/2]:F2} ms, p95 {frames[(int)(frames.Count*.95f)]:F2} ms, peak Unity {peak/1048576f:F1} MiB, GC {(gc.Valid?alloc/frames.Count:-1)} B/frame";
        row+=threadBytes>0?$", main-thread managed allocation {threadBytes/frames.Count} B/frame":", thread counter unavailable";
        Debug.Log(row);File.AppendAllText(Path.Combine(output,"load.txt"),row+Environment.NewLine);
        period=0;peak=alloc=threadBytes=0;frames.Clear();
        if(pass==3){gc.Dispose();Application.Quit();}
    }
    void Diagnostics(){
        clock+=Time.unscaledDeltaTime;
        if(bench){Measure();return;}
        if(Flag("-journeyTest")){TourJourney();return;}
        if(!Flag("-tour"))return;
        if(clock<3.5f+step*.85f)return;
        switch(step++){
            case 0:Shot("Title");break;
            case 1:Begin(false);break;
            case 2:Shot("Forest");break;
            case 3:Interact();Shot("Talk");break;
            case 4:Respond();g.pos=new V(-7,0);snap=true;break;
            case 5:g.Use(1,V.zero);Shot("Whirl");break;
            case 6:page=Page.Bag;Shot("Bag");break;
            case 7:page=Page.Map;Shot("Map");break;
            case 8:page=Page.Play;touch=true;g.pos=new V(1,0);snap=true;Shot("Touch");break;
            case 9:touch=false;g.safe=0;g.Hurt(1000);Shot("Retry");break;
            case 10:Action(15);s.stage[1]=2;Go(1);g.pos=new V(7,1);snap=true;break;
            case 11:Shot("Boss");break;
            case 12:page=Page.Friends;Shot("Album");break;
            case 13:Action(400);Go(0);Shot("Village");break;
            case 14:Save();Application.Quit();break;
        }
    }
    partial void TourJourney();
}
