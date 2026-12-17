// 05/11/2026 agente Z (casas-suspeitas) — SÓ LEITURA. Varre TODAS as casas/prédios/barracões da ReeloCity e mede o vão real
// entre a MALHA da base (LOD0 de perto, contorno do PÉ do corpo — células de 0,5 m cuja face mais baixa está a ≤ 0,6 m da
// base da unidade; beiral/marquise/varanda alta ficam de fora) e a superfície mais alta de QUALQUER outra malha visível embaixo
// (chão, calçada, grama, patamar, muro, arrimo, laje do vizinho), por interseção raio×triângulo; mais o raio nos colisores.
// Unidades: regras em tools/agentes_2026-11-05/Z_casas/unidades.txt, uma por linha:
//   <caminho do pai>|<regex do nome do filho>|<regex de agrupamento (grupo 1 = chave) ou vazio>
// Saída: Z_casas/varredura.jsonl (+ resumo). Uso: bash rs.sh z_varrer.cs 900 (fora do Play).
using UnityEngine; using System.Text; using System.Linq; using System.Collections.Generic; using System.Text.RegularExpressions;
public static class Script {
  const string DIR = "D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-05/Z_casas/";
  static string F(float v) => v.ToString("F3", System.Globalization.CultureInfo.InvariantCulture);
  static string Q(string s) => "\"" + s.Replace("\\", "/").Replace("\"", "'") + "\"";
  static bool EhLodNome(Transform t) { for (int k = 0; k < 4 && t; k++, t = t.parent) if (t.name.Contains("LOD1") || t.name.Contains("LOD2") || t.name.Contains("_LOD") || t.name == "Longe") return true; return false; }
  static string Caminho(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
  class Unid { public string nome, grupo; public List<Transform> ts = new List<Transform>(); }
  public static string Run() {
    if (UnityEditor.EditorApplication.isPlaying) return "ERRO: em Play";
    var t0 = System.DateTime.Now; var ci = System.Globalization.CultureInfo.InvariantCulture;
    string filtro = System.IO.File.Exists(DIR + "filtro.txt") ? System.IO.File.ReadAllText(DIR + "filtro.txt").Trim() : "";
    // ---------- unidades ----------
    var unids = new List<Unid>(); var global = new Dictionary<string, Unid>();
    foreach (var linha in System.IO.File.ReadAllLines(DIR + "unidades.txt")) {
      var l = linha.Trim(); if (l.Length == 0 || l.StartsWith("#")) continue; var p = l.Split(new[] { " ~ " }, System.StringSplitOptions.None);
      var pai = GameObject.Find(p[0]); if (!pai) { continue; }
      var rx = new Regex(p[1]); Regex rg = p.Length > 2 && p[2].Length > 0 ? new Regex(p[2]) : null;
      string pref = p.Length > 3 ? p[3] : null; var porChave = pref != null && pref.Length > 0 ? global : new Dictionary<string, Unid>();
      foreach (Transform c in pai.transform) {
        if (!c.gameObject.activeInHierarchy || !rx.IsMatch(c.name)) continue;
        string k = c.name; if (rg != null) { var m = rg.Match(c.name); if (!m.Success) continue; k = m.Groups[1].Value; } if (pref != null && pref.Length > 0) k = pref + k;
        if (!porChave.TryGetValue(k, out var u)) { porChave[k] = u = new Unid { nome = k, grupo = p[0] }; unids.Add(u); }
        u.ts.Add(c);
      }
    }
    if (filtro.Length > 0) { var fl = filtro.Split('|'); unids = unids.Where(u => fl.Any(f => (u.grupo + "/" + u.nome).Contains(f))).ToList(); }
    // renderers de perto de cada unidade (LOD0 ou fora de LODGroup, sem nomes de LOD)
    var dono = new Dictionary<Renderer, int>(); var perto = new List<MeshRenderer[]>();
    var lodAlto = new HashSet<Renderer>();
    foreach (var lg in Object.FindObjectsByType<LODGroup>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) { var ls = lg.GetLODs(); for (int li = 1; li < ls.Length; li++) foreach (var r in ls[li].renderers) if (r) lodAlto.Add(r); }
    for (int i = 0; i < unids.Count; i++) {
      var lst = new List<MeshRenderer>();
      foreach (var t in unids[i].ts) foreach (var r in t.GetComponentsInChildren<Renderer>(true)) { dono[r] = i; if (r is MeshRenderer mr && r.enabled && r.gameObject.activeInHierarchy && !lodAlto.Contains(r) && !EhLodNome(r.transform)) lst.Add(mr); }
      perto.Add(lst.ToArray());
    }
    // ---------- grade de triângulos de TODAS as outras malhas visíveis perto das unidades ----------
    const float CEL = 4f; long Ch(int ix, int iz) => ((long)ix << 32) ^ (uint)iz;
    var celUsadas = new HashSet<long>(); var caixas = new List<Bounds>();
    foreach (var pr in perto) { if (pr.Length == 0) { caixas.Add(new Bounds()); continue; } var bb = pr[0].bounds; foreach (var r in pr) bb.Encapsulate(r.bounds); caixas.Add(bb); bb.Expand(new Vector3(2, 0, 2));
      for (int ix = Mathf.FloorToInt(bb.min.x / CEL); ix <= Mathf.FloorToInt(bb.max.x / CEL); ix++) for (int iz = Mathf.FloorToInt(bb.min.z / CEL); iz <= Mathf.FloorToInt(bb.max.z / CEL); iz++) celUsadas.Add(Ch(ix, iz)); }
    var nomesChao = new List<string>(); var idxNome = new Dictionary<string, int>();
    var grade = new Dictionary<long, List<(Vector3 a, Vector3 b, Vector3 c, int n, int dono)>>();
    long triTot = 0; int malhasChao = 0;
    foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) {
      var r = mf.GetComponent<MeshRenderer>(); if (!r || !r.enabled || !mf.sharedMesh || lodAlto.Contains(r) || EhLodNome(r.transform)) continue;
      var bnd = r.bounds; bool toca = false;
      for (int ix = Mathf.FloorToInt(bnd.min.x / CEL); ix <= Mathf.FloorToInt(bnd.max.x / CEL) && !toca; ix++) for (int iz = Mathf.FloorToInt(bnd.min.z / CEL); iz <= Mathf.FloorToInt(bnd.max.z / CEL); iz++) if (celUsadas.Contains(Ch(ix, iz))) { toca = true; break; }
      if (!toca) continue;
      int dn = dono.TryGetValue(r, out var dd) ? dd : -1;
      Vector3[] vs; int[] ts; try { vs = mf.sharedMesh.vertices; ts = mf.sharedMesh.triangles; } catch { continue; }
      if (vs.Length == 0) continue; malhasChao++;
      string nm = r.transform.parent ? r.transform.parent.name + "/" + r.name : r.name; if (!idxNome.TryGetValue(nm, out int ni)) { ni = nomesChao.Count; nomesChao.Add(nm); idxNome[nm] = ni; }
      var M = r.transform.localToWorldMatrix; for (int k = 0; k < vs.Length; k++) vs[k] = M.MultiplyPoint3x4(vs[k]);
      for (int k = 0; k + 2 < ts.Length; k += 3) {
        Vector3 a = vs[ts[k]], b2 = vs[ts[k + 1]], c = vs[ts[k + 2]];
        int x0 = Mathf.FloorToInt(Mathf.Min(a.x, b2.x, c.x) / CEL), x1 = Mathf.FloorToInt(Mathf.Max(a.x, b2.x, c.x) / CEL);
        int z0 = Mathf.FloorToInt(Mathf.Min(a.z, b2.z, c.z) / CEL), z1 = Mathf.FloorToInt(Mathf.Max(a.z, b2.z, c.z) / CEL);
        if ((long)(x1 - x0 + 1) * (z1 - z0 + 1) > 40000) continue;
        for (int ix = x0; ix <= x1; ix++) for (int iz = z0; iz <= z1; iz++) { long kk = Ch(ix, iz); if (!celUsadas.Contains(kk)) continue;
          if (!grade.TryGetValue(kk, out var lst)) grade[kk] = lst = new List<(Vector3, Vector3, Vector3, int, int)>(); lst.Add((a, b2, c, ni, dn)); triTot++; }
      }
    }
    // superfície mais alta de malha que NÃO é da unidade, abaixo de yMax, no ponto (x,z)
    float? Chao(float x, float z, float yMax, int eu, out int quem) {
      quem = -1; float? melhor = null;
      if (!grade.TryGetValue(Ch(Mathf.FloorToInt(x / CEL), Mathf.FloorToInt(z / CEL)), out var l)) return null;
      foreach (var (a, bb, c, ni, dn) in l) {
        if (dn == eu) continue;
        if (Mathf.Max(a.x, bb.x, c.x) < x || Mathf.Min(a.x, bb.x, c.x) > x || Mathf.Max(a.z, bb.z, c.z) < z || Mathf.Min(a.z, bb.z, c.z) > z) continue;
        float d = (bb.z - c.z) * (a.x - c.x) + (c.x - bb.x) * (a.z - c.z); if (Mathf.Abs(d) < 1e-9f) continue;
        float w1 = ((bb.z - c.z) * (x - c.x) + (c.x - bb.x) * (z - c.z)) / d, w2 = ((c.z - a.z) * (x - c.x) + (a.x - c.x) * (z - c.z)) / d, w3 = 1 - w1 - w2;
        if (w1 < -1e-4f || w2 < -1e-4f || w3 < -1e-4f) continue;
        float y = w1 * a.y + w2 * bb.y + w3 * c.y; if (y > yMax) continue;
        if (melhor == null || y > melhor) { melhor = y; quem = ni; }
      }
      return melhor;
    }
    // ---------- medida por unidade ----------
    var sb = new StringBuilder(); var res = new StringBuilder(); int nTot = 0, nFl = 0, nSemChao = 0;
    for (int i = 0; i < unids.Count; i++) {
      var u = unids[i]; var rends = perto[i]; if (rends.Length == 0) continue;
      const float C = 0.5f; var fundo = new Dictionary<long, float>();
      foreach (var r in rends) { var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue; Vector3[] vs; int[] ts; try { vs = mf.sharedMesh.vertices; ts = mf.sharedMesh.triangles; } catch { continue; }
        var M = r.transform.localToWorldMatrix; for (int k = 0; k < vs.Length; k++) vs[k] = M.MultiplyPoint3x4(vs[k]);
        for (int k = 0; k + 2 < ts.Length; k += 3) { Vector3 a = vs[ts[k]], bb = vs[ts[k+1]], c = vs[ts[k+2]]; float ymin = Mathf.Min(a.y, bb.y, c.y);
          int x0 = Mathf.FloorToInt(Mathf.Min(a.x, bb.x, c.x) / C), x1 = Mathf.FloorToInt(Mathf.Max(a.x, bb.x, c.x) / C), z0 = Mathf.FloorToInt(Mathf.Min(a.z, bb.z, c.z) / C), z1 = Mathf.FloorToInt(Mathf.Max(a.z, bb.z, c.z) / C);
          if ((long)(x1 - x0 + 1) * (z1 - z0 + 1) > 40000) continue;
          for (int ix = x0; ix <= x1; ix++) for (int iz = z0; iz <= z1; iz++) { long kk = Ch(ix, iz); if (!fundo.TryGetValue(kk, out var f0) || ymin < f0) fundo[kk] = ymin; } } }
      if (fundo.Count == 0) continue;
      // base da unidade = 5º percentil das faces mais baixas por célula (lasca solta < 5% da planta não define a base)
      var fs = fundo.Values.OrderBy(v => v).ToList(); float baseU = fs[Mathf.FloorToInt(0.05f * (fs.Count - 1))];
      // PÉ = células com fundo até 0,6 m acima da base, mais (encosta/patamar) as que têm chão próprio logo embaixo (≤ 0,6 m)
      var pe = new HashSet<long>(); var chaoCel = new Dictionary<long, (float y, int q)>();
      foreach (var kv in fundo) { int ix = (int)(kv.Key >> 32), iz = (int)(uint)(kv.Key & 0xffffffff);
        float x = (ix + 0.5f) * C, z = (iz + 0.5f) * C; var ch = Chao(x, z, kv.Value + 1.0f, i, out int q);
        if (ch != null) chaoCel[kv.Key] = (ch.Value, q);
        if (kv.Value <= baseU + 0.6f || (ch != null && kv.Value - ch.Value <= 0.6f && kv.Value < baseU + 6f)) pe.Add(kv.Key); }
      var vaos = new List<float>(); var quem = new Dictionary<int, int>(); int semChao = 0; var piores = new List<(float v, float x, float z, float y)>();
      foreach (var kk in pe) { int ix = (int)(kk >> 32), iz = (int)(uint)(kk & 0xffffffff);
        bool borda = false; for (int dx = -1; dx <= 1 && !borda; dx++) for (int dz = -1; dz <= 1; dz++) if ((dx != 0 || dz != 0) && !pe.Contains(Ch(ix + dx, iz + dz))) { borda = true; break; }
        if (!borda) continue;
        float y0 = fundo[kk];
        // chão encostado na parede: o mais alto entre o de baixo e o das células vizinhas FORA da planta (piso com furo sob a casa)
        float? gy = chaoCel.TryGetValue(kk, out var ch0) ? ch0.y : (float?)null; int gq = gy != null ? ch0.q : -1;
        for (int dx = -1; dx <= 1; dx++) for (int dz = -1; dz <= 1; dz++) { long nk = Ch(ix + dx, iz + dz); if (fundo.ContainsKey(nk)) continue;
          var go = Chao((ix + dx + 0.5f) * C, (iz + dz + 0.5f) * C, y0 + 1.0f, i, out int qo); if (go != null && (gy == null || go.Value > gy.Value)) { gy = go; gq = qo; } }
        if (gy == null) { semChao++; continue; }
        var ch = (y: gy.Value, q: gq);
        float v = y0 - ch.y; vaos.Add(v); quem[ch.q] = quem.TryGetValue(ch.q, out var qq) ? qq + 1 : 1;
        if (v > 0.02f) piores.Add((v, (ix + 0.5f) * C, (iz + 0.5f) * C, y0)); }
      nTot++;
      if (vaos.Count == 0) { nSemChao++; res.AppendLine($"SEM_CHAO {u.grupo}/{u.nome} base={baseU:F2} semChao={semChao}"); }
      vaos.Sort(); float P(float f) => vaos.Count == 0 ? float.NaN : vaos[Mathf.Clamp(Mathf.FloorToInt(f * (vaos.Count - 1)), 0, vaos.Count - 1)];
      int acima = vaos.Count(v => v > 0.02f); float frac = vaos.Count > 0 ? (float)acima / vaos.Count : 0;
      bool flut = vaos.Count > 0 && (P(0.25f) > 0.02f || frac > 0.15f);
      if (flut) nFl++;
      var bU = caixas[i]; var pos = u.ts[0].position;
      piores = piores.OrderByDescending(p => p.v).Take(5).ToList();
      sb.Append("{\"u\":" + Q(u.nome) + ",\"g\":" + Q(u.grupo) + ",\"n\":" + u.ts.Count + ",\"pos\":[" + F(pos.x) + "," + F(pos.y) + "," + F(pos.z) + "],\"centro\":[" + F(bU.center.x) + "," + F(bU.min.y) + "," + F(bU.center.z) + "],\"base\":" + F(baseU)
        + ",\"cont\":" + vaos.Count + ",\"semChao\":" + semChao + ",\"acima2cm\":" + acima + ",\"frac\":" + F(frac) + ",\"p10\":" + F(P(0.1f)) + ",\"p25\":" + F(P(0.25f)) + ",\"p50\":" + F(P(0.5f)) + ",\"p90\":" + F(P(0.9f)) + ",\"min\":" + F(vaos.Count > 0 ? vaos[0] : float.NaN) + ",\"max\":" + F(vaos.Count > 0 ? vaos[vaos.Count - 1] : float.NaN)
        + ",\"flut\":" + (flut ? "true" : "false") + ",\"chao\":" + Q(string.Join(";", quem.OrderByDescending(kv => kv.Value).Take(3).Select(kv => (kv.Key >= 0 ? nomesChao[kv.Key] : "-") + "=" + kv.Value)))
        + ",\"piores\":" + Q(string.Join(";", piores.Select(p => $"{p.v * 1000:F0}@({p.x:F1},{p.y:F2},{p.z:F1})"))) + "}" + System.Environment.NewLine);
      if (flut) res.AppendLine($"FLUTUA {u.grupo.Split('/').Last()}/{u.nome} base={baseU:F2} cont={vaos.Count} >2cm={acima} p25={P(0.25f) * 1000:F0} p50={P(0.5f) * 1000:F0} p90={P(0.9f) * 1000:F0} mm chao={string.Join(";", quem.OrderByDescending(kv => kv.Value).Take(2).Select(kv => (kv.Key >= 0 ? nomesChao[kv.Key] : "-") + "=" + kv.Value))}");
    }
    string saida = System.Environment.GetEnvironmentVariable("Z_SAIDA") ?? "varredura";
    System.IO.File.WriteAllText(DIR + saida + ".jsonl", sb.ToString());
    var resumo = $"unidades={unids.Count} medidas={nTot} flutuando={nFl} sem_chao={nSemChao} malhas_chao={malhasChao} tri={triTot} t={(System.DateTime.Now - t0).TotalSeconds:F0}s" + System.Environment.NewLine + res.ToString();
    System.IO.File.WriteAllText(DIR + saida + "_resumo.txt", resumo);
    return resumo.Length > 6000 ? resumo.Substring(0, 6000) : resumo;
  }
}
