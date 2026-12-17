// T25: fotos em modo de edição (câmera temporária, apagada no fim) — ponta da ilha, muro, guia; depois = prefixo
using UnityEngine; using UnityEditor;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  var D = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T25_rampa/provas/";
  var go = new GameObject("t25_cam_tmp"); go.hideFlags = HideFlags.HideAndDontSave; var c = go.AddComponent<Camera>();
  c.fieldOfView = 55; c.nearClipPlane = 0.05f; c.farClipPlane = 500; string s = "";
  var vistas = new (string, Vector3, Vector3)[] {
    ("jogador", new Vector3(91.5f, 2.6f, 302.5f), new Vector3(86f, 1.0f, 314f)),
    ("ponta", new Vector3(96f, 1.9f, 306.5f), new Vector3(90.5f, 0.6f, 311.5f)),
    ("ponta_zoom", new Vector3(94.2f, 1.2f, 309.0f), new Vector3(91.8f, 0.45f, 310.6f)),
    ("calcada_baixa", new Vector3(70f, 1.9f, 311.5f), new Vector3(86f, 0.8f, 313.5f)),
    ("calcada_alta", new Vector3(72f, 4.4f, 318.8f), new Vector3(88f, 1.2f, 315.0f)),
    ("rua_media_desce", new Vector3(70f, 4.6f, 322.2f), new Vector3(95f, 0.5f, 312f)) };
  foreach (var (n, p, a) in vistas) {
    go.transform.position = p; go.transform.LookAt(a);
    var rt = RenderTexture.GetTemporary(1600, 900, 24); c.targetTexture = rt; c.Render(); RenderTexture.active = rt;
    var t = new Texture2D(1600, 900, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); t.Apply();
    var f = D + "depois_" + n + ".png"; System.IO.File.WriteAllBytes(f, t.EncodeToPNG()); s += f + "\n";
    RenderTexture.active = null; c.targetTexture = null; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(t);
  }
  Object.DestroyImmediate(go); return s;
}}
