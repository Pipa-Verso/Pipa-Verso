// T04_muros v4 (21/10/2026, depois da correção) — varredura TRIÂNGULO POR TRIÂNGULO de todas as malhas da cena (inclusive malhas combinadas).
// Agrupa os triângulos verticais em painéis (mesmo plano + ligados por vértice), mede comprimento/altura/espessura (painel
// paralelo de normal oposta) e testa colisão com raios atravessando o painel em até 5 pontos que caem DENTRO dos triângulos.
// Saída: tools/agentes_21-10/T04_muros/varredura_v4.txt   (só leitura, não grava nada na cena)
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script {
  class Painel { public Vector3 n; public float off, t0, t1, y0, y1, area; public List<int> tris = new List<int>(); public int sub; public float esp = -1; }
  class Cache { public Vector3[] v; public int[] t; public int[] sub; public List<Painel> ps; }
  static Dictionary<Mesh, Cache> cache = new Dictionary<Mesh, Cache>();
  static string P(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
  static int Find(Dictionary<int, int> p, int i) { if (!p.ContainsKey(i)) { p[i] = i; return i; } while (p[i] != i) { p[i] = p[p[i]]; i = p[i]; } return i; }
  static Cache Decompor(Mesh m) {
    if (cache.TryGetValue(m, out var c)) return c;
    c = new Cache(); cache[m] = c; c.ps = new List<Painel>();
    try { c.v = m.vertices; } catch { c.v = null; return c; }
    if (c.v == null || c.v.Length == 0) return c;
    var tl = new List<int>(); var sl = new List<int>();
    for (int s = 0; s < m.subMeshCount; s++) { if (m.GetTopology(s) != MeshTopology.Triangles) continue; var tt = m.GetTriangles(s); tl.AddRange(tt); for (int k = 0; k < tt.Length / 3; k++) sl.Add(s); }
    c.t = tl.ToArray(); c.sub = sl.ToArray();
    // vértices soldados (1 mm)
    var solda = new Dictionary<Vector3Int, int>(); var vid = new int[c.v.Length];
    for (int i = 0; i < c.v.Length; i++) { var k = Vector3Int.RoundToInt(c.v[i] * 1000f); if (!solda.TryGetValue(k, out var id)) { id = solda.Count; solda[k] = id; } vid[i] = id; }
    var grupos = new Dictionary<(int, int), List<int>>();
    int nt = c.t.Length / 3;
    for (int i = 0; i < nt; i++) {
      var a = c.v[c.t[3 * i]]; var b = c.v[c.t[3 * i + 1]]; var d = c.v[c.t[3 * i + 2]];
      var cr = Vector3.Cross(b - a, d - a); float ar = cr.magnitude * 0.5f; if (ar < 1e-5f) continue; var n = cr.normalized;
      if (Mathf.Abs(n.y) > 0.2f) continue;
      var hn = new Vector3(n.x, 0, n.z).normalized; int ang = Mathf.RoundToInt(Mathf.Atan2(hn.z, hn.x) * Mathf.Rad2Deg / 2f);
      int off = Mathf.RoundToInt(Vector3.Dot(hn, a) / 0.02f);
      var key = (ang, off); if (!grupos.TryGetValue(key, out var l)) grupos[key] = l = new List<int>(); l.Add(i);
    }
    foreach (var g in grupos) { var par = new Dictionary<int, int>();
      foreach (var i in g.Value) { int r0 = Find(par, vid[c.t[3 * i]]); int r1 = Find(par, vid[c.t[3 * i + 1]]); int r2 = Find(par, vid[c.t[3 * i + 2]]); par[r1] = r0; par[Find(par, r2)] = r0; }
      var comp = new Dictionary<int, Painel>();
      foreach (var i in g.Value) {
        int r = Find(par, vid[c.t[3 * i]]);
        if (!comp.TryGetValue(r, out var p)) { var a0 = c.v[c.t[3 * i]]; var cr = Vector3.Cross(c.v[c.t[3 * i + 1]] - a0, c.v[c.t[3 * i + 2]] - a0); var hn = new Vector3(cr.x, 0, cr.z).normalized;
          p = new Painel { n = hn, off = Vector3.Dot(hn, a0), t0 = 1e9f, t1 = -1e9f, y0 = 1e9f, y1 = -1e9f, sub = c.sub[i] }; comp[r] = p; c.ps.Add(p); }
        p.tris.Add(i); var tg = new Vector3(-p.n.z, 0, p.n.x);
        for (int k = 0; k < 3; k++) { var q = c.v[c.t[3 * i + k]]; float tt = Vector3.Dot(q, tg); p.t0 = Mathf.Min(p.t0, tt); p.t1 = Mathf.Max(p.t1, tt); p.y0 = Mathf.Min(p.y0, q.y); p.y1 = Mathf.Max(p.y1, q.y); }
        var a = c.v[c.t[3 * i]]; p.area += Vector3.Cross(c.v[c.t[3 * i + 1]] - a, c.v[c.t[3 * i + 2]] - a).magnitude * 0.5f;
      }
    }
    // espessura: painel paralelo de normal oposta, sobreposto, mais perto (até 0,6 m); sem par = 0 (plano solto)
    foreach (var p in c.ps) {
      float best = 9; var tg = new Vector3(-p.n.z, 0, p.n.x);
      foreach (var q in c.ps) {
        if (q == p || Vector3.Dot(q.n, p.n) > -0.99f) continue;
        float d = p.off + q.off; // q.n = -p.n: distância entre planos = off_p - (-off_q)
        d = Mathf.Abs(d); if (d > 0.6f) continue;
        float qt0 = -q.t1, qt1 = -q.t0; // tangente invertida
        if (Mathf.Min(p.t1, qt1) - Mathf.Max(p.t0, qt0) < 0.1f || Mathf.Min(p.y1, q.y1) - Mathf.Max(p.y0, q.y0) < 0.1f) continue;
        best = Mathf.Min(best, d);
      }
      p.esp = best > 8 ? 0 : best;
    }
    return c;
  }
  static bool DentroTri(Vector2 p, Vector2 a, Vector2 b, Vector2 c) {
    float d1 = (p.x - b.x) * (a.y - b.y) - (a.x - b.x) * (p.y - b.y), d2 = (p.x - c.x) * (b.y - c.y) - (b.x - c.x) * (p.y - c.y), d3 = (p.x - a.x) * (c.y - a.y) - (c.x - a.x) * (p.y - a.y);
    bool neg = d1 < 0 || d2 < 0 || d3 < 0, pos = d1 > 0 || d2 > 0 || d3 > 0; return !(neg && pos); }

  public static string Run() {
    if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "ABORTADO";
    Physics.SyncTransforms(); var t0 = System.Diagnostics.Stopwatch.StartNew();
    var sb = new System.Text.StringBuilder(); var resumo = new Dictionary<string, (int n, float comp)>();
    int nMf = 0, nIleg = 0, nPain = 0, nTestados = 0; var ileg = new HashSet<string>();
    var achados = new List<(string obj, string mat, Vector3 c, float L, float h, float esp, Vector3 n, int ok, int tot, float yb)>();
    foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) {
      var r = mf.GetComponent<MeshRenderer>(); var m = mf.sharedMesh; if (!r || !r.enabled || !m) continue;
      var nome = mf.name; if (nome.EndsWith("LOD1") || nome.EndsWith("LOD2") || nome.EndsWith("LOD3") || nome.Contains("_LOD1") || nome.Contains("_LOD2")) continue;
      var path = P(mf.transform); if (path.StartsWith("Moradores") || path.Contains("/Moradores") || mf.GetComponentInParent<Animator>() != null) continue;
      if (r.bounds.size.y < 0.3f) continue;
      nMf++; var c = Decompor(m); if (c.v == null) { nIleg++; ileg.Add(m.name); continue; }
      var M = mf.transform.localToWorldMatrix;
      foreach (var p in c.ps) {
        nPain++;
        // medidas no mundo
        var tg = new Vector3(-p.n.z, 0, p.n.x);
        var wn = M.MultiplyVector(p.n); if (Mathf.Abs(wn.normalized.y) > 0.2f) continue; wn = new Vector3(wn.x, 0, wn.z).normalized;
        var sc = mf.transform.lossyScale; float L = (p.t1 - p.t0) * Mathf.Abs(Vector3.Dot(sc, new Vector3(Mathf.Abs(tg.x), 0, Mathf.Abs(tg.z)))), h = (p.y1 - p.y0) * Mathf.Abs(sc.y);
        if (h < 0.3f || h > 4.5f || L < 0.8f) continue;
        // pontos de teste (dentro dos triângulos), meia altura e 1/3
        var pts = new List<Vector3>();
        foreach (float fy in new[] { 0.5f, 0.3f }) foreach (float ft in new[] { 0.1f, 0.3f, 0.5f, 0.7f, 0.9f }) {
          float tt = Mathf.Lerp(p.t0, p.t1, ft), yy = Mathf.Lerp(p.y0, p.y1, fy); var q2 = new Vector2(tt, yy);
          foreach (var i in p.tris) { var a = c.v[c.t[3 * i]]; var b = c.v[c.t[3 * i + 1]]; var d = c.v[c.t[3 * i + 2]];
            if (DentroTri(q2, new Vector2(Vector3.Dot(a, tg), a.y), new Vector2(Vector3.Dot(b, tg), b.y), new Vector2(Vector3.Dot(d, tg), d.y))) { pts.Add(M.MultiplyPoint3x4(p.n * p.off + tg * tt + Vector3.up * yy)); break; } }
          if (pts.Count >= 5) break; }
        if (pts.Count == 0) continue;
        nTestados++; int bloq = 0; float espW = p.esp * Mathf.Abs(Vector3.Dot(sc, new Vector3(Mathf.Abs(p.n.x), 0, Mathf.Abs(p.n.z))));
        foreach (var q in pts) {
          // atravessa: de 0,35 m na frente até 0,35 m + espessura atrás, nos dois sentidos
          float span = 0.7f + espW; var a0 = q + wn * 0.35f; var b0 = q - wn * (0.35f + espW);
          if (Physics.Raycast(a0, -wn, span, ~0, QueryTriggerInteraction.Ignore) || Physics.Raycast(b0, wn, span, ~0, QueryTriggerInteraction.Ignore)) bloq++; }
        if (bloq * 2 >= pts.Count) continue;
        var wc = M.MultiplyPoint3x4(p.n * p.off + tg * (p.t0 + p.t1) / 2 + Vector3.up * (p.y0 + p.y1) / 2);
        var mats = r.sharedMaterials; var mat = p.sub < mats.Length && mats[p.sub] ? mats[p.sub].name : "?";
        achados.Add((path, mat, wc, L, h, espW, wn, bloq, pts.Count, M.MultiplyPoint3x4(new Vector3(0, p.y0, 0)).y));
      }
    }
    // grupo = bairro/objeto (3 níveis)
    foreach (var a in achados) { var g = string.Join("/", a.obj.Split('/').Take(3)); var e = resumo.TryGetValue(g, out var x) ? x : (n: 0, comp: 0f); resumo[g] = (e.n + 1, e.comp + a.L); }
    sb.AppendLine($"VARREDURA por triângulo: {nMf} malhas visíveis (sem LOD1/2, sem personagens), {nIleg} ilegíveis ({string.Join(", ", ileg.Take(40))}), {nPain} painéis verticais, {nTestados} testados (h 0,3..4,5 m, comp ≥ 0,8 m), {achados.Count} SEM colisão; {t0.Elapsed.TotalSeconds:F0} s");
    sb.AppendLine("== resumo por grupo (painéis sem colisão, comprimento somado)");
    foreach (var kv in resumo.OrderByDescending(k => k.Value.n)) sb.AppendLine($"{kv.Value.n,5} {kv.Value.comp,8:F1} m  {kv.Key}");
    sb.AppendLine("== matéria (material: painéis)");
    foreach (var g in achados.GroupBy(a => a.mat).OrderByDescending(g => g.Count())) sb.AppendLine($"{g.Count(),5} {g.Key}");
    sb.AppendLine("== lista (obj | material | centro | comprimento × altura | espessura | normal | raios bloqueados/total)");
    foreach (var a in achados.OrderBy(a => a.obj)) sb.AppendLine($"{a.obj} | {a.mat} | {a.c.ToString("F2")} | {a.L:F2} x {a.h:F2} | esp={a.esp:F3} | n={a.n.ToString("F2")} | {a.ok}/{a.tot}");
    // classificação de TUDO o que ficou sem colisão
    System.Func<(string obj, string mat, Vector3 c, float L, float h, float esp, Vector3 n, int ok, int tot, float yb), string> Classe = (a) => {
      var m = a.mat; var o = a.obj;
      if (System.Text.RegularExpressions.Regex.IsMatch(m, "Tronco|Folha|folha|Palm|Copa|Arvore|mata_|Planta|aquatica")) return "vegetação (folhas/troncos/arbustos, atravessável de propósito)";
      if (System.Text.RegularExpressions.Regex.IsMatch(m, "Glass|glass|Vidro|Translucent")) return "vidro de janela/vitrine (a parede/caixilho em volta tem colisor)";
      if (o.StartsWith("ModelosCenario/carro_")) return "interior/peça de veículo (o carro tem colisor próprio)";
      if (System.Text.RegularExpressions.Regex.IsMatch(m, "Sofa|couch|seat|Bandeirola|Foto_|Placa_|Moldura|Cabo_")) return "móvel/quadro/bandeirola/cabo (decoração)";
      if (System.Text.RegularExpressions.Regex.IsMatch(m, "CF_Madeira|CF_Fibrocimento|Tanque")) return "cobertura de telhado/caixa d'água no alto (não é muro)";
      if (System.Text.RegularExpressions.Regex.IsMatch(m, "EN_Aco|SE_Faixa")) return "estrutura metálica/placa da subestação (equipamento)";
      if (m.Contains("_acm") && a.c.y > 2.8f) return "letreiro/painel de fachada acima de 2,8 m";
      return "OUTRO — conferir"; };
    sb.AppendLine("== classificação dos painéis sem colisão");
    foreach (var g in achados.GroupBy(a => Classe(a)).OrderByDescending(g => g.Count())) sb.AppendLine($"{g.Count(),6}  {g.Key}");
    sb.AppendLine("== OUTRO (lista completa)");
    foreach (var a in achados.Where(a => Classe(a).StartsWith("OUTRO"))) sb.AppendLine($"{a.obj} | {a.mat} | {a.c.ToString("F2")} | {a.L:F2} x {a.h:F2} | esp={a.esp:F3} | {a.ok}/{a.tot}");
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_21-10/T04_muros/varredura_v4.txt", sb.ToString());
    var tx = sb.ToString(); int k0 = tx.IndexOf("== classificação"); return tx.Substring(0, Mathf.Min(tx.Length, 600)) + System.Environment.NewLine + (k0 >= 0 ? tx.Substring(k0, Mathf.Min(tx.Length - k0, 6000)) : "");
  }
}
