
using System;using System.IO;using System.Linq;using System.Collections.Generic;using UnityEngine;using UnityEditor;using UnityEditor.Animations;using UnityEditor.SceneManagement;using UnityEngine.SceneManagement;using OnlyUpPrototype;
namespace GirlsFall.Ledge.Editor {
public static class LedgeSetup {
 public const string Root="Assets/GirlsFall/LedgeClimb";public const string ScenePath=Root+"/Scenes/LedgeClimb_Test.unity";public const string ControllerPath=Root+"/Controllers/CandyMotion_Ledge.controller";
 static GameObject rig;static Transform[] bones;static Dictionary<string,Transform> names;static Vector3[] bindP;static Quaternion[] bindR;
 static void IK(string upper,string lower,string end,Vector3 target,Vector3 pole){var a=names[upper];var b=names[lower];var c=names[end];var start=a.position;float l1=(b.position-start).magnitude,l2=(c.position-b.position).magnitude;var delta=target-start;float d=Mathf.Clamp(delta.magnitude,Mathf.Abs(l1-l2)+.001f,l1+l2-.002f);var f=delta.normalized;var bend=Vector3.ProjectOnPlane(pole-start,f).normalized;float x=(l1*l1-l2*l2+d*d)/(2*d);var elbow=start+f*x+bend*Mathf.Sqrt(Mathf.Max(0,l1*l1-x*x));a.rotation=Quaternion.FromToRotation(b.position-start,elbow-start)*a.rotation;b.rotation=Quaternion.FromToRotation(c.position-b.position,target-b.position)*b.rotation;}
 static void Pose(int phase,float t){
  for(int i=0;i<bones.Length;i++){bones[i].localPosition=bindP[i];bones[i].localRotation=bindR[i];}
  float drop=phase==0?.12f:phase==1?.12f+.16f*Mathf.Sin(t*Mathf.PI):.12f*(1-t);names["Hips"].position-=Vector3.up*drop;
  names["Spine"].rotation=Quaternion.Euler(phase==2?12*(1-t):14,0,0)*names["Spine"].rotation;
  float hand=phase==0?1.45f:phase==1?Mathf.Lerp(1.45f,.95f,t):Mathf.Lerp(.95f,1.05f,t);float spread=phase==2?Mathf.Lerp(.18f,.32f,t):.18f;
  IK("LeftArm","LeftForeArm","LeftHand",new Vector3(-spread,hand,.32f),new Vector3(-.65f,1.15f,-.25f));IK("RightArm","RightForeArm","RightHand",new Vector3(spread,hand,.32f),new Vector3(.65f,1.15f,-.25f));
  float feet=phase==0?.18f:phase==1?.18f+.15f*Mathf.Sin(Mathf.PI*t):Mathf.Lerp(.18f,.08f,t);
  IK("LeftUpLeg","LeftLeg","LeftFoot",new Vector3(-.12f,feet,-.10f),new Vector3(-.12f,.6f,.6f));IK("RightUpLeg","RightLeg","RightFoot",new Vector3(.12f,feet,-.10f),new Vector3(.12f,.6f,.6f));
 }
 static AnimationClip Clip(int phase,string name,float duration){
  var clip=new AnimationClip{name=name,frameRate=60};var curves=new Dictionary<Transform,AnimationCurve[]>();foreach(var b in bones.Where(b=>b!=rig.transform))curves[b]=Enumerable.Range(0,7).Select(i=>new AnimationCurve()).ToArray();
  int frames=Mathf.CeilToInt(duration*60);var previous=new Dictionary<Transform,Quaternion>();
  for(int f=0;f<=frames;f++){float t=f/(float)frames;Pose(phase,t);foreach(var pair in curves){var b=pair.Key;var p=b.localPosition;var q=b.localRotation;Quaternion prior;if(previous.TryGetValue(b,out prior)&&Quaternion.Dot(prior,q)<0)q=new Quaternion(-q.x,-q.y,-q.z,-q.w);previous[b]=q;float[] v={p.x,p.y,p.z,q.x,q.y,q.z,q.w};for(int k=0;k<7;k++)pair.Value[k].AddKey(t*duration,v[k]);}}
  string[] props={"m_LocalPosition.x","m_LocalPosition.y","m_LocalPosition.z","m_LocalRotation.x","m_LocalRotation.y","m_LocalRotation.z","m_LocalRotation.w"};
  foreach(var pair in curves)for(int k=0;k<7;k++)AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve(AnimationUtility.CalculateTransformPath(pair.Key,rig.transform),typeof(Transform),props[k]),pair.Value[k]);
  clip.EnsureQuaternionContinuity();var settings=AnimationUtility.GetAnimationClipSettings(clip);settings.loopTime=false;AnimationUtility.SetAnimationClipSettings(clip,settings);AssetDatabase.CreateAsset(clip,Root+"/Clips/"+name+".anim");return clip;
 }
 public static void AddPlayer(GameObject g){var legacy=g.GetComponent<CharacterMovement>();if(legacy)legacy.enabled=false;var a=g.GetComponent<Animator>();a.runtimeAnimatorController=AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);a.applyRootMotion=false;EditorUtility.SetDirty(a);PrefabUtility.RecordPrefabInstancePropertyModifications(a);if(!g.GetComponent<LedgeClimbController>())g.AddComponent<LedgeClimbController>();if(!g.GetComponent<LedgeClimbPose>())g.AddComponent<LedgeClimbPose>();}
 static Material Mat(string name,Color c){var m=new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/GirlsFall/Areas/CandyKingdom/Materials/Cream.mat"));m.color=c;AssetDatabase.CreateAsset(m,Root+"/Materials/"+name+".mat");return m;}
 static GameObject Box(string name,Vector3 center,Vector3 scale,Material m){var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=name;g.transform.position=center;g.transform.localScale=scale;g.GetComponent<Renderer>().sharedMaterial=m;return g;}
 [MenuItem("Tools/Girls Fall/Ledge Climb/1 - Create Test Scene And Motions")]
 public static void Build(){
  if(EditorApplication.isPlayingOrWillChangePlaymode||SceneManager.GetActiveScene().isDirty)throw new Exception("Stop Play and save current scene first");
  if(File.Exists(ControllerPath))throw new Exception("Ledge assets already exist; refusing overwrite");
  foreach(var d in new[]{"Clips","Controllers","Scenes","Materials"})Directory.CreateDirectory(Root+"/"+d);AssetDatabase.Refresh();
  rig=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Characters/model_chara.fbx"));rig.hideFlags=HideFlags.HideAndDontSave;rig.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);bones=rig.GetComponentsInChildren<Transform>();bindP=bones.Select(b=>b.localPosition).ToArray();bindR=bones.Select(b=>b.localRotation).ToArray();names=bones.ToDictionary(b=>b.name);
  AnimationClip grab,climb,finish;try{grab=Clip(0,"LedgeGrab",.117f);climb=Clip(1,"LedgeClimb",.351f);finish=Clip(2,"ClimbFinish",.182f);}finally{UnityEngine.Object.DestroyImmediate(rig);}
  AssetDatabase.CopyAsset("Assets/CandyKingdom/Motion/Controllers/CandyMotion_Test.controller",ControllerPath);var ctrl=AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
  var sm=new AnimatorStateMachine{name="Ledge Traversal"};AssetDatabase.AddObjectToAsset(sm,ctrl);foreach(var item in new[]{new{n="Ledge Grab",c=grab},new{n="Ledge Climb",c=climb},new{n="Climb Finish",c=finish}}){var st=sm.AddState(item.n);st.motion=item.c;st.speed=0;st.writeDefaultValues=true;}
  ctrl.AddLayer(new AnimatorControllerLayer{name="Ledge Traversal",defaultWeight=0,blendingMode=AnimatorLayerBlendingMode.Override,stateMachine=sm});EditorUtility.SetDirty(ctrl);AssetDatabase.SaveAssetIfDirty(ctrl);
  var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);var cream=Mat("Cream",new Color(1,.92f,.83f));var pink=Mat("GrabPink",new Color(.95f,.55f,.7f));var orange=Mat("TooHigh",new Color(.7f,.38f,.15f));
  Box("Floor",new Vector3(0,-.5f,5),new Vector3(40,1,36),cream);
  float[] heights={1f,1.5f,1.8f,2.1f,2.6f};for(int i=0;i<heights.Length;i++)Box("Ledge_"+heights[i].ToString("F1"),new Vector3((i-2)*5,heights[i]/2,4),new Vector3(3,heights[i],4),i==4?orange:pink);
  Box("Narrow_0.5",new Vector3(-5,.9f,13),new Vector3(.5f,1.8f,3),orange);Box("Narrow_0.8",new Vector3(0,.9f,13),new Vector3(.8f,1.8f,3),pink);
  Box("Ceiling_Ledge",new Vector3(5,.9f,13),new Vector3(3,1.8f,3),pink);Box("Low_Ceiling",new Vector3(5,3,13),new Vector3(3,.3f,3),orange);
  var pipe=GameObject.CreatePrimitive(PrimitiveType.Cylinder);pipe.name="Pipe_1.2";pipe.transform.position=new Vector3(10,1.2f,13);pipe.transform.rotation=Quaternion.Euler(90,0,0);pipe.transform.localScale=new Vector3(1.2f,2,1.2f);pipe.GetComponent<Collider>().enabled=false;pipe.AddComponent<MeshCollider>().sharedMesh=pipe.GetComponent<MeshFilter>().sharedMesh;pipe.GetComponent<Renderer>().sharedMaterial=pink;
  var g=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/GirlsFall/Areas/CandyKingdom/Prefabs/GrayboxPlayer.prefab"));g.name="model_chara";g.transform.SetPositionAndRotation(new Vector3(-5,.1f,0),Quaternion.identity);PrefabUtility.RecordPrefabInstancePropertyModifications(g.transform);AddPlayer(g);
  var camera=new GameObject("Main Camera");camera.tag="MainCamera";var cam=camera.AddComponent<Camera>();cam.farClipPlane=300;camera.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();var orbit=camera.AddComponent<ThirdPersonOrbitCamera>();var so=new SerializedObject(orbit);so.FindProperty("target").objectReferenceValue=g.transform;so.ApplyModifiedPropertiesWithoutUndo();so=new SerializedObject(g.GetComponent<PrototypePlayerMotor>());so.FindProperty("movementCamera").objectReferenceValue=camera.transform;so.ApplyModifiedPropertiesWithoutUndo();camera.transform.position=g.transform.position+new Vector3(0,1.5f,-3);camera.transform.LookAt(g.transform.position+Vector3.up*1.2f);
  var light=new GameObject("Directional Light").AddComponent<Light>();light.type=LightType.Directional;light.intensity=1.2f;light.transform.rotation=Quaternion.Euler(45,-30,0);RenderSettings.ambientLight=Color.white*.65f;EditorSceneManager.SaveScene(scene,ScenePath);
 }
 [MenuItem("Tools/Girls Fall/Ledge Climb/4 - Apply To Candy Scenes")]
 public static void ApplyToExisting(){
  if(EditorApplication.isPlayingOrWillChangePlaymode||SceneManager.GetActiveScene().isDirty)throw new Exception("Stop Play and save current scene first");
  string backup="Backups/LedgeApply_"+DateTime.Now.ToString("yyyyMMdd_HHmmss_fff");Directory.CreateDirectory(backup);
  foreach(var file in new[]{"Assets/GirlsFall/Areas/CandyKingdom/Prefabs/GrayboxPlayer.prefab","Assets/GirlsFall/Areas/CandyKingdom/Scenes/CandyKingdom_Area01_Graybox.unity","Assets/CandyKingdom/Scenes/CandyTown_EnclosedWorld.unity"})File.Copy(file,backup+"/"+Path.GetFileName(file));

  var prefabPath="Assets/GirlsFall/Areas/CandyKingdom/Prefabs/GrayboxPlayer.prefab";var p=PrefabUtility.LoadPrefabContents(prefabPath);try{AddPlayer(p);PrefabUtility.SaveAsPrefabAsset(p,prefabPath);}finally{PrefabUtility.UnloadPrefabContents(p);}
  foreach(var path in new[]{"Assets/GirlsFall/Areas/CandyKingdom/Scenes/CandyKingdom_Area01_Graybox.unity","Assets/CandyKingdom/Scenes/CandyTown_EnclosedWorld.unity"}){var scene=EditorSceneManager.OpenScene(path);var m=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<PrototypePlayerMotor>(true)).First();AddPlayer(m.gameObject);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);}
 }
}
}
