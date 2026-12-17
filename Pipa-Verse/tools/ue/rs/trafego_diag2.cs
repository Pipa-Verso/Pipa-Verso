// [09/10/2026] Diagnóstico (só leitura): objetos parados com cara de carro (nome) e o que tem colisor em cima das faixas.
using UnityEngine; using UnityEditor; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script {
  static readonly string[] Nomes = { "carro", "car", "fusca", "kia", "chevette", "onibus", "ônibus", "bus", "vehicle", "veiculo", "kombi", "moto", "caminh", "truck", "van" };
  public static string Run() {
    if (!EditorApplication.isPlaying) return "fora do Play";
    var sb = new StringBuilder(); var tr = PipaVerse.TrafegoCidade.Instancia; if (tr == null) return "sem trafego";
    var lanes = tr.faixas.Concat(tr.conexoes).ToList();
    float DistFaixa(Vector3 p) { float best = 99f; var q = new Vector2(p.x, p.z);
      foreach (var f in lanes) for (int i = 1; i < f.p.Length; i++) { var a = new Vector2(f.p[i-1].x, f.p[i-1].z); var bb = new Vector2(f.p[i].x, f.p[i].z); var ab = bb - a;
        float t = Mathf.Clamp01(Vector2.Dot(q - a, ab) / Mathf.Max(1e-4f, ab.sqrMagnitude)); best = Mathf.Min(best, (a + ab * t - q).magnitude); } return best; }
    var trafRoot = tr.transform;
    var vistos = new HashSet<Transform>(); var porRaiz = new Dictionary<string, int>(); int perto = 0; var ex = new List<string>();
    foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) {
      var t = r.transform; if (t.IsChildOf(trafRoot)) continue;
      // sobe até o primeiro ancestral com nome de veículo
      Transform v = null; for (var a = t; a != null; a = a.parent) { var n = a.name.ToLowerInvariant(); if (Nomes.Any(k => n.StartsWith(k) || n.Contains("_" + k) || n.Contains(k + "_"))) { v = a; } }
      if (v == null || !vistos.Add(v)) continue;
      var rs = v.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var rr in rs) b.Encapsulate(rr.bounds);
      if (b.size.magnitude < 2f || b.size.magnitude > 20f) continue;
      string raiz = v.root.name; porRaiz[raiz] = porRaiz.TryGetValue(raiz, out var c) ? c + 1 : 1;
      float d = DistFaixa(b.center);
      if (d < Mathf.Max(b.extents.x, b.extents.z) + 1.0f) { perto++; if (ex.Count < 15) ex.Add($"{Caminho(v)} d={d:F1} tam={b.size} cols={v.GetComponentsInChildren<Collider>().Length} static={v.gameObject.isStatic}"); }
    }
    sb.AppendLine("veículos parados por raiz: " + string.Join("; ", porRaiz.Select(k => k.Key + "=" + k.Value)));
    sb.AppendLine($"parados com a carroceria a ≤1 m da linha de uma faixa: {perto}"); foreach (var e in ex) sb.AppendLine("  " + e);
    // motoristas parados há tempo / sobrepostos entre si
    var ms = tr.Motoristas.Where(x => x != null).ToList(); int sobre = 0; var exs = new List<string>();
    for (int i = 0; i < ms.Count; i++) for (int k = i + 1; k < ms.Count; k++) { var d = ms[i].pos - ms[k].pos; d.y = 0; if (d.magnitude < 2.5f) { sobre++; if (exs.Count < 6) exs.Add($"{ms[i].name} x {ms[k].name} {d.magnitude:F2} m v={ms[i].v:F1}/{ms[k].v:F1}"); } }
    sb.AppendLine($"pares de carros em movimento um dentro do outro (<2,5 m): {sobre}"); foreach (var e in exs) sb.AppendLine("  " + e);
    return sb.ToString();
  }
  static string Caminho(Transform t) { var s = t.name; for (var a = t.parent; a != null; a = a.parent) s = a.name + "/" + s; return s.Length > 110 ? "…" + s.Substring(s.Length - 110) : s; }
}
