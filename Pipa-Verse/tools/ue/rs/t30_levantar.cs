using UnityEngine; using System.Text; using System.Linq; using System.Collections.Generic;
// 29/10 T30 prédios: SÓ LEITURA — levantamento de orientação, base x chão, colisores, sobreposição de cada prédio/casa
public static class Script {
  const string SAIDA = "D:/Pipa Verse/Pipa-Verse/tools/agentes_29-10/predios/levantamento.jsonl";
  static int MASK = ~((1<<8)|(1<<9)|(1<<10)|(1<<11)|(1<<12));
  static string Caminho(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
  static readonly string[] Grupos = {
    "ReeloCityBairros/CasasNovas/Quadras/*","ReeloCityBairros/CasasNovas/Quadras_T07/*","ReeloCityBairros/CasasNovas/Praca/*","ReeloCityBairros/CasasNovas/LajeNova_Favela/*","ReeloCityBairros/CasasNovas/LajeNova/*",
    "ReeloCityBairros/Bairro_Centro/PrediosNovos/*","ReeloCityBairros/Bairro_Centro/PrediosReais/*","ReeloCityBairros/Bairro_Centro/Elevadores_Torres/*",
    "ReeloCityBairros/Bairro_Centro/Predio_*","ReeloCityBairros/Bairro_Centro/Torre_*","ReeloCityBairros/Bairro_Centro/Terraco_*",
    "ReeloCityBairros/Bairro_LajeNova/Predio_*","ReeloCityBairros/Bairro_Parque/Predio*","ReeloCityBairros/Bairro_Parque/Barraca*","ReeloCityBairros/Bairro_Praca/Quarteirao*",
    "ReeloCityBairros/Bairro_Praca/Zeladoria*","ReeloCityBairros/Bairro_Vila/Vila_Casas/*","ReeloCityBairros/Bairro_Vila/Oficina_Quintal_G125","Lojas_Rodas/*","ReeloCityBairros/Bairro_Arena/*" };
  static IEnumerable<Transform> Unidades(string g) {
    int i = g.LastIndexOf('/'); var pai = GameObject.Find(g.Substring(0, i)); if (pai == null) yield break;
    string pad = g.Substring(i + 1);
    if (pad.EndsWith("*")) { string pre = pad.TrimEnd('*'); foreach (Transform c in pai.transform) if (c.name.StartsWith(pre) && c.gameObject.activeInHierarchy) yield return c; }
    else { var t = pai.transform.Find(pad); if (t && t.gameObject.activeInHierarchy) yield return t; }
  }
  static string F(float v) => v.ToString("F3", System.Globalization.CultureInfo.InvariantCulture);
  static string V(Vector3 v) => "[" + F(v.x) + "," + F(v.y) + "," + F(v.z) + "]";
  static string Q(string s) => "\"" + s.Replace("\\", "/").Replace("\"", "'") + "\"";
  static bool EhLod(Renderer r) { var t = r.transform; for (int k = 0; k < 3 && t; k++, t = t.parent) if (t.name.Contains("LOD1") || t.name.Contains("_LOD") || t.name == "Longe") return true; return false; }
  public static string Run() {
    var t0 = System.DateTime.Now;
    var unidades = new List<(Transform u, string g)>();
    foreach (var g in Grupos) foreach (var u in Unidades(g)) unidades.Add((u, g));
    var dono = new Dictionary<Collider, int>();
    for (int i = 0; i < unidades.Count; i++) foreach (var c in unidades[i].u.GetComponentsInChildren<Collider>(false)) dono[c] = i;
    var sb = new StringBuilder(); int n = 0;
    for (int i = 0; i < unidades.Count; i++) {
      var (u, g) = unidades[i];
      var rends = u.GetComponentsInChildren<Renderer>(false).Where(r => r.enabled && !(r is ParticleSystemRenderer) && !EhLod(r)).ToArray();
      if (rends.Length == 0) { sb.AppendLine("{\"p\":" + Q(Caminho(u)) + ",\"g\":" + Q(g) + ",\"vazio\":1}"); continue; }
      var b = rends[0].bounds; foreach (var r in rends) b.Encapsulate(r.bounds);
      // orientação: up de cada renderer ponderado pelo volume
      double sw = 0, su = 0; float minUp = 1; var ups = new StringBuilder(); var mnames = new HashSet<string>();
      foreach (var r in rends) { float w = Mathf.Max(0.001f, r.bounds.size.x * r.bounds.size.y * r.bounds.size.z); float uy = r.transform.up.y; float ls = Mathf.Sign(r.transform.lossyScale.x * r.transform.lossyScale.y * r.transform.lossyScale.z);
        sw += w; su += w * uy * ls; minUp = Mathf.Min(minUp, uy); var mf = r.GetComponent<MeshFilter>(); if (mf && mf.sharedMesh && mnames.Count < 4) mnames.Add(mf.sharedMesh.name); }
      var cols = u.GetComponentsInChildren<Collider>(false).Where(c => c.enabled && !c.isTrigger).ToArray();
      int nBox = 0, nMesh = 0, nCvx = 0, nOutro = 0, nPlano = 0; long triNc = 0;
      foreach (var c in cols) { if (c is BoxCollider) nBox++; else if (c is MeshCollider mc) { nMesh++; if (mc.convex) nCvx++; else if (mc.sharedMesh) triNc += mc.sharedMesh.triangles.Length / 3; } else nOutro++;
        var cb = c.bounds; if (Mathf.Min(cb.size.x, Mathf.Min(cb.size.y, cb.size.z)) < 0.01f && Mathf.Max(cb.size.x, cb.size.z) > 1f) nPlano++; }
      Bounds cbU = cols.Length > 0 ? cols[0].bounds : new Bounds(b.center, Vector3.zero); foreach (var c in cols) cbU.Encapsulate(c.bounds);
      // renderers grandes sem nenhum colisor que toque seus bounds
      int semCol = 0; var semNomes = new List<string>();
      foreach (var r in rends) { var rb = r.bounds; if (rb.size.y < 0.8f || Mathf.Max(rb.size.x, rb.size.z) < 0.8f) continue; bool ok = false; foreach (var c in cols) if (c.bounds.Intersects(rb)) { ok = true; break; } if (!ok) { semCol++; if (semNomes.Count < 4) semNomes.Add(r.name); } }
      // chão sob a base: 9 pontos
      var amostras = new StringBuilder("[");
      for (int a = 0; a < 9; a++) {
        float fx = a == 0 ? 0 : Mathf.Sin(a * Mathf.PI / 4) * 0.85f, fz = a == 0 ? 0 : Mathf.Cos(a * Mathf.PI / 4) * 0.85f;
        if (a % 2 == 0 && a > 0) { fx = Mathf.Sign(fx + 1e-4f) * 0.85f * (Mathf.Abs(fx) > 0.1f ? 1 : 0); fz = Mathf.Sign(fz + 1e-4f) * 0.85f * (Mathf.Abs(fz) > 0.1f ? 1 : 0); }
        var o = new Vector3(b.center.x + fx * b.extents.x, b.max.y + 3f, b.center.z + fz * b.extents.z);
        var hits = Physics.RaycastAll(o, Vector3.down, b.size.y + 40f, MASK, QueryTriggerInteraction.Ignore).OrderBy(h => -h.point.y);
        var hs = new List<string>();
        foreach (var h in hits) { if (dono.TryGetValue(h.collider, out var di) && di == i) continue; string tag = dono.TryGetValue(h.collider, out var dj) ? "U" + dj : h.collider.name; hs.Add("[" + F(h.point.y) + "," + Q(tag) + "]"); if (hs.Count >= 3) break; }
        amostras.Append((a > 0 ? "," : "") + "[" + F(o.x) + "," + F(o.z) + ",[" + string.Join(",", hs) + "]]");
      }
      amostras.Append("]");
      // sobreposição com outras unidades (por colisor)
      var viz = new HashSet<int>();
      if (cols.Length > 0) foreach (var c in Physics.OverlapBox(b.center, b.extents * 0.9f, Quaternion.identity, MASK, QueryTriggerInteraction.Ignore)) if (dono.TryGetValue(c, out var dk) && dk != i) viz.Add(dk);
      var lod = u.GetComponentInChildren<LODGroup>();
      sb.Append("{\"i\":" + i + ",\"p\":" + Q(Caminho(u)) + ",\"g\":" + Q(g) + ",\"pos\":" + V(u.position) + ",\"rot\":" + V(u.eulerAngles) + ",\"esc\":" + V(u.lossyScale) + ",\"rootUp\":" + F(u.up.y));
      sb.Append(",\"upW\":" + F((float)(su / sw)) + ",\"upMin\":" + F(minUp) + ",\"bmin\":" + V(b.min) + ",\"bmax\":" + V(b.max) + ",\"cmin\":" + V(cbU.min) + ",\"cmax\":" + V(cbU.max));
      sb.Append(",\"nR\":" + rends.Length + ",\"nC\":" + cols.Length + ",\"box\":" + nBox + ",\"mesh\":" + nMesh + ",\"cvx\":" + nCvx + ",\"outro\":" + nOutro + ",\"plano\":" + nPlano + ",\"triNC\":" + triNc + ",\"semCol\":" + semCol + ",\"semNomes\":[" + string.Join(",", semNomes.Select(Q)) + "]");
      sb.Append(",\"malhas\":[" + string.Join(",", mnames.Select(Q)) + "],\"lod\":" + (lod ? 1 : 0) + ",\"viz\":[" + string.Join(",", viz) + "],\"chao\":" + amostras + "}\n");
      n++;
    }
    System.IO.File.WriteAllText(SAIDA, sb.ToString());
    return $"unidades={unidades.Count} gravadas={n} t={(System.DateTime.Now - t0).TotalSeconds:F0}s";
  }
}
