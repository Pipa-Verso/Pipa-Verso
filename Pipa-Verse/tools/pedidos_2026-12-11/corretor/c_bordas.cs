// ARG "caminho;x0;x1;z0;z1": arestas de borda (de um só triângulo) do objeto dentro da caixa, em mundo, com y
using UnityEngine; using System.Linq; using System.Collections.Generic; using System.Globalization;
public static class Script { public static string Run() { var ci = CultureInfo.InvariantCulture; var a = "@ARG@".Split(';'); var g = GameObject.Find(a[0]); if (!g) return "sem";
  float x0 = float.Parse(a[1], ci), x1 = float.Parse(a[2], ci), z0 = float.Parse(a[3], ci), z1 = float.Parse(a[4], ci);
  var m = g.GetComponent<MeshFilter>().sharedMesh; var W = g.transform.localToWorldMatrix; var w = m.vertices.Select(p => W.MultiplyPoint3x4(p)).ToArray(); var tr = m.triangles;
  string K(Vector3 p) => $"{p.x:F3},{p.y:F3},{p.z:F3}"; var cnt = new Dictionary<string,int>(); var ar = new Dictionary<string,(Vector3,Vector3)>();
  for (int i = 0; i < tr.Length; i += 3) for (int k = 0; k < 3; k++) { var p = w[tr[i+k]]; var q = w[tr[i+(k+1)%3]]; var s = string.CompareOrdinal(K(p), K(q)) < 0 ? K(p)+"|"+K(q) : K(q)+"|"+K(p); cnt[s] = cnt.TryGetValue(s, out var c) ? c + 1 : 1; ar[s] = (p, q); }
  var sb = new System.Text.StringBuilder(); int n = 0;
  foreach (var kv in cnt) if (kv.Value == 1) { var (p, q) = ar[kv.Key]; var mid = (p + q) / 2; if (mid.x < x0 || mid.x > x1 || mid.z < z0 || mid.z > z1) continue; if (++n > 60) break; sb.Append($"({p.x:F2},{p.y:F2},{p.z:F2})-({q.x:F2},{q.y:F2},{q.z:F2}); "); }
  return n + ": " + sb; } }
