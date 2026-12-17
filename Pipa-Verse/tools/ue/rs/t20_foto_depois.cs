using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  string pref = "depois";
  var L = GameObject.Find("PF_Shop_BarbeariaDaQuebrada");
  var det = L.GetComponentsInChildren<MeshFilter>().First(f=>f.name.StartsWith("SM_Interior_Detalhes")); var r = det.GetComponent<MeshRenderer>(); var m = det.sharedMesh; var M = det.transform.localToWorldMatrix;
  int sd = System.Array.FindIndex(r.sharedMaterials, x=>x&&x.name=="MAT_Barbearia_Dourado_acm"); var v=m.vertices;
  var pts = m.GetTriangles(sd).Distinct().Select(i=>M.MultiplyPoint3x4(v[i])).Where(p=>p.y<0.05f).ToList();
  // agrupa discos dourados
  var centros = new List<Vector3>(); foreach (var p in pts){ bool ok=false; foreach(var c in centros) if((new Vector2(c.x-p.x,c.z-p.z)).magnitude<0.6f){ok=true;break;} if(!ok) centros.Add(p);} 
  var go = new GameObject("t20_cam_tmp"); go.hideFlags = HideFlags.HideAndDontSave; var cam = go.AddComponent<Camera>();
  cam.fieldOfView = 60; cam.nearClipPlane = 0.05f; cam.farClipPlane = 200;
  string saida = "discos: "+string.Join(" ", centros.Select(c=>c.ToString("F2")))+"\n";
  var vistas = new List<(string, Vector3, Vector3)>();
  var mesa = centros.Count>0? centros[0] : new Vector3(38.6f,0,53f);
  vistas.Add(("geral", new Vector3(38.65f,2.5f,54.5f), new Vector3(38.65f,0f,51.8f)));
  vistas.Add(("mesa_oeste", mesa+new Vector3(-1.3f,1.8f,0.4f), mesa));
  vistas.Add(("mesa_leste", mesa+new Vector3(1.0f,1.8f,0.6f), mesa));
  vistas.Add(("mesa_frente", mesa+new Vector3(0f,1.9f,1.1f), mesa+new Vector3(0,0,-0.3f)));
  vistas.Add(("piso_baixo", new Vector3(37.0f,0.5f,54.3f), new Vector3(39.5f,0f,52f)));
  foreach (var (n, p, a) in vistas) {
    go.transform.position = p; go.transform.LookAt(a);
    var rt = RenderTexture.GetTemporary(1280, 960, 24); cam.targetTexture = rt; cam.Render();
    RenderTexture.active = rt; var tx = new Texture2D(1280, 960, TextureFormat.RGB24, false); tx.ReadPixels(new Rect(0, 0, 1280, 960), 0, 0); tx.Apply();
    var f = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T20_piso_barbearia/provas/" + pref + "_" + n + ".png";
    System.IO.File.WriteAllBytes(f, tx.EncodeToPNG()); saida += f + "\n";
    RenderTexture.active = null; cam.targetTexture = null; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(tx);
  }
  Object.DestroyImmediate(go); return saida;
}}
