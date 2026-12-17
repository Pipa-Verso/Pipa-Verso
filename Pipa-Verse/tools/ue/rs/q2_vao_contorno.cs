// 05/11/2026 agente Q (casas flutuando) — SÓ LEITURA. Para cada casa/prédio/barracão/loja da ReeloCity: base da malha visível
// (LOD0, bounds.min.y e os vértices mais baixos) x chão real embaixo, medido de dois jeitos: (1) raio nos colisores que não são
// da própria unidade; (2) raio na MALHA VISUAL do piso (renderers de chão: Quarteirao, Asfalto, Calcada, Chao, Terreno, Rua_,
// MalhaViaria, Laje, Patamar) por interseção raio×triângulo. 9 pontos do contorno da base (centro + 8 a 85% da caixa).
// Vão = base - chão (m; positivo = flutuando, negativo = enterrado). Saída: SAIDA (jsonl) + resumo no retorno.
// Uso: copiar para tools/ue/rs e `bash rs.sh medir_base_chao.cs 600` (fora do Play, com a trava). Grupos iguais ao t30_levantar.
using UnityEngine; using System.Text; using System.Linq; using System.Collections.Generic;
public static class Script {
  const string ARQF = "D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-05/Q_casas_flutuando/filtro.txt";
  static string SAIDA = System.Environment.GetEnvironmentVariable("Q2_SAIDA") ?? "D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-05/Q_casas_flutuando/medida_principal.jsonl";
  static int MASK = ~((1<<8)|(1<<9)|(1<<10)|(1<<11)|(1<<12));
  static readonly string[] Grupos = {
    "ReeloCityBairros/CasasNovas/Praca/*","ReeloCityBairros/CasasNovas/Quadras/*","ReeloCityBairros/CasasNovas/Quadras_T07/*",
    "ReeloCityBairros/CasasNovas/LajeNova_Favela/*","ReeloCityBairros/CasasNovas/LajeNova/*","ReeloCityBairros/CasasNovas/LajeNova_mais/*",
    "ReeloCityBairros/Bairro_Centro/PrediosNovos/*","ReeloCityBairros/Bairro_Centro/PrediosReais/*","ReeloCityBairros/Bairro_Centro/Elevadores_Torres/*",
    "ReeloCityBairros/Bairro_Centro/Predio_*","ReeloCityBairros/Bairro_Centro/Torre_*","ReeloCityBairros/Bairro_LajeNova/Predio_*",
    "ReeloCityBairros/Bairro_Parque/Predio*","ReeloCityBairros/Bairro_Parque/Barraca*","ReeloCityBairros/Bairro_Praca/Zeladoria*",
    "ReeloCityBairros/Bairro_Praca/Barraca*","ReeloCityBairros/Bairro_Praca/Pavilhao*","ReeloCityBairros/Bairro_Praca/Hall*",
    "ReeloCityBairros/Bairro_Vila/Vila_Casas/*","Lojas_Rodas/*","ReeloCityBairros/Bairro_Arena/*" };
  static readonly string[] Piso = { "Quarteirao", "Asfalto", "Calcada", "Chao", "Terreno", "Rua_", "MalhaViaria", "Laje", "Patamar", "Piso", "piso", "Passeio", "Lotes", "lotes", "Pracas_", "Intertravado", "Deck" };
  static IEnumerable<Transform> Unidades(string g) {
    int i = g.LastIndexOf('/'); var pai = GameObject.Find(g.Substring(0, i)); if (pai == null) yield break;
    string pre = g.Substring(i + 1).TrimEnd('*');
    foreach (Transform c in pai.transform) if (c.name.StartsWith(pre) && c.gameObject.activeInHierarchy) yield return c;
  }
  static bool EhLod(Renderer r) { var t = r.transform; for (int k = 0; k < 3 && t; k++, t = t.parent) if (t.name.Contains("LOD1") || t.name.Contains("_LOD") || t.name == "Longe") return true; return false; }
  static string F(float v) => v.ToString("F3", System.Globalization.CultureInfo.InvariantCulture);
  static string Q(string s) => "\"" + s.Replace("\\", "/").Replace("\"", "'") + "\"";
  class PisoVis { public Renderer r; public Vector3[] v; public int[] t; }
  static string quemVis = "-";
  public static string Run() {
    if (UnityEditor.EditorApplication.isPlaying) return "ERRO: em Play";
    var t0 = System.DateTime.Now;
    var unidades = new List<(Transform u, string g)>();
    foreach (var g in Grupos) foreach (var u in Unidades(g)) unidades.Add((u, g));
    var dono = new Dictionary<Collider, int>();
    for (int i = 0; i < unidades.Count; i++) foreach (var c in unidades[i].u.GetComponentsInChildren<Collider>(false)) dono[c] = i;
    var donoR = new HashSet<Renderer>(); foreach (var (u, _) in unidades) foreach (var r in u.GetComponentsInChildren<Renderer>(true)) donoR.Add(r);
    // pisos visuais (malha lida uma vez, em mundo)
    var pisos = new List<PisoVis>();
    foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) {
      var r = mf.GetComponent<MeshRenderer>(); if (!r || !r.enabled || donoR.Contains(r) || !mf.sharedMesh) continue;
      string n = mf.name + "/" + mf.sharedMesh.name; if (!Piso.Any(n.Contains)) continue;
      if (r.bounds.size.y > 30f) continue;
      pisos.Add(new PisoVis { r = r, v = null, t = null });
    }
    // grade 4 m de triângulos dos pisos (só os que caem perto de alguma unidade)
    const float CEL = 4f; var grade = new Dictionary<long, List<(Vector3 a, Vector3 b, Vector3 c, int p)>>();
    long Ch(int ix, int iz) => ((long)ix << 32) ^ (uint)iz;
    var area = new List<Bounds>(); foreach (var (u, _) in unidades) { var rr = u.GetComponentsInChildren<Renderer>(false); if (rr.Length == 0) continue; var bb = rr[0].bounds; foreach (var r in rr) bb.Encapsulate(r.bounds); bb.Expand(new Vector3(2, 0, 2)); area.Add(bb); }
    var celUsadas = new HashSet<long>(); foreach (var bb in area) for (int ix = Mathf.FloorToInt(bb.min.x / CEL); ix <= Mathf.FloorToInt(bb.max.x / CEL); ix++) for (int iz = Mathf.FloorToInt(bb.min.z / CEL); iz <= Mathf.FloorToInt(bb.max.z / CEL); iz++) celUsadas.Add(Ch(ix, iz));
    long triTot = 0;
    for (int pi = 0; pi < pisos.Count; pi++) {
      var p = pisos[pi]; var bnd = p.r.bounds; bool toca = false;
      foreach (var bb in area) if (bb.min.x <= bnd.max.x && bb.max.x >= bnd.min.x && bb.min.z <= bnd.max.z && bb.max.z >= bnd.min.z) { toca = true; break; }
      if (!toca) continue;
      var m = p.r.GetComponent<MeshFilter>().sharedMesh; Vector3[] vs; int[] ts;
      try { vs = m.vertices; ts = m.triangles; } catch { continue; }
      var M = p.r.transform.localToWorldMatrix; for (int k = 0; k < vs.Length; k++) vs[k] = M.MultiplyPoint3x4(vs[k]);
      for (int k = 0; k + 2 < ts.Length; k += 3) {
        Vector3 a = vs[ts[k]], b2 = vs[ts[k + 1]], c = vs[ts[k + 2]];
        int x0 = Mathf.FloorToInt(Mathf.Min(a.x, b2.x, c.x) / CEL), x1 = Mathf.FloorToInt(Mathf.Max(a.x, b2.x, c.x) / CEL);
        int z0 = Mathf.FloorToInt(Mathf.Min(a.z, b2.z, c.z) / CEL), z1 = Mathf.FloorToInt(Mathf.Max(a.z, b2.z, c.z) / CEL);
        if ((long)(x1 - x0 + 1) * (z1 - z0 + 1) > 40000) continue;
        for (int ix = x0; ix <= x1; ix++) for (int iz = z0; iz <= z1; iz++) { long kk = Ch(ix, iz); if (!celUsadas.Contains(kk)) continue;
          if (!grade.TryGetValue(kk, out var l)) grade[kk] = l = new List<(Vector3, Vector3, Vector3, int)>(); l.Add((a, b2, c, pi)); triTot++; }
      }
    }
    float? Visual(Vector3 o, float yMax) {
      float? melhor = null;
      if (!grade.TryGetValue(Ch(Mathf.FloorToInt(o.x / CEL), Mathf.FloorToInt(o.z / CEL)), out var l)) return null;
      foreach (var (a, bb, c, pi) in l) {
          if (Mathf.Max(a.x, bb.x, c.x) < o.x || Mathf.Min(a.x, bb.x, c.x) > o.x || Mathf.Max(a.z, bb.z, c.z) < o.z || Mathf.Min(a.z, bb.z, c.z) > o.z) continue;
          float d = (bb.z - c.z) * (a.x - c.x) + (c.x - bb.x) * (a.z - c.z); if (Mathf.Abs(d) < 1e-9f) continue;
          float w1 = ((bb.z - c.z) * (o.x - c.x) + (c.x - bb.x) * (o.z - c.z)) / d, w2 = ((c.z - a.z) * (o.x - c.x) + (a.x - c.x) * (o.z - c.z)) / d, w3 = 1 - w1 - w2;
          if (w1 < -1e-4f || w2 < -1e-4f || w3 < -1e-4f) continue;
          float y = w1 * a.y + w2 * bb.y + w3 * c.y; if (y > yMax) continue;
          if (melhor == null || y > melhor) { melhor = y; quemVis = pisos[pi].r.name; }
      }
      return melhor;
    }
    var sb = new StringBuilder(); var res = new StringBuilder();
    string filtro = System.IO.File.Exists(ARQF) ? System.IO.File.ReadAllText(ARQF).Trim() : "";
    var ci = System.Globalization.CultureInfo.InvariantCulture;
    int nFl = 0, nTot = 0;
    for (int i = 0; i < unidades.Count; i++) {
      var (u, g) = unidades[i]; if (filtro.Length > 0 && !g.Contains(filtro)) continue;
      var emLod = new HashSet<Renderer>(); var lod0 = new HashSet<Renderer>();
      foreach (var lg in u.GetComponentsInChildren<LODGroup>(false)) { var ls = lg.GetLODs(); for (int li = 0; li < ls.Length; li++) foreach (var r in ls[li].renderers) if (r) { emLod.Add(r); if (li == 0) lod0.Add(r); } }
      var rends = u.GetComponentsInChildren<MeshRenderer>(false).Where(r => r.enabled && (emLod.Contains(r) ? lod0.Contains(r) : !EhLod(r))).ToArray(); if (rends.Length == 0) continue;
      var b = rends[0].bounds; foreach (var r in rends) b.Encapsulate(r.bounds);
      // fundo da própria unidade por célula de 0,5 m: o y mais baixo de triângulo que passa pela célula
      const float C = 0.5f; var fundo = new Dictionary<long, float>();
      foreach (var r in rends) { var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue; Vector3[] vs; int[] ts; try { vs = mf.sharedMesh.vertices; ts = mf.sharedMesh.triangles; } catch { continue; }
        var M = r.transform.localToWorldMatrix; for (int k = 0; k < vs.Length; k++) vs[k] = M.MultiplyPoint3x4(vs[k]);
        for (int k = 0; k + 2 < ts.Length; k += 3) { Vector3 a = vs[ts[k]], bb = vs[ts[k+1]], c = vs[ts[k+2]];
          float ymin = Mathf.Min(a.y, bb.y, c.y);
          int x0 = Mathf.FloorToInt(Mathf.Min(a.x, bb.x, c.x) / C), x1 = Mathf.FloorToInt(Mathf.Max(a.x, bb.x, c.x) / C), z0 = Mathf.FloorToInt(Mathf.Min(a.z, bb.z, c.z) / C), z1 = Mathf.FloorToInt(Mathf.Max(a.z, bb.z, c.z) / C);
          if ((long)(x1 - x0 + 1) * (z1 - z0 + 1) > 40000) continue;
          for (int ix = x0; ix <= x1; ix++) for (int iz = z0; iz <= z1; iz++) { long kk = ((long)ix << 32) ^ (uint)iz; if (!fundo.TryGetValue(kk, out var f0) || ymin < f0) fundo[kk] = ymin; } } }
      // contorno = células com vizinho vazio
      int celTot = 0, celApoio = 0; var vaos = new List<float>(); var quem = new Dictionary<string, int>();
      foreach (var kv in fundo) { int ix = (int)(kv.Key >> 32), iz = (int)(uint)(kv.Key & 0xffffffff);
        bool borda = false; for (int dx = -1; dx <= 1 && !borda; dx++) for (int dz = -1; dz <= 1; dz++) if ((dx != 0 || dz != 0) && !fundo.ContainsKey(((long)(ix + dx) << 32) ^ (uint)(iz + dz))) { borda = true; break; }
        { var o2 = new Vector3((ix + 0.5f) * C, kv.Value + 0.5f, (iz + 0.5f) * C); quemVis = "-"; float? v2 = Visual(o2, kv.Value + 0.5f); if (v2 != null) { celTot++; if (kv.Value - v2.Value <= 0.02f) celApoio++; } }
        if (!borda) continue;
        var o = new Vector3((ix + 0.5f) * C, kv.Value + 0.5f, (iz + 0.5f) * C); quemVis = "-"; float? vis = Visual(o, kv.Value + 0.5f);
        if (vis == null) continue; vaos.Add(kv.Value - vis.Value); quem[quemVis] = quem.TryGetValue(quemVis, out var q) ? q + 1 : 1; }
      if (vaos.Count == 0) continue; vaos.Sort(); nTot++;
      float P(float f) => vaos[Mathf.Clamp(Mathf.FloorToInt(f * (vaos.Count - 1)), 0, vaos.Count - 1)];
      float p10 = P(0.10f), p25 = P(0.25f), p50 = P(0.5f); int acima = vaos.Count(v => v > 0.02f);
      bool flut = p25 > 0.02f; if (flut) nFl++;
      sb.Append("{\"p\":" + Q(u.name) + ",\"g\":" + Q(g) + ",\"pos\":[" + F(u.position.x) + "," + F(u.position.y) + "," + F(u.position.z) + "],\"bminY\":" + F(b.min.y) + ",\"n\":" + vaos.Count + ",\"acima2cm\":" + acima + ",\"p10\":" + F(p10) + ",\"p25\":" + F(p25) + ",\"p50\":" + F(p50) + ",\"min\":" + F(vaos[0]) + ",\"cel\":" + celTot + ",\"apoio\":" + celApoio + ",\"pisos\":" + Q(string.Join(";", quem.OrderByDescending(kv => kv.Value).Take(3).Select(kv => kv.Key + "=" + kv.Value))) + "}" + System.Environment.NewLine);
      if (flut) res.AppendLine($"FLUTUA {g.Split('/').Reverse().Skip(1).First()}/{u.name} pos=({u.position.x:F1},{u.position.y:F2},{u.position.z:F1}) contorno={vaos.Count} p10={p10*1000:F0} p25={p25*1000:F0} p50={p50*1000:F0} mm");
    }
    System.IO.File.WriteAllText(SAIDA.Replace(".jsonl", "_contorno.jsonl"), sb.ToString());
    return $"medidas={nTot} flutuando(p25>2cm)={nFl} t={(System.DateTime.Now - t0).TotalSeconds:F0}s" + System.Environment.NewLine + res.ToString();
  }
}
