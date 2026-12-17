// T1: peças baixas (guias/pedras soltas, altura ≤ 0,3 m, fina) em cima da calçada nova da MalhaViaria — lista (medir) ou apaga (aplicar)
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() { if (EditorApplication.isPlaying) return "em Play"; Physics.SyncTransforms(); var s = ""; var apagar = new List<GameObject>();
  var mv = GameObject.Find("ReeloCityBairros/MalhaViaria").transform;
  foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) { if (!r.enabled || !r.gameObject.activeInHierarchy || r.transform.IsChildOf(mv)) continue; var b = r.bounds;
    if (b.size.y > 0.3f || b.max.y > 0.45f || b.min.y < -0.2f || Mathf.Min(b.size.x, b.size.z) > 0.6f || Mathf.Max(b.size.x, b.size.z) < 1.5f) continue;
    if (!(r.name.Contains("Pedras") || r.name.Contains("Guia") || r.name.Contains("guia"))) continue;
    // quanto do comprimento está em cima da calçada da MalhaViaria
    int sobre = 0, tot = 0; bool lx = b.size.x > b.size.z;
    for (float t = 0.05f; t < 1f; t += 0.1f) { var p = lx ? new Vector3(Mathf.Lerp(b.min.x, b.max.x, t), 1, b.center.z) : new Vector3(b.center.x, 1, Mathf.Lerp(b.min.z, b.max.z, t)); tot++;
      foreach (var dz in new[] { -0.35f, 0.35f }) { var q = p + (lx ? new Vector3(0, 0, dz) : new Vector3(dz, 0, 0)); bool a = Physics.RaycastAll(q, Vector3.down, 2f).Any(h => h.collider.transform.IsChildOf(mv) && h.collider.name.StartsWith("Calcada") && h.point.y > b.min.y - 0.02f); if (!a) goto prox; } sobre++; prox:; }
    string cam = r.name; for (var p2 = r.transform.parent; p2; p2 = p2.parent) cam = p2.name + "/" + cam;
    s += $"{cam} c={b.center} sz={b.size} calçada dos dois lados {sobre}/{tot}\n"; if (sobre >= tot * 0.7f) apagar.Add(r.gameObject); }
  if ("@ARG@" != "aplicar") return "MEDIR (apagaria " + apagar.Count + "):\n" + s;
  foreach (var g in apagar) Object.DestroyImmediate(g); var cena = mv.gameObject.scene; EditorSceneManager.MarkSceneDirty(cena);
  return $"APAGADOS {apagar.Count}:\n" + s + " salva=" + EditorSceneManager.SaveScene(cena); } }
