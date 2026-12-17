// R2 20/10 (cópia do t9_print_edicao): prints em MODO DE EDIÇÃO (fora do Play): câmera oculta HideAndDontSave copiada da Camera.main, renderiza para PNG e é destruída
// na mesma chamada (nada vai para a cena). ARG = nome|px;py;pz;ax;ay;az|nome2|... → tools/agentes_20-10/R2/fotos/<nome>.png
using UnityEngine; using UnityEditor; using System.IO; using System.Text;
public static class Script {
  public static string Run() {
    if (EditorApplication.isPlaying) return "ABORTADO: em Play";
    var sb = new StringBuilder(); var p = "unity_mec_1_frente|-6.0;1.6;64.0;-6.0;0.1;57.6|unity_mec_2_diagonal_olhos|3.0;1.65;61.2;-6.5;0.1;57.7|unity_mec_3_close_transicao|-10.0;0.55;59.3;-11.35;0.08;58.15|unity_mec_6_cima|-6.0;11.0;57.4;-6.0;0.0;57.39|unity_g131_2_diagonal_olhos|-33.0;1.65;61.0;-40.0;0.1;57.2|unity_g131_4_aba_acesso|-36.8;1.1;58.6;-38.6;0.08;56.0|unity_vila_2_norte_meio|28.0;1.65;66.5;18.0;0.1;72.3|unity_vila_3_sul_leste|50.0;1.65;63.0;40.0;0.1;57.9|unity_vila_4_esquina_SO|-84.0;1.65;62.0;-92.5;0.1;57.8|unity_vila_7_norte_C2|30.0;1.65;68.0;21.0;0.1;72.3|unity_ped_2_rampa_norte_frente|-84.4;1.65;68.0;-84.37;0.1;73.6|unity_ped_1_rampa_sul_frente|-84.4;1.65;63.0;-84.37;0.1;58.0|unity_mec_7_marcas_pneu|-3.2;1.1;59.4;-3.55;0.05;57.6".Split('|'); var ci = System.Globalization.CultureInfo.InvariantCulture;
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
