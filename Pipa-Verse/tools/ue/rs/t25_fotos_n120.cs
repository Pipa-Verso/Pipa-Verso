// T25: fotos em modo de edição (câmera temporária, apagada no fim) — ponta da ilha, muro, guia; antes = prefixo
using UnityEngine; using UnityEditor;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  var D = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T25_rampa/provas/";
  var go = new GameObject("t25_cam_tmp"); go.hideFlags = HideFlags.HideAndDontSave; var c = go.AddComponent<Camera>();
  c.fieldOfView = 55; c.nearClipPlane = 0.05f; c.farClipPlane = 500; string s = "";
  var vistas = new (string, Vector3, Vector3)[] {
    ("n120_alto", new Vector3(8f, 22f, 345f), new Vector3(21f, 12f, 359f)),
    ("n120_olho", new Vector3(10f, 11.8f, 356.5f), new Vector3(22f, 12.0f, 359.8f)),
    ("n120_rua_alta", new Vector3(34f, 14f, 364.5f), new Vector3(20f, 11.8f, 359f)) };
  foreach (var (n, p, a) in vistas) {
    go.transform.position = p; go.transform.LookAt(a);
    var rt = RenderTexture.GetTemporary(1600, 900, 24); c.targetTexture = rt; c.Render(); RenderTexture.active = rt;
    var t = new Texture2D(1600, 900, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); t.Apply();
    var f = D + "antes_" + n + ".png"; System.IO.File.WriteAllBytes(f, t.EncodeToPNG()); s += f + "\n";
    RenderTexture.active = null; c.targetTexture = null; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(t);
  }
  Object.DestroyImmediate(go); return s;
}}
