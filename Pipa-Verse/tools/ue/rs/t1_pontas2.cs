// [20/10/2026] T1 — pontas do tapa-frestas (herdadas de 07/10): triângulos com > 30 cm de desnível cujo vértice alto fica SOLTO no ar
// (nenhum colisor a 12 cm, fora frestas/grama) — ex.: espeto de 0,65 m na calçada do Centro (404,5; 479,75). O vértice desce ao
// mais baixo do triângulo. Laje Nova intacta. ARG medir|aplicar. Salva a cena.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play"; Physics.SyncTransforms();
  var g = GameObject.Find("ReeloCityBairros/MalhaViaria/Preenchimento_frestas"); var mf = g.GetComponent<MeshFilter>(); var m = mf.sharedMesh; var col = g.GetComponent<Collider>();
  var V = m.vertices; var M = g.transform.localToWorldMatrix; var Mi = g.transform.worldToLocalMatrix; var novoY = new Dictionary<long, float>(); var I = System.Globalization.CultureInfo.InvariantCulture;
  long K(Vector3 q) => ((long)Mathf.RoundToInt(q.x * 400) + 4000000) * 10000000L * 10 + ((long)Mathf.RoundToInt(q.z * 400) + 4000000) * 10 + 0 + ((long)Mathf.RoundToInt(q.y * 100)) * 0;
  var am = new List<string>(); var t = m.triangles;
  var rends = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r => r.enabled && r.gameObject.activeInHierarchy && r.gameObject != g && r.bounds.min.y < 2 && r.bounds.size.magnitude < 30 && !r.name.StartsWith("Chao_grama")).Select(r => r.bounds).ToList();
  for (int i = 0; i < t.Length; i += 3) { var w = new[] { M.MultiplyPoint3x4(V[t[i]]), M.MultiplyPoint3x4(V[t[i + 1]]), M.MultiplyPoint3x4(V[t[i + 2]]) }; var c = (w[0] + w[1] + w[2]) / 3;
    if (c.x > -200 && c.x < 180 && c.z > 190 && c.z < 460) continue; float mn = w.Min(p => p.y); if (w.Max(p => p.y) - mn < 0.3f) continue;
    foreach (var p in w) { if (p.y - mn < 0.3f) continue; bool apoio = Physics.OverlapSphere(p, 0.12f).Any(x => x != col && !x.name.StartsWith("Chao_grama") && !x.name.StartsWith("Terreno"));
      if (!apoio) apoio = rends.Any(b => { var bb = b; bb.Expand(0.2f); return bb.Contains(p); }); if (apoio) continue; var k = K(p); if (!novoY.TryGetValue(k, out var y0) || mn < y0) novoY[k] = mn; if (am.Count < 12) am.Add($"({p.x.ToString("F1", I)},{p.y.ToString("F2", I)},{p.z.ToString("F1", I)})->{mn.ToString("F2", I)}"); } }
  int n = 0; for (int i = 0; i < V.Length; i++) { var w = M.MultiplyPoint3x4(V[i]); if (novoY.TryGetValue(K(w), out var y) && w.y > y + 0.25f) { w.y = y; V[i] = Mi.MultiplyPoint3x4(w); n++; } }
  var rel = $"pontas soltas {novoY.Count} (vértices {n}) | " + string.Join(" ", am);
  if ("@ARG@" != "aplicar" || n == 0) return "MEDIR: " + rel;
  var nm = Object.Instantiate(m); nm.name = "Preenchimento_frestas_T1i"; nm.vertices = V; nm.RecalculateBounds(); nm.RecalculateNormals();
  string p0 = "Assets/PipaVerse/Cenario/ReeloCity/MalhaViaria/Preenchimento_frestas_T1i.asset"; if (AssetDatabase.LoadAssetAtPath<Mesh>(p0)) AssetDatabase.DeleteAsset(p0); AssetDatabase.CreateAsset(nm, p0);
  mf.sharedMesh = nm; var mc = g.GetComponent<MeshCollider>(); if (mc) mc.sharedMesh = nm; EditorUtility.SetDirty(g); AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(g.scene);
  return "APLICADO: " + rel + " salva=" + EditorSceneManager.SaveScene(g.scene); } }
