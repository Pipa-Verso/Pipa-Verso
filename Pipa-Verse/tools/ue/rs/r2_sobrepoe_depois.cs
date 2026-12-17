// [20/10/2026] R2 — SÓ LEITURA (depois de aplicar; ignora as peças R2_): pela MALHA, quais objetos entram no volume da guia nova / sarjeta (n entre -0,30 e 0,165; y < 0,20)
// ao longo das curvas SUL/NORTE da Vila. Lista: objeto, raiz, vértices dentro, n mínimo/máximo, posição.
using UnityEngine; using UnityEditor; using System.Linq; using System.IO; using System.Collections.Generic; using Newtonsoft.Json.Linq;
public static class Script {
  class Cv { public Vector2[] p; public float[] s; public Vector2[] n; public Rect caixa; public float L => s[s.Length - 1]; }
  static bool Proj(Cv c, float x, float z, out float s, out float n, out float d) { s = n = 0; d = 1e9f; if (!c.caixa.Contains(new Vector2(x, z))) return false; var q = new Vector2(x, z);
    for (int i = 0; i + 1 < c.p.Length; i++) { var a = c.p[i]; var ab = c.p[i + 1] - a; float L2 = Mathf.Max(1e-9f, ab.sqrMagnitude); float t = Mathf.Clamp01(Vector2.Dot(q - a, ab) / L2); var pr = a + ab * t; float dd = (q - pr).magnitude;
      if (dd < d) { d = dd; s = c.s[i] + t * Mathf.Sqrt(L2); n = Vector2.Dot(q - pr, c.n[i]); } } return s > 0.01f && s < c.L - 0.01f; }
  static string P(Transform t){ var s=t.name; while(t.parent){t=t.parent; s=t.name+"/"+s;} return s; }
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var js = JObject.Parse(File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_20-10/R2/unity/curvas_unity.json")); var cs = new List<Cv>();
    foreach (var kv in js) { var o = (JObject)kv.Value; var c = new Cv { p = o["p"].Select(a => new Vector2((float)a[0], (float)a[1])).ToArray(), s = o["s"].Select(a => (float)a).ToArray(), n = o["n"].Select(a => new Vector2((float)a[0], (float)a[1])).ToArray() };
      c.caixa = Rect.MinMaxRect(c.p.Min(q => q.x) - 1, c.p.Min(q => q.y) - 1, c.p.Max(q => q.x) + 1, c.p.Max(q => q.y) + 1); cs.Add(c); }
    var sb = new System.Text.StringBuilder(); var ign = new[] { "R2_", "Calcadas", "Asfalto", "Sinalizacao", "Preenchimento_frestas", "Objeto_4_Pedras", "Chao_grama", "Quadras", "Canteiros", "Ilhas", "Calcada_encosto" };
    foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) {
      var b = r.bounds; if (b.min.y > 0.25f || b.size.x > 60 || b.size.z > 60 || b.max.x < -100 || b.min.x > 95 || b.max.z < 45 || b.min.z > 80) continue;
      if (ign.Any(x => r.name.StartsWith(x))) continue;
      Mesh m = null; if (r is SkinnedMeshRenderer sk) { m = new Mesh(); sk.BakeMesh(m, true); } else { var mf = r.GetComponent<MeshFilter>(); if (mf) m = mf.sharedMesh; }
      if (!m) continue; Vector3[] V; if (m.isReadable) { var V0 = m.vertices; var usados = new HashSet<int>(m.triangles); V = usados.Select(i => V0[i]).ToArray(); } else { sb.AppendLine($"ILEGIVEL {P(r.transform)} b={b.min.ToString("F2")}..{b.max.ToString("F2")}"); continue; }
      var M = r.transform.localToWorldMatrix; int k = 0; float nmin = 9, nmax = -9; Vector3 ex = Vector3.zero;
      foreach (var v in V) { var w = M.MultiplyPoint3x4(v); if (w.y > 0.20f) continue; foreach (var c in cs) if (Proj(c, w.x, w.z, out var s, out var n, out var d) && n > -0.30f && n < 0.165f) { k++; nmin = Mathf.Min(nmin, n); nmax = Mathf.Max(nmax, n); ex = w; break; } }
      if (k > 0) { var raiz = r.transform; while (raiz.parent && raiz.parent.parent && !raiz.parent.name.StartsWith("ReeloCity")) raiz = raiz.parent;
        sb.AppendLine($"SOBREPOE {P(r.transform)} | raiz={P(raiz)} pos={raiz.position.ToString("F2")} | {k} vért, n {nmin:F2}..{nmax:F2}, ex {ex.ToString("F2")} | static={r.gameObject.isStatic}"); }
    }
    return sb.Length > 0 ? sb.ToString() : "nenhum objeto entra no volume da guia/sarjeta";
  } }
