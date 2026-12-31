using UnityEngine;using UnityEditor;using UnityEditor.SceneManagement;using UnityEngine.SceneManagement;using OnlyUpPrototype;
namespace GirlsFall.S3MazeV2Preview {
[InitializeOnLoad] public static class Launch {
 const string Scene="Assets/GirlsFall/S3CandyMaze_Redesign_V2/Scenes/CandyKingdom_S3CandyLabyrinth_V2.unity";
 static Launch(){EditorApplication.playModeStateChanged+=Changed;EditorApplication.update+=Tick;}
 [MenuItem("Tools/Girls Fall/S3 Candy Labyrinth V2/1 - Open Design Graybox")] public static void Open(){if(EditorApplication.isPlayingOrWillChangePlaymode)return;if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;EditorSceneManager.OpenScene(Scene);}
 [MenuItem("Tools/Girls Fall/S3 Candy Labyrinth V2/2 - Play from S3 Entry (Editor Only)")] public static void Play(){if(EditorApplication.isPlayingOrWillChangePlaymode)return;Open();if(SceneManager.GetActiveScene().path!=Scene)return;SessionState.SetBool("S3MazeV2.Place",true);GirlsFall.Integration.Editor.ApplicationLaunchTools.Current();}
 static void Changed(PlayModeStateChange s){if(s==PlayModeStateChange.EnteredEditMode)SessionState.SetBool("S3MazeV2.Place",false);}
 static void Tick(){if(!EditorApplication.isPlaying||!SessionState.GetBool("S3MazeV2.Place",false)||SceneManager.GetActiveScene().path!=Scene)return;var m=Object.FindFirstObjectByType<PrototypePlayerMotor>();if(!m)return;SessionState.SetBool("S3MazeV2.Place",false);m.Teleport(new Vector3(-80,135.16f,-30),Quaternion.LookRotation(new Vector3(2.29f,0,3.75f)));var fall=m.GetComponent<FallTracker>();if(fall)fall.ResetTracking();var c=Camera.main?Camera.main.GetComponent<ThirdPersonOrbitCamera>():null;if(c)c.SnapToTarget();}
}
}
