using UnityEngine; using UnityEditor;
// ARG: loja|nome|cx;cy;cz|ax;ay;az|fov  (coordenadas no espaço do marcador)  — foto em MODO DE EDIÇÃO
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO play";
  var s = "@ARG@".Split('|'); var m = GameObject.Find("Pontos/loja_bikes_"+s[0]).transform;
  System.Func<string,Vector3> V = t => { var p=t.Split(';'); var ci=System.Globalization.CultureInfo.InvariantCulture; return m.TransformPoint(new Vector3(float.Parse(p[0],ci),float.Parse(p[1],ci),float.Parse(p[2],ci))); };
  var go = new GameObject("i10_cam_tmp"); go.hideFlags = HideFlags.HideAndDontSave; var cam = go.AddComponent<Camera>();
  try { if (Camera.main) cam.CopyFrom(Camera.main); cam.fieldOfView = float.Parse(s[4]); cam.nearClipPlane = 0.05f; cam.farClipPlane = 1500;
    go.transform.position = V(s[2]); go.transform.LookAt(V(s[3]));
    var rt = RenderTexture.GetTemporary(1600, 900, 24); cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt;
    var t = new Texture2D(1600, 900, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); t.Apply();
    System.IO.File.WriteAllBytes("D:/Pipa Verse/Pipa-Verse/tools/agentes_29-10/item10_mais_bikes/fotos/"+s[1]+".jpg", t.EncodeToJPG(90));
    RenderTexture.active = null; cam.targetTexture = null; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(t); }
  finally { Object.DestroyImmediate(go); }
  return "ok "+s[1]; } }
