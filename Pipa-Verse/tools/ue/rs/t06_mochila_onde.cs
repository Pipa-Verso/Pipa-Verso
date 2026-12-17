// 06/12 teste item 6 (só lê): onde ficam os vértices da mochila ainda dentro da camada de fora (malha, posição no corpo, peça)
using UnityEngine; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play";
  var j = PipaVerse.Jogador.Atual; var bag = j.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name.StartsWith("roupa_genies_mochila")); if (!bag) return "sem";
  var raiz = bag.parent; var mont = raiz.GetComponentInParent<PipaVerse.AvatarProprio.AvatarMontado>(); var tmp = new Mesh();
  var pele = new List<(Vector3 p, Vector3 n)>(); var tec = new List<(Vector3 p, Vector3 n, string s)>();
  foreach (var s in raiz.GetComponentsInChildren<SkinnedMeshRenderer>(false)) { if (s.transform.IsChildOf(bag)) continue; mont.papeis.TryGetValue(s, out var pa);
    bool roupa = pa == "roupa"; for (var t = s.transform; !roupa && t && t != raiz; t = t.parent) if (t.name.StartsWith("roupa_genies_") && !t.name.Contains("mochila")) roupa = true;
    if (pa != "pele" && !roupa) continue; s.BakeMesh(tmp, false); var m = s.transform.localToWorldMatrix; var v = tmp.vertices; var n = tmp.normals;
    for (int i = 0; i < v.Length; i++) { var P = m.MultiplyPoint3x4(v[i]); var N = m.MultiplyVector(n[i]).normalized; if (pa == "pele") pele.Add((P, N)); else tec.Add((P, N, s.name)); } }
  var fora = tec.Where(t => { float b = 0.0144f; int bi = -1; for (int i = 0; i < pele.Count; i++) { float d = (pele[i].p - t.p).sqrMagnitude; if (d < b) { b = d; bi = i; } } return bi < 0 || Vector3.Dot(t.n, pele[bi].n) >= 0.2f; }).ToList();
  var res = new Dictionary<string, int>(); var ex = new List<string>();
  foreach (var s in bag.GetComponentsInChildren<SkinnedMeshRenderer>(true)) { s.BakeMesh(tmp, false); var m = s.transform.localToWorldMatrix;
    foreach (var v0 in tmp.vertices) { var p = m.MultiplyPoint3x4(v0); float b = 0.0036f; int bi = -1; for (int i = 0; i < fora.Count; i++) { float d = (fora[i].p - p).sqrMagnitude; if (d < b) { b = d; bi = i; } }
      if (bi < 0) continue; float sd = Vector3.Dot(p - fora[bi].p, fora[bi].n); if (sd >= 0f) continue;
      var lp = j.transform.InverseTransformPoint(p); string reg = $"{s.name}|{fora[bi].s}|y{Mathf.Round(lp.y * 10f) / 10f}|x{(lp.x > 0.08f ? "dir" : lp.x < -0.08f ? "esq" : "meio")}|z{(lp.z < -0.05f ? "costas" : lp.z > 0.05f ? "frente" : "lado")}";
      res[reg] = res.TryGetValue(reg, out var c) ? c + 1 : 1; if (ex.Count < 4) ex.Add($"sd={sd * 1000f:0.0}mm dist={Mathf.Sqrt(b) * 1000f:0}mm"); } }
  Object.Destroy(tmp); return string.Join(" ; ", res.OrderByDescending(k => k.Value).Take(12).Select(k => k.Value + "x " + k.Key)) + " ## " + string.Join(", ", ex);
} }
