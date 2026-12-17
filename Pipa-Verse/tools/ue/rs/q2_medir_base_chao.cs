// 05/11/2026 agente Q (casas flutuando) — SÓ LEITURA. Para cada casa/prédio/barracão/loja da ReeloCity: base da malha visível
// (LOD0, bounds.min.y e os vértices mais baixos) x chão real embaixo, medido de dois jeitos: (1) raio nos colisores que não são
// da própria unidade; (2) raio na MALHA VISUAL do piso (renderers de chão: Quarteirao, Asfalto, Calcada, Chao, Terreno, Rua_,
// MalhaViaria, Laje, Patamar) por interseção raio×triângulo. 9 pontos do contorno da base (centro + 8 a 85% da caixa).
// Vão = base - chão (m; positivo = flutuando, negativo = enterrado). Saída: SAIDA (jsonl) + resumo no retorno.
// Uso: copiar para tools/ue/rs e `bash rs.sh medir_base_chao.cs 600` (fora do Play, com a trava). Grupos iguais ao t30_levantar.
using UnityEngine; using System.Text; using System.Linq; using System.Collections.Generic;
public static class Script {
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
  static readonly string[] Piso = { "Quarteirao", "Asfalto", "Calcada", "Chao", "Terreno", "Rua_", "MalhaViaria", "Laje", "Patamar", "Piso" };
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
    var sb = new StringBuilder(); var resumo = new List<(string p, float vmin, float vmax)>();
    for (int i = 0; i < unidades.Count; i++) {
      if ((System.DateTime.Now - t0).TotalSeconds > 500) { sb.Append("{\"CORTADO\":" + i + "}" + System.Environment.NewLine); break; }
      var (u, g) = unidades[i];
      var rends = u.GetComponentsInChildren<MeshRenderer>(false).Where(r => r.enabled && !EhLod(r)).ToArray();
      if (rends.Length == 0) continue;
      var b = rends[0].bounds; foreach (var r in rends) b.Encapsulate(r.bounds);
      // vértice mais baixo da malha visível (mundo)
      float vBaixo = float.MaxValue;
      foreach (var r in rends) { var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh ) continue; var M = r.transform.localToWorldMatrix; foreach (var x in mf.sharedMesh.vertices) vBaixo = Mathf.Min(vBaixo, M.MultiplyPoint3x4(x).y); }
      if (vBaixo == float.MaxValue) vBaixo = b.min.y;
      var pts = new StringBuilder("["); float vmin = 1e9f, vmax = -1e9f;
      for (int a = 0; a < 9; a++) {
        float fx = 0, fz = 0; if (a > 0) { float ang = (a - 1) * Mathf.PI / 4; fx = Mathf.Sign(Mathf.Round(Mathf.Sin(ang) * 10)) * (Mathf.Abs(Mathf.Sin(ang)) > 0.1f ? 0.85f : 0); fz = Mathf.Sign(Mathf.Round(Mathf.Cos(ang) * 10)) * (Mathf.Abs(Mathf.Cos(ang)) > 0.1f ? 0.85f : 0); }
        var o = new Vector3(b.center.x + fx * b.extents.x, b.min.y + 1.5f, b.center.z + fz * b.extents.z);
        float? col = null; string quem = "-";
        foreach (var h in Physics.RaycastAll(o, Vector3.down, 40f, MASK, QueryTriggerInteraction.Ignore).OrderBy(h => h.distance)) { if (dono.TryGetValue(h.collider, out var di) && di == i) continue; col = h.point.y; quem = h.collider.name; break; }
        quemVis = "-"; float? vis = Visual(o, b.min.y + 1.5f);
        float chao = Mathf.Max(col ?? -1e9f, vis ?? -1e9f);
        float vao = chao > -1e8f ? b.min.y - chao : float.NaN;
        if (!float.IsNaN(vao)) { vmin = Mathf.Min(vmin, vao); vmax = Mathf.Max(vmax, vao); }
        pts.Append((a > 0 ? "," : "") + "[" + F(o.x) + "," + F(o.z) + "," + (col.HasValue ? F(col.Value) : "null") + "," + Q(quem) + "," + (vis.HasValue ? F(vis.Value) : "null") + "," + Q(quemVis) + "]");
      }
      pts.Append("]");
      sb.Append("{\"p\":" + Q(u.name) + ",\"g\":" + Q(g) + ",\"pos\":[" + F(u.position.x) + "," + F(u.position.y) + "," + F(u.position.z) + "],\"bminY\":" + F(b.min.y) + ",\"vertMinY\":" + F(vBaixo) + ",\"vaoMin\":" + F(vmin) + ",\"vaoMax\":" + F(vmax) + ",\"pts\":" + pts + "}\n");
      resumo.Add((g.Split('/').Reverse().Skip(1).First() + "/" + u.name, vmin, vmax));
    }
    System.IO.File.WriteAllText(SAIDA, sb.ToString());
    var fl = resumo.Where(x => x.vmin > 0.02f).OrderByDescending(x => x.vmin).ToList();
    var af = resumo.Where(x => x.vmax < -0.30f).OrderBy(x => x.vmax).ToList();
    var r2 = new StringBuilder($"unidades={resumo.Count} pisos_visuais={pisos.Count} tris_grade={triTot} flutuando(>2cm em todo o contorno)={fl.Count} afundado(>30cm)={af.Count} t={(System.DateTime.Now - t0).TotalSeconds:F0}s\n");
    foreach (var x in fl.Take(80)) r2.AppendLine($"FLUTUA {x.p} vão {x.vmin * 1000:F0}..{x.vmax * 1000:F0} mm");
    foreach (var x in af.Take(40)) r2.AppendLine($"AFUNDA {x.p} vão {x.vmin * 1000:F0}..{x.vmax * 1000:F0} mm");
    return r2.ToString();
  }
}
