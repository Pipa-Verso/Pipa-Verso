// R3: prints DE DIA em modo de edição: o Sol é girado só durante o render desta câmera temporária e volta ao valor exato no fim (ciclo do jogo intacto).
using UnityEngine; using System.IO; using System.Linq;
public static class Script { public static string Run(){ if(Application.isPlaying) return "Play";
  var dir="D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/R3/fotos_unity"; var sol=GameObject.Find("Sol"); var luz=sol.GetComponent<Light>(); var r0=sol.transform.rotation; var i0=luz.intensity; var c0=luz.color;
  var poses=new (string,Vector3,Vector3,float)[]{
    ("G49_porta06_nova", new Vector3(-34.6f,10.6f,-55.6f), new Vector3(-35.79f,10.0f,-53.22f), 0f),
    ("G49_porta06_perto", new Vector3(-35.2f,10.3f,-54.6f), new Vector3(-35.79f,10.0f,-53.22f), 0f),
    ("G64_fachada_dia", new Vector3(5.5f,8.0f,-15.5f), new Vector3(5.5f,8.6f,-20f), 180f),
    ("G64_porta12_dia", new Vector3(1.8f,7.4f,-18.2f), new Vector3(1.14f,7.1f,-20.15f), 180f),
    ("G64_janelas_dia", new Vector3(7.9f,10.9f,-17.8f), new Vector3(6.0f,9.6f,-20f), 180f) };
  var go=new GameObject("R3_cam_tmp"); go.hideFlags=HideFlags.HideAndDontSave; var cam=go.AddComponent<Camera>(); if(Camera.main) cam.CopyFrom(Camera.main); cam.fieldOfView=55; cam.nearClipPlane=0.05f;
  var rt=new RenderTexture(1600,900,24); var tx=new Texture2D(1600,900,TextureFormat.RGB24,false); string s="";
  try{ foreach(var p in poses){ sol.transform.rotation=Quaternion.Euler(50f,p.Item4+20f,0); luz.intensity=1.8f; luz.color=new Color(1f,0.96f,0.9f);
      var dir0=(p.Item2-p.Item3); float L=dir0.magnitude; var hh=Physics.RaycastAll(p.Item3+dir0.normalized*0.15f,dir0.normalized,L).OrderBy(x=>x.distance).FirstOrDefault(); var pos=hh.collider? p.Item3+dir0.normalized*(0.15f+hh.distance-0.1f) : p.Item2; s+=p.Item1+" cam a "+(pos-p.Item3).magnitude.ToString("F2")+" m"+(hh.collider?" (bate em "+hh.collider.name+")":"")+";"; go.transform.position=pos; go.transform.LookAt(p.Item3); cam.targetTexture=rt; cam.Render(); RenderTexture.active=rt; tx.ReadPixels(new Rect(0,0,1600,900),0,0); tx.Apply(); RenderTexture.active=null;
      var f=$"{dir}/{p.Item1}.png"; File.WriteAllBytes(f,tx.EncodeToPNG()); s+=f+"\n"; } }
  finally{ sol.transform.rotation=r0; luz.intensity=i0; luz.color=c0; cam.targetTexture=null; Object.DestroyImmediate(go); Object.DestroyImmediate(rt); Object.DestroyImmediate(tx); }
  return s+"sol restaurado "+sol.transform.eulerAngles; } }
