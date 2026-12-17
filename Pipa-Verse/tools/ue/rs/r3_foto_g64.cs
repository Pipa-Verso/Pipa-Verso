// R3: prints de perto (modo de edição, câmera temporária destruída no fim) das guarnições refeitas da G64 + local da porta 06 da G49
using UnityEngine; using System.IO; using System.Linq;
public static class Script { public static string Run(){ if(Application.isPlaying) return "Play";
  var dir="D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/R3/fotos_unity"; var r=GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Guarnicoes").transform;
  var alvos=new System.Collections.Generic.List<(string,Vector3,Vector3)>{
    ("G64_porta11_local", new Vector3(6.5f,7.2f,-17.4f), new Vector3(6.5f,7.0f,-20f)),
    ("G64_janela_terreo_local", new Vector3(8.3f,7.9f,-17.4f), new Vector3(8.2f,7.8f,-20f)),
    ("G64_janela_alta_local", new Vector3(7.5f,10.4f,-17.2f), new Vector3(7.4f,10.3f,-20f)),
    ("G64_fachada", new Vector3(5.5f,9.0f,-13.5f), new Vector3(5.5f,8.6f,-20f)),
    ("G49_porta06_local", new Vector3(-35.0f,10.2f,-48.4f), new Vector3(-35.0f,10.0f,-46.3f)),
    ("G49_porta06_terraco", new Vector3(-35.0f,10.4f,-43.6f), new Vector3(-35.0f,10.0f,-46.2f)) };
  var go=new GameObject("R3_cam_tmp"); go.hideFlags=HideFlags.HideAndDontSave; var cam=go.AddComponent<Camera>(); if(Camera.main) cam.CopyFrom(Camera.main); cam.fieldOfView=55; cam.nearClipPlane=0.05f;
  var rt=new RenderTexture(1600,900,24); var tx=new Texture2D(1600,900,TextureFormat.RGB24,false); string s="";
  try{ foreach(var a in alvos){ go.transform.position=a.Item2; go.transform.LookAt(a.Item3); cam.targetTexture=rt; cam.Render(); RenderTexture.active=rt; tx.ReadPixels(new Rect(0,0,1600,900),0,0); tx.Apply(); RenderTexture.active=null;
      var f=$"{dir}/{a.Item1}_fix2.png"; File.WriteAllBytes(f,tx.EncodeToPNG()); s+=f+"\n"; } }
  finally{ cam.targetTexture=null; Object.DestroyImmediate(go); Object.DestroyImmediate(rt); Object.DestroyImmediate(tx); }
  return s; } }
