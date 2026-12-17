// R2 20/10 (cópia do t9_print_edicao): prints em MODO DE EDIÇÃO (fora do Play): câmera oculta HideAndDontSave copiada da Camera.main, renderiza para PNG e é destruída
// na mesma chamada (nada vai para a cena). ARG = nome|px;py;pz;ax;ay;az|nome2|... → tools/agentes_20-10/R2/fotos/<nome>.png
using UnityEngine; using UnityEditor; using System.IO; using System.Text;
public static class Script {
  public static string Run() {
    if (EditorApplication.isPlaying) return "ABORTADO: em Play";
    var sb = new StringBuilder(); var p = "@ARG@".Split('|'); var ci = System.Globalization.CultureInfo.InvariantCulture;
    var src = Camera.main; var go = new GameObject("r2_cam_print") { hideFlags = HideFlags.HideAndDontSave }; var cam = go.AddComponent<Camera>();
    if (src) { cam.CopyFrom(src); var ud = src.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(); var u2 = go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(); if (ud) { u2.renderPostProcessing = ud.renderPostProcessing; u2.antialiasing = ud.antialiasing; } }
    cam.fieldOfView = 45; cam.nearClipPlane = 0.05f; cam.farClipPlane = 1500; cam.enabled = false;
    var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 }; cam.targetTexture = rt;
    var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
    try {
      for (int i = 0; i + 1 < p.Length; i += 2) {
        var a = p[i + 1].Split(';'); float F(int k) => float.Parse(a[k], ci);
        var pos = new Vector3(F(0), F(1), F(2)); cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(new Vector3(F(3), F(4), F(5)) - pos));
        cam.Render(); cam.Render(); RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); tex.Apply(); RenderTexture.active = null;
        string arq = "D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/R2/fotos/" + p[i] + ".png"; File.WriteAllBytes(arq, tex.EncodeToPNG()); sb.AppendLine(arq);
      }
    } finally { cam.targetTexture = null; Object.DestroyImmediate(go); rt.Release(); Object.DestroyImmediate(rt); Object.DestroyImmediate(tex); }
    return sb.ToString();
  }
}
