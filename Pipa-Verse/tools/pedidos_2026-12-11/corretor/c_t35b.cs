// Pedido 11/12 item 6: resumo da T35_Base_Cerca em faixas de x de 1 m: z mínimo do que fica na frente do muro, por altura (mureta y>15,26 / topo 15,25 / lado), e o que há de cerca/balaustrada perto
using UnityEngine; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script { public static string Run() { var sb = new StringBuilder();
  var g = GameObject.Find("ReeloCityBairros/Bairro_LajeNova/T35_Base_Cerca"); var m = g.GetComponent<MeshFilter>().sharedMesh; var W = g.transform.localToWorldMatrix; var v = m.vertices.Select(p => W.MultiplyPoint3x4(p)).ToArray();
  var faixas = new SortedDictionary<int, float[]>();
  for (int s = 0; s < m.subMeshCount; s++) { var t = m.GetTriangles(s); for (int i = 0; i < t.Length; i += 3) { var c = (v[t[i]] + v[t[i+1]] + v[t[i+2]]) / 3f; if (c.z > 371.5f) continue; int fx = Mathf.FloorToInt(c.x);
    if (!faixas.TryGetValue(fx, out var f)) faixas[fx] = f = new[]{ 999f, 999f, 999f, 0f, 99f };
    int q = c.y > 15.26f ? 0 : c.y > 15.24f ? 1 : 2; f[q] = Mathf.Min(f[q], c.z); f[3]++; f[4] = Mathf.Min(f[4], c.y); } }
  foreach (var kv in faixas) sb.Append($"x{kv.Key}: mureta z≥{kv.Value[0]:F2} topo z≥{kv.Value[1]:F2} lado z≥{kv.Value[2]:F2} yMin {kv.Value[4]:F2} n{kv.Value[3]}\n");
  foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) { var b = r.bounds; if (b.max.z < 368.5f || b.min.z > 371.5f || b.max.x < -90 || b.min.x > -55 || b.max.y < 14.5f || b.min.y > 17f) continue; if (r.name.Contains("T35_Base") || r.name.Contains("Laje_Principal")) continue; sb.Append($"perto: {r.name} min={b.min:F2} max={b.max:F2}\n"); }
  return sb.ToString(); } }
