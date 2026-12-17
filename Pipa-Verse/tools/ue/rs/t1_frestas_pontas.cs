// [20/10/2026] T1 — o tapa-frestas nunca pode ficar POR CIMA de um piso: todo vértice do Preenchimento_frestas que tem um piso
// que fica mais de 5 mm ACIMA do piso mais alto num raio de 0,45 m (±30 cm) desce para esse piso − 4 mm (a 2ª subida das
// bordas expostas, raio 1,5 m, deixou placas em serra 5 cm acima da calçada, ex.: Centro 404,3; 478,8). Laje Nova e mecânica intactas.
// ARG medir|aplicar. Salva a cena.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic;
public static class Script {
  const string ARG = "@ARG@";
  static bool Fora(Vector3 p) => (p.x > -200 && p.x < 180 && p.z > 190 && p.z < 460) || (p.x > -13.5f && p.x < -0.5f && p.z > 48 && p.z < 62);
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    Physics.SyncTransforms();
    var fr = GameObject.Find("ReeloCityBairros/MalhaViaria/Preenchimento_frestas"); var mf = fr.GetComponent<MeshFilter>(); var m = mf.sharedMesh; var col = fr.GetComponent<Collider>();
    var V = m.vertices; var M = fr.transform.localToWorldMatrix; var Mi = fr.transform.worldToLocalMatrix; var cache = new Dictionary<long, float>(); var vizMax = new Dictionary<long, float>();
    { long KK(Vector3 q) => ((long)Mathf.RoundToInt(q.x * 400) + 4000000) * 10000000L + ((long)Mathf.RoundToInt(q.z * 400) + 4000000);
      var tt = m.triangles; for (int i = 0; i < tt.Length; i += 3) for (int a = 0; a < 3; a++) { var wa = M.MultiplyPoint3x4(V[tt[i + a]]); var ka = KK(wa); for (int b = 1; b < 3; b++) { var wb = M.MultiplyPoint3x4(V[tt[i + (a + b) % 3]]); if (KK(wb) == ka) continue; vizMax[ka] = vizMax.TryGetValue(ka, out var y0) ? Mathf.Max(y0, wb.y) : wb.y; } } }
    var orig = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/PipaVerse/Cenario/Casa/Preenchimento_frestas_af_semPortaT3_semVaoG131.asset"); var yOrig = new Dictionary<long, float>();
    foreach (var v in orig.vertices) { var ww = M.MultiplyPoint3x4(v); long kk = ((long)Mathf.RoundToInt(ww.x * 400) + 4000000) * 10000000L + ((long)Mathf.RoundToInt(ww.z * 400) + 4000000); if (!yOrig.TryGetValue(kk, out var yy) || ww.y > yy) yOrig[kk] = ww.y; }
    int n = 0; float maxd = 0; var amostra = new List<string>(); var I = System.Globalization.CultureInfo.InvariantCulture;
    for (int i = 0; i < V.Length; i++) { var w = M.MultiplyPoint3x4(V[i]); if (Fora(w)) continue;
      long k = ((long)Mathf.RoundToInt(w.x * 400) + 4000000) * 10000000L + ((long)Mathf.RoundToInt(w.z * 400) + 4000000);
      if (!cache.TryGetValue(k, out var yp)) { yp = float.NaN;
        for (int a = -1; a < 12; a++) { var o = a < 0 ? w : w + new Vector3(Mathf.Cos(a * Mathf.PI / 6), 0, Mathf.Sin(a * Mathf.PI / 6)) * 0.7f;
          foreach (var h in Physics.RaycastAll(new Vector3(o.x, w.y + 0.3f, o.z), Vector3.down, 0.6f)) { if (h.collider == col || Mathf.Abs(h.normal.y) < 0.85f || h.collider.name.StartsWith("Chao_grama") || h.collider.name.StartsWith("Terreno")) continue; if (float.IsNaN(yp) || h.point.y > yp) yp = h.point.y; } }
        cache[k] = yp; }
      if (float.IsNaN(yp) || w.y <= yp + 0.005f) continue;
      bool temOrig = false; float yo = 0; if (w.y <= yp + 0.08f) continue; // só pontas (> 8 cm acima de todo piso em 0,7 m)
      if (!(vizMax.TryGetValue(k, out var vm) && w.y > vm + 0.06f)) continue;
      float d = w.y - (yp - 0.004f); maxd = Mathf.Max(maxd, d); n++; if (amostra.Count < 10 && d > 0.02f) amostra.Add($"({w.x.ToString("F1", I)},{w.z.ToString("F1", I)}) +{d.ToString("F3", I)}");
      w.y = temOrig ? Mathf.Max(yo, yp - 0.004f) : yp - 0.004f; V[i] = Mi.MultiplyPoint3x4(w); }
    var rel = $"pontas (vértice > 8 cm acima do piso e > 6 cm acima dos vizinhos) {n}, máx {maxd:F3} m | " + string.Join(" ", amostra);
    if (ARG != "aplicar" || n == 0) return "MEDIR: " + rel;
    var nm = Object.Instantiate(m); nm.name = "Preenchimento_frestas_T1h"; nm.vertices = V; nm.RecalculateBounds();
    string p0 = "Assets/PipaVerse/Cenario/ReeloCity/MalhaViaria/Preenchimento_frestas_T1h.asset"; if (AssetDatabase.LoadAssetAtPath<Mesh>(p0)) AssetDatabase.DeleteAsset(p0); AssetDatabase.CreateAsset(nm, p0);
    mf.sharedMesh = nm; var mc = fr.GetComponent<MeshCollider>(); if (mc) mc.sharedMesh = nm; EditorUtility.SetDirty(fr); AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(fr.scene);
    return "APLICADO: " + rel + " salva=" + EditorSceneManager.SaveScene(fr.scene); } }
