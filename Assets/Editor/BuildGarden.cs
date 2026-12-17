using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class BuildGarden {
    const string scene="Assets/Garden.unity";
    static T Ensure<T>(string path,Func<T> make) where T:UnityEngine.Object {
        T asset=AssetDatabase.LoadAssetAtPath<T>(path);
        if(!asset){asset=make();AssetDatabase.CreateAsset(asset,path);}
        return asset;
    }
    [MenuItem("Radish/Prepare")]
    public static void Prepare(){
        foreach(var guid in AssetDatabase.FindAssets("t:Texture2D",new[]{"Assets/Resources/Art"})){
            var imp=(TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid));
            if(imp.npotScale==TextureImporterNPOTScale.None&&!imp.mipmapEnabled&&imp.textureCompression==TextureImporterCompression.Uncompressed)continue;
            imp.mipmapEnabled=false;imp.npotScale=TextureImporterNPOTScale.None;imp.textureCompression=TextureImporterCompression.Uncompressed;
            imp.wrapMode=TextureWrapMode.Clamp;imp.alphaIsTransparency=true;imp.SaveAndReimport();
        }
        var renderer=Ensure("Assets/Renderer.asset",ScriptableObject.CreateInstance<Renderer2DData>);
        var pipeline=Ensure("Assets/GardenURP.asset",()=>UniversalRenderPipelineAsset.Create(renderer));
        pipeline.supportsHDR=false;pipeline.msaaSampleCount=1;
        GraphicsSettings.defaultRenderPipeline=pipeline;
        QualitySettings.renderPipeline=pipeline;
        Ensure("Assets/Resources/Ink.mat",()=>new Material(Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default")));
        Ensure("Assets/Resources/Book.asset",ScriptableObject.CreateInstance<Almanac>);
        var growth=Ensure("Assets/Resources/Growth.asset",ScriptableObject.CreateInstance<GrowthBook>);
        EditorUtility.SetDirty(growth);
        var sprout=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Sprout.prefab");
        if(!sprout){
            var go=new GameObject("Sprout",typeof(SpriteRenderer),typeof(Animator));
            go.GetComponent<SpriteRenderer>().sharedMaterial=Resources.Load<Material>("Ink");
            var clip=new AnimationClip{name="Breathe"};
            clip.SetCurve("",typeof(Transform),"localScale.y",AnimationCurve.EaseInOut(0,1,.75f,1.034f));
            var curve=new AnimationCurve(new Keyframe(0,1),new Keyframe(.75f,1.034f),new Keyframe(1.5f,1));
            clip.SetCurve("",typeof(Transform),"localScale.y",curve);
            var settings=AnimationUtility.GetAnimationClipSettings(clip);settings.loopTime=true;AnimationUtility.SetAnimationClipSettings(clip,settings);
            AssetDatabase.CreateAsset(clip,"Assets/Breathe.anim");
            go.GetComponent<Animator>().runtimeAnimatorController=AnimatorController.CreateAnimatorControllerAtPathWithClip("Assets/Sprout.controller",clip);
            PrefabUtility.SaveAsPrefabAsset(go,"Assets/Resources/Sprout.prefab");UnityEngine.Object.DestroyImmediate(go);
        }
        if(!AssetDatabase.LoadAssetAtPath<SceneAsset>(scene)){
            var sc=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var cam=new GameObject("Garden Camera",typeof(Camera),typeof(AudioListener));
            cam.tag="MainCamera";cam.transform.position=new Vector3(0,0,-10);
            cam.GetComponent<Camera>().orthographic=true;
            new GameObject("Radish",typeof(GardenGame));
            EditorSceneManager.SaveScene(sc,scene);
        }
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(scene,true)};
        PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth=1600;PlayerSettings.defaultScreenHeight=900;
        PlayerSettings.resizableWindow=true;PlayerSettings.runInBackground=true;
        PlayerSettings.defaultInterfaceOrientation=UIOrientation.LandscapeLeft;
        PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android,"garden.sprout.radish");
        AssetDatabase.SaveAssets();
        Debug.Log("GARDEN READY");
    }
    public static void Forest()=>Build("Forest");
    public static void Measure()=>Build("Measure");
    public static void Windows()=>Build("Windows");
    [MenuItem("Radish/Build Android APK")]
    public static void Android(){
        if(EditorUserBuildSettings.activeBuildTarget!=BuildTarget.Android)
            throw new InvalidOperationException("Switch the active target to Android first or pass -buildTarget Android.");
        Prepare();
        var android=UnityEditor.Build.NamedBuildTarget.Android;
        PlayerSettings.SetScriptingBackend(android,ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion=AndroidSdkVersions.AndroidApiLevel26;
        PlayerSettings.Android.targetSdkVersion=AndroidSdkVersions.AndroidApiLevel36;
        PlayerSettings.Android.compileSdkVersion=AndroidSdkVersions.AndroidApiLevel36;
        PlayerSettings.defaultInterfaceOrientation=UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToPortrait=PlayerSettings.allowedAutorotateToPortraitUpsideDown=false;
        PlayerSettings.allowedAutorotateToLandscapeLeft=PlayerSettings.allowedAutorotateToLandscapeRight=true;
        EditorUserBuildSettings.buildAppBundle=false;
        PlayerSettings.Android.buildApkPerCpuArchitecture=false;
        const string apk="Builds/Android/Radish.apk";
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
            scenes=new[]{scene},target=BuildTarget.Android,locationPathName=apk,options=BuildOptions.None});
        Debug.Log("ANDROID BUILD "+report.summary.result+" "+report.summary.totalSize);
        if(report.summary.result!=BuildResult.Succeeded)throw new Exception("Android build failed");
    }
    static void Build(string folder){
        Prepare();
        var b=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{scene},target=BuildTarget.StandaloneWindows64,
            locationPathName="Builds/"+folder+"/Radish.exe",options=folder=="Measure"?BuildOptions.Development:BuildOptions.None});
        Debug.Log("GARDEN BUILD "+b.summary.result+" "+b.summary.totalSize);
        if(b.summary.result!=BuildResult.Succeeded)throw new Exception("Build failed");
    }
}
