// T25: fotos em modo de edição (câmera temporária, apagada no fim) — ponta da ilha, muro, guia; v3 = prefixo
using UnityEngine; using UnityEditor;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  var D = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T25_rampa/provas/";
  var go = new GameObject("t25_cam_tmp"); go.hideFlags = HideFlags.HideAndDontSave; var c = go.AddComponent<Camera>();
  c.fieldOfView = 55; c.nearClipPlane = 0.05f; c.farClipPlane = 500; string s = "";
  var vistas = new (string, Vector3, Vector3)[] {
    ("fresta_cima", new Vector3(91.6f, 2.6f, 309.6f), new Vector3(89.9f, 0.45f, 311.6f)),
    ("fresta_lado", new Vector3(92.6f, 0.9f, 312.9f), new Vector3(89.6f, 0.5f, 311.2f)),
    ("fresta_topo", new Vector3(89.9f, 4.0f, 311.7f), new Vector3(89.9f, 0f, 311.75f)) };
  foreach (var (n, p, a) in vistas) {
    go.transform.position = p; go.transform.LookAt(a);
    var rt = RenderTexture.GetTemporary(1600, 900, 24); c.targetTexture = rt; c.Render(); RenderTexture.active = rt;
    var t = new Texture2D(1600, 900, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); t.Apply();
    var f = D + "v3_" + n + ".png"; System.IO.File.WriteAllBytes(f, t.EncodeToPNG()); s += f + "\n";
    RenderTexture.active = null; c.targetTexture = null; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(t);
  }
  Object.DestroyImmediate(go); return s;
}}
