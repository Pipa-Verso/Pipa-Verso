// O12G — fotos FORA do Play: câmera temporária (apagada no fim, nunca gravada) olhando cada objeto pedido. ARG = "nome1,nome2,..."
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script {
  const string ARG = "LP_Predio_Q3_032,LP_72_high_rise_office_building,LP_118_residential_complex_modern_apartment_bui,LP_137_pr_dio_para_sketchfab,LP_52_residential,CasaNova_Quadras_0437_Praca_Casa2_LP_c3";
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var go = new GameObject("_o12g_cam_temp") { hideFlags = HideFlags.DontSave }; var cam = go.AddComponent<Camera>();
    cam.fieldOfView = 50; cam.farClipPlane = 3000; var rt = new RenderTexture(1280, 760, 24); cam.targetTexture = rt; int n = 0;
    try {
      foreach (var nome in ARG.Split(',')) {
        var alvo = Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).FirstOrDefault(t => t.name == nome);
        if (alvo == null) continue;
        var rs = alvo.GetComponentsInChildren<Renderer>().Where(r => r.enabled).ToArray(); if (rs.Length == 0) continue;
        var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
        float d = Mathf.Max(b.size.x, b.size.y, b.size.z) * 1.6f + 15f;
        var dir = (alvo.rotation * new Vector3(-0.55f, 0f, -1f)).normalized; // frente (-Z local da câmera vê a face +Z? olha de frente e um pouco de lado)
        dir = (alvo.rotation * new Vector3(0.5f, 0f, 1f)).normalized;
        cam.transform.position = b.center + dir * d + Vector3.up * (b.size.y * 0.35f + 4f);
        cam.transform.LookAt(b.center);
        cam.Render(); RenderTexture.active = rt;
        var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply();
        System.IO.File.WriteAllBytes($"D:/Pipa Verse/Pipa-Verse/production/qa/evidence/o12g_unity_{nome}.png", tex.EncodeToPNG()); Object.DestroyImmediate(tex); n++;
      }
    } finally { RenderTexture.active = null; cam.targetTexture = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(go); }
    return $"fotos {n}";
  }
}
