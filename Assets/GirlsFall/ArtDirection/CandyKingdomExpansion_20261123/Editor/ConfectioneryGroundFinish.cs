using System;using System.Linq;using System.IO;using UnityEngine;using UnityEditor;using UnityEngine.SceneManagement;
namespace GirlsFall.ArtExpansion.Editor {
public static class ConfectioneryGroundFinish {
 public static int Apply(){
  if(EditorApplication.isPlaying||SceneManager.GetActiveScene().path!=CandyKingdomArtExpansion.ScenePath)throw new Exception("Expanded Edit scene only");
  string root=CandyKingdomArtExpansion.Root+"/Materials/";string png=root+"CreamBiscuitGround.png";
  if(!File.Exists(png)){var texture=new Texture2D(2,2,TextureFormat.RGBA32,false);texture.LoadImage(File.ReadAllBytes(root+"Stage2_Albedo.png"));var pixels=texture.GetPixels();for(int i=0;i<pixels.Length;i++){float value=Mathf.InverseLerp(.12f,.75f,pixels[i].grayscale);pixels[i]=Color.Lerp(new Color(.72f,.56f,.46f),new Color(1f,.90f,.76f),value);}texture.SetPixels(pixels);texture.Apply();File.WriteAllBytes(png,texture.EncodeToPNG());UnityEngine.Object.DestroyImmediate(texture);AssetDatabase.ImportAsset(png);}
  var importer=(TextureImporter)AssetImporter.GetAtPath(png);importer.maxTextureSize=512;importer.wrapMode=TextureWrapMode.Repeat;importer.SaveAndReimport();
  var t=AssetDatabase.LoadAssetAtPath<Texture2D>(png);var mats=new Material[3];Color[] colors={Color.white,new Color(1,.94f,.96f),new Color(.94f,1,.97f)};
  for(int i=0;i<3;i++){string path=root+"GroundBiscuit_"+i+".mat";var material=AssetDatabase.LoadAssetAtPath<Material>(path);if(!material){material=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(material,path);}material.SetTexture("_BaseMap",t);material.SetTextureScale("_BaseMap",new Vector2(42,42));material.SetColor("_BaseColor",colors[i]);material.SetFloat("_Smoothness",.12f);material.enableInstancing=true;EditorUtility.SetDirty(material);mats[i]=material;}
  var grounds=SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<MeshRenderer>(true)).Where(r=>r.name.StartsWith("CookieGround_")).ToArray();
  foreach(var r in grounds){int index=r.bounds.center.z>100?2:r.bounds.center.x>100?1:0;r.sharedMaterial=mats[index];}
  var expansion=GameObject.Find("ART_EXPANSION_AllSixStages");if(expansion)foreach(var r in expansion.GetComponentsInChildren<MeshRenderer>(true))if(r.name=="FondantMeadowPatch")r.enabled=false;
  AssetDatabase.SaveAssets();UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());return grounds.Length;
 }
}
}

