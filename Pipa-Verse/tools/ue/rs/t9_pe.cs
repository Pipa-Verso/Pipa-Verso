// T9 20/10: prints em MODO DE EDIÇÃO (fora do Play): câmera oculta HideAndDontSave copiada da Camera.main, renderiza para PNG e é destruída
// na mesma chamada (nada vai para a cena). ARG = nome|px;py;pz;ax;ay;az|nome2|... → tools/agentes_20-10/T9/fotos/<nome>.png
using UnityEngine; using UnityEditor; using System.IO; using System.Text;
public static class Script {
  public static string Run() {
    if (EditorApplication.isPlaying) return "ABORTADO: em Play";
    var sb = new StringBuilder(); var p = "t9_ed_v4_ponta|-12.6;1.0;60.2;-10.7;0.12;58.1|t9_ed_v4_ponta2|0.6;1.0;60.2;-1.4;0.12;58.1|t9_ed_v4_pilar|-6;0.9;60.0;-6;0.1;58.1|t9_ed_v4_rampas|-8.5;1.7;62.5;-6;0.1;58.2|t9_ed_v4_geral|-17;4.2;63.5;-6;0.2;57.5|t9_ed_v4_fimneg|-11.5;0.45;58.7;-10.99;0.17;57.9|t9_cima_ponta|-11.0;1.6;59.3;-11.0;0.1;57.9".Split('|'); var ci = System.Globalization.CultureInfo.InvariantCulture;
    var src = Camera.main; var go = new GameObject("t9_cam_print") { hideFlags = HideFlags.HideAndDontSave }; var cam = go.AddComponent<Camera>();
    if (src) { cam.CopyFrom(src); var ud = src.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(); var u2 = go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(); if (ud) { u2.renderPostProcessing = ud.renderPostProcessing; u2.antialiasing = ud.antialiasing; } }
    cam.fieldOfView = 60; cam.nearClipPlane = 0.05f; cam.farClipPlane = 1500; cam.enabled = false;
    var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 }; cam.targetTexture = rt;
    var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
    try {
      for (int i = 0; i + 1 < p.Length; i += 2) {
        var a = p[i + 1].Split(';'); float F(int k) => float.Parse(a[k], ci);
        var pos = new Vector3(F(0), F(1), F(2)); cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(new Vector3(F(3), F(4), F(5)) - pos));
        cam.Render(); cam.Render(); RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); tex.Apply(); RenderTexture.active = null;
        string arq = "D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/T9/fotos/" + p[i] + ".png"; File.WriteAllBytes(arq, tex.EncodeToPNG()); sb.AppendLine(arq);
      }
    } finally { cam.targetTexture = null; Object.DestroyImmediate(go); rt.Release(); Object.DestroyImmediate(rt); Object.DestroyImmediate(tex); }
    return sb.ToString();
  }
}
