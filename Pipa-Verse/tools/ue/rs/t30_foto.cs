using UnityEngine; using UnityEditor; using System.Globalization;
// 29/10 T30: foto em MODO DE EDIÇÃO (câmera temporária HideAndDontSave, apagada no fim; proibido em Play). @ARG@ = pasta|nome;px;py;pz;tx;ty;tz|...
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO play";
  var partes = "@ARG@".Split('|'); string pasta = partes[0]; string saida = "";
  var go = new GameObject("t30_cam_tmp"); go.hideFlags = HideFlags.HideAndDontSave; var c = go.AddComponent<Camera>();
  var main = Camera.main; if (main) c.CopyFrom(main); c.fieldOfView = 60; c.nearClipPlane = 0.2f; c.farClipPlane = 2000;
  for (int k = 1; k < partes.Length; k++) { var v = partes[k].Split(';'); float F(int i) => float.Parse(v[i], CultureInfo.InvariantCulture);
    go.transform.position = new Vector3(F(1), F(2), F(3)); go.transform.LookAt(new Vector3(F(4), F(5), F(6)));
    var rt = RenderTexture.GetTemporary(1600, 900, 24); c.targetTexture = rt; c.Render();
    RenderTexture.active = rt; var t = new Texture2D(1600, 900, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); t.Apply();
    var f = pasta + "/" + v[0] + ".jpg"; System.IO.File.WriteAllBytes(f, t.EncodeToJPG(88)); saida += v[0] + " ";
    RenderTexture.active = null; c.targetTexture = null; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(t); }
  Object.DestroyImmediate(go); return saida;
}}
