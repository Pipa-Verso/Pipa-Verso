// T04 v5: fotos em MODO DE EDIÇÃO dos muros do campinho (câmera temporária HideAndDontSave, apagada no fim; não grava a cena). ARG = pasta
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  const string ARG = "depois_v5";
  if (EditorApplication.isPlaying) return "ABORTADO: play";
  var dir = "D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T04_muros/" + ARG + "/"; System.IO.Directory.CreateDirectory(dir);
  var go = new GameObject("t04_cam_tmp"); go.hideFlags = HideFlags.HideAndDontSave; var c = go.AddComponent<Camera>(); c.fieldOfView = 55; c.nearClipPlane = 0.05f; c.farClipPlane = 800;
  string saida = "";
  var vistas = new (string, Vector3, Vector3, float)[] {
    ("W11_capa_canto_NO_macro", new Vector3(22.25f, 4.75f, 23.80f), new Vector3(21.97f, 4.30f, 24.03f), 0), ("W12_capa_canto_SO_macro", new Vector3(22.25f, 4.75f, -7.85f), new Vector3(21.97f, 4.30f, -8.03f), 0) };
  var ud = go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(); ud.renderShadows = false; c.fieldOfView = 40;
  try {
    foreach (var (n, p, alvo, orto) in vistas) {
      c.orthographic = orto > 0; if (orto > 0) c.orthographicSize = orto;
      go.transform.position = p; go.transform.LookAt(alvo, orto > 0 ? Vector3.forward : Vector3.up);
      var rt = RenderTexture.GetTemporary(1600, 900, 24); c.targetTexture = rt; c.Render();
      RenderTexture.active = rt; var t = new Texture2D(1600, 900, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); t.Apply();
      var f = dir + n + ".png"; System.IO.File.WriteAllBytes(f, t.EncodeToPNG()); saida += f + "\n";
      RenderTexture.active = null; c.targetTexture = null; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(t);
    }
  } finally { Object.DestroyImmediate(go); }
  return saida;
}}
