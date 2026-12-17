// 17/10/2026 (lojas_casas, pista de skate): SÓ LÊ. Grade de 2 m nos 3 bairros: raycast de cima (colisor do topo e altura),
// NavMesh perto, e o maior Renderer "não chão" que cobre a célula. Grava tools/lojas_rodas/casas/grade_<bairro>.txt
using UnityEngine; using UnityEditor; using UnityEngine.AI; using System.Text; using System.Linq; using System.Collections.Generic; using System.IO;
public static class Script {
  const string P = "D:/Pipa Verse/Pipa-Verse/tools/lojas_rodas/casas/";
  static string Cam(Transform t, int n) { var l = new List<string>(); while (t) { l.Insert(0, t.name); t = t.parent; } return string.Join("/", l.Take(n)) + (l.Count > n ? "/../" + l.Last() : ""); }
  static readonly string[] CHAO = { "Asfalto", "Calcada", "Chao", "Patamar", "Piso", "Canteiro", "Quadras_novas_lotes", "Lotes_", "Pracas_novas", "Sinaliz", "Preench", "Faixas", "Ilhas", "Grama", "Rampa_muros", "Vila_Rua", "Terreno", "Bueiro", "ChaoIrregular" };
  static bool EhChao(Renderer r) { var c = Cam(r.transform, 12); return CHAO.Any(k => c.Contains(k)); }
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var regs = new (string n, float x0, float x1, float z0, float z1)[] { ("vila", -115, 170, -120, 100), ("laje_nova", -190, 170, 200, 445), ("centro", 198, 545, 203, 540) };
    // renderers que não são chão (ignorando NPCs, fauna, céu) com caixa
    var obs = new List<(Bounds b, string n)>();
    foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) {
      if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue; var raiz = r.transform.root.name;
      if (raiz.StartsWith("FaunaCidade") || raiz.StartsWith("Moradores") || raiz.StartsWith("Jogador") || raiz.StartsWith("Camera") || raiz.StartsWith("Interiores") || raiz.StartsWith("UI")) continue;
      var b = r.bounds; if (b.size.x > 80 || b.size.z > 80) continue; if (b.size.y < 0.25f) continue; if (EhChao(r)) continue;
      obs.Add((b, Cam(r.transform, 4)));
    }
    var res = new StringBuilder();
    foreach (var g in regs) {
      var sb = new StringBuilder(); var nomes = new Dictionary<string, int>(); int Id(string s) { if (!nomes.TryGetValue(s, out var i)) { i = nomes.Count; nomes[s] = i; } return i; }
      int nx = Mathf.RoundToInt((g.x1 - g.x0) / 2f) + 1, nz = Mathf.RoundToInt((g.z1 - g.z0) / 2f) + 1;
      var TY = new float[nx, nz]; var TOP = new int[nx, nz]; var NAV = new bool[nx, nz];
      for (int i = 0; i < nx; i++) for (int k = 0; k < nz; k++) { float x = g.x0 + 2 * i, z = g.z0 + 2 * k;
        var hs = Physics.RaycastAll(new Vector3(x, 150f, z), Vector3.down, 300f, ~0, QueryTriggerInteraction.Ignore);
        string top = "-"; float ty = -999; if (hs.Length > 0) { var h = hs.OrderByDescending(q => q.point.y).First(); top = Cam(h.collider.transform, 4); ty = h.point.y; }
        TY[i, k] = ty; TOP[i, k] = Id(top); NAV[i, k] = NavMesh.SamplePosition(new Vector3(x, ty, z), out var nh, 0.6f, NavMesh.AllAreas); }
      var OB = new int[nx, nz]; var OY = new float[nx, nz]; for (int i = 0; i < nx; i++) for (int k = 0; k < nz; k++) { OB[i, k] = -1; OY[i, k] = -999; }
      foreach (var o in obs) {
        int i0 = Mathf.CeilToInt((o.b.min.x - g.x0) / 2f), i1 = Mathf.FloorToInt((o.b.max.x - g.x0) / 2f), k0 = Mathf.CeilToInt((o.b.min.z - g.z0) / 2f), k1 = Mathf.FloorToInt((o.b.max.z - g.z0) / 2f);
        if (i1 < 0 || k1 < 0 || i0 >= nx || k0 >= nz) continue; int id = -2;
        for (int i = Mathf.Max(0, i0); i <= Mathf.Min(nx - 1, i1); i++) for (int k = Mathf.Max(0, k0); k <= Mathf.Min(nz - 1, k1); k++)
          if (o.b.max.y > TY[i, k] + 0.3f && o.b.min.y < TY[i, k] + 6f && o.b.max.y > OY[i, k]) { if (id == -2) id = Id(o.n); OY[i, k] = o.b.max.y; OB[i, k] = id; }
      }
      for (int i = 0; i < nx; i++) for (int k = 0; k < nz; k++) sb.Append($"{g.x0 + 2 * i:F0} {g.z0 + 2 * k:F0} {TY[i, k]:F2} {(NAV[i, k] ? 1 : 0)} {TOP[i, k]} {OB[i, k]}\n");
      var cab = new StringBuilder("#nomes\n"); foreach (var kv in nomes.OrderBy(k => k.Value)) cab.Append($"{kv.Value}\t{kv.Key}\n"); cab.Append("#grade x z y nav topo obst\n");
      File.WriteAllText(P + "grade_" + g.n + ".txt", cab.ToString() + sb.ToString()); res.Append($"{g.n}: {nomes.Count} nomes; ");
    }
    return res.ToString() + $" obst={obs.Count}";
  }
}
