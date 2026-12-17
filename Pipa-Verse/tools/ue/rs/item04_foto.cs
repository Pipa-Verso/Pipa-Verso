// 02/12/2026 item 04 (mancha azul) — SÓ LEITURA, fora do Play. (1) Diz a cena aberta. (2) Sonda vertical nos pontos da faixa
// azul (lote dos prédios, anel junto da cerca, calçada do meio-fio): lista TODA superfície de malha de renderer ativo (inclusive
// .glb) que cobre o ponto, com y e material. (3) Foto de cima do Bairro_Parque com e sem Piso_quarteiroes/Calcada_interna
// (só desliga o renderer na memória para a foto e religa; nada é salvo, cena não fica suja).
using UnityEngine; using System.Text; using System.Linq; using System.Globalization;
public static class Script {
  const string DIR = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-02/04_mancha_azul/";
  public static string Run() {
    var ci = CultureInfo.InvariantCulture; var sb = new StringBuilder();
    if (Application.isPlaying) return "EM PLAY — não faço nada";
    for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++) {
      var s = UnityEngine.SceneManagement.SceneManager.GetSceneAt(i); sb.AppendLine($"cena aberta: {s.path} carregada={s.isLoaded} suja={s.isDirty}"); }
    var rs = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Where(r => r.enabled).ToArray();
    float[,] pts = { { 782.9f, 222.8f }, { 778f, 252.5f }, { 778f, 249f }, { 778f, 240f }, { 778f, 238f }, { 597.6f, 349.4f }, { 626.5f, 354f } };
    for (int q = 0; q < pts.GetLength(0); q++) {
      float x = pts[q, 0], z = pts[q, 1]; sb.AppendLine($"== ({x},{z})");
      foreach (var r in rs) { var b = r.bounds; if (x < b.min.x || x > b.max.x || z < b.min.z || z > b.max.z || b.min.y > 1f) continue;
        var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue; var mesh = mf.sharedMesh; if (!mesh.isReadable) { sb.AppendLine($"  (não legível) {Caminho(r.transform)}"); continue; }
        var vs = mesh.vertices; var M = r.transform.localToWorldMatrix;
        for (int sm = 0; sm < mesh.subMeshCount; sm++) { var ts = mesh.GetTriangles(sm); float best = float.NegativeInfinity;
          for (int k = 0; k + 2 < ts.Length; k += 3) { Vector3 p0 = M.MultiplyPoint3x4(vs[ts[k]]), p1 = M.MultiplyPoint3x4(vs[ts[k + 1]]), p2 = M.MultiplyPoint3x4(vs[ts[k + 2]]);
            float d = (p1.z - p2.z) * (p0.x - p2.x) + (p2.x - p1.x) * (p0.z - p2.z); if (Mathf.Abs(d) < 1e-9f) continue;
            float w1 = ((p1.z - p2.z) * (x - p2.x) + (p2.x - p1.x) * (z - p2.z)) / d, w2 = ((p2.z - p0.z) * (x - p2.x) + (p0.x - p2.x) * (z - p2.z)) / d, w3 = 1 - w1 - w2;
            if (w1 < -1e-4f || w2 < -1e-4f || w3 < -1e-4f) continue; best = Mathf.Max(best, w1 * p0.y + w2 * p1.y + w3 * p2.y); }
          if (best > -5f && best < 1f) { var mats = r.sharedMaterials; var mt = sm < mats.Length && mats[sm] ? mats[sm].name + " / " + (mats[sm].shader ? mats[sm].shader.name : "?") : "?";
            sb.AppendLine($"  y={best.ToString("F3", ci)} {Caminho(r.transform)} sub{sm} mat {mt}"); } } }
    }
    // fotos
    var alvo = new[] { "Piso_quarteiroes", "Calcada_interna" };
    var desl = rs.Where(r => alvo.Contains(r.name) && r.transform.parent && r.transform.parent.name == "Bairro_Parque").ToArray();
    sb.AppendLine("renderers alvo: " + string.Join(", ", desl.Select(r => Caminho(r.transform))));
    Foto(DIR + "editor_parque_com.png", new Vector3(700, 60, 180), new Vector3(800, 0, 260));
    Foto(DIR + "editor_cima_com.png", new Vector3(778, 400, 354), new Vector3(778, 0, 354.01f));
    foreach (var r in desl) r.enabled = false;
    try { Foto(DIR + "editor_parque_sem.png", new Vector3(700, 60, 180), new Vector3(800, 0, 260)); Foto(DIR + "editor_cima_sem.png", new Vector3(778, 400, 354), new Vector3(778, 0, 354.01f)); }
    finally { foreach (var r in desl) r.enabled = true; }
    sb.AppendLine("fotos gravadas em " + DIR);
    return sb.ToString();
  }
  static string Caminho(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
  static void Foto(string arq, Vector3 de, Vector3 para) {
    var go = new GameObject("item04_cam_temp") { hideFlags = HideFlags.HideAndDontSave };
    try { var cam = go.AddComponent<Camera>(); cam.transform.position = de; cam.transform.LookAt(para); cam.fieldOfView = 55; cam.nearClipPlane = 0.3f; cam.farClipPlane = 2000;
      var rt = new RenderTexture(1600, 900, 24); cam.targetTexture = rt; cam.Render();
      var ant = RenderTexture.active; RenderTexture.active = rt; var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); tex.Apply();
      RenderTexture.active = ant; System.IO.File.WriteAllBytes(arq, tex.EncodeToPNG()); cam.targetTexture = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(tex); }
    finally { Object.DestroyImmediate(go); }
  }
}
