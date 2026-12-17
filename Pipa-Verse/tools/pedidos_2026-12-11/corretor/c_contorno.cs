// Pedido 11/12 item 9 (investigação, fora do Play): nos 2 entalhes (281,16;472,18) e (277,30;471,39), as faces a < 0,4 m da malha DERIVADA da guia velha
// (Gerado/PisosCelula/..._Calcadas_t18_parque_2026-12-11_5_9_31) e da Calcada_quadra_21: submalha, faixa de y, normal, e as arestas de borda (de um só triângulo).
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { static readonly Vector2[] P = { new Vector2(281.16f, 472.18f), new Vector2(277.30f, 471.39f) };
  public static string Run() { var md = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/PipaVerse/Gerado/PisosCelula/1e530a5b897c6af4d85a8b2af7cf1f14_Calcadas_t18_parque_2026-12-11_5_9_31.asset");
    var q = GameObject.Find("ReeloCityBairros/Bairro_Centro/Calcada_quadra_21");
    return $"derivada bounds {md.bounds.min}-{md.bounds.max} subs {md.subMeshCount} | " + Ana("DERIV", md, Matrix4x4.identity) + " || " + Ana("Q21", q.GetComponent<MeshFilter>().sharedMesh, q.transform.localToWorldMatrix); }
  static string Ana(string nome, Mesh m, Matrix4x4 W) { var v = m.vertices.Select(p => W.MultiplyPoint3x4(p)).ToArray(); string r = "";
    for (int pi = 0; pi < P.Length; pi++) { var p = P[pi]; r += $"{nome} ponto{pi + 1}: ";
      for (int s = 0; s < m.subMeshCount; s++) { var t = m.GetTriangles(s); var ar = new Dictionary<(int, int), int>(); int n = 0; float y0 = 9, y1 = -9; var tipos = new Dictionary<string, int>();
        for (int i = 0; i < t.Length; i += 3) { var A = v[t[i]]; var B = v[t[i+1]]; var C = v[t[i+2]]; var c = (A + B + C) / 3f; if (new Vector2(c.x - p.x, c.z - p.y).magnitude > 0.4f) continue; n++;
          y0 = Mathf.Min(y0, A.y, B.y, C.y); y1 = Mathf.Max(y1, A.y, B.y, C.y); var nn = Vector3.Cross(B - A, C - A).normalized; string k = nn.y > 0.9f ? "topo" : nn.y < -0.9f ? "baixo" : Mathf.Abs(nn.y) < 0.3f ? "parede" : "inclinada"; tipos[k] = tipos.TryGetValue(k, out var z) ? z + 1 : 1;
          for (int e = 0; e < 3; e++) { int a = t[i + e], b = t[i + (e + 1) % 3]; var key = a < b ? (a, b) : (b, a); ar[key] = ar.TryGetValue(key, out var w) ? w + 1 : 1; } }
        if (n == 0) continue; var borda = ar.Where(kv => kv.Value == 1).Select(kv => (v[kv.Key.Item1], v[kv.Key.Item2])).Where(e => Mathf.Max(e.Item1.y, e.Item2.y) > 0.1f).Take(8);
        r += $"[sub{s} {n} faces y {y0:F3}–{y1:F3} {string.Join(",", tipos.Select(x => x.Key + x.Value))} borda alta: {string.Join(" ", borda.Select(e => $"({e.Item1.x:F2};{e.Item1.y:F2};{e.Item1.z:F2})-({e.Item2.x:F2};{e.Item2.y:F2};{e.Item2.z:F2})"))}] "; } }
    return r; } }
