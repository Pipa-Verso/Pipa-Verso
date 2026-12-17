// o12i: confere as casas novas de CasasNovas/Vila_O12I (só lê). Para cada casa: chão por 9 raios sob a pegada (flutuando = base acima
// do chão > 0,10 m; enterrada = chão acima da base > 0,30 m), sobreposição com qualquer colisor que não seja chão/da própria casa
// (OverlapBox da pegada do LOD0, 0,3 m acima da base, 0,05 m para dentro), Praca_Casa1 que sobrou na cena e triângulos LOD0 das casas.
using UnityEngine; using UnityEditor; using System.Linq; using System.Text; using System.Collections.Generic; using System.Text.RegularExpressions;
public static class Script {
  static string Cam(Transform t) { string s = t.name; for (var p = t.parent; p; p = p.parent) s = p.name + "/" + s; return s; }
  static bool Chao(Collider c) { var l = Cam(c.transform).ToLowerInvariant(); return l.Contains("calcada") || l.Contains("asfalto") || l.Contains("malhaviaria") || l.Contains("lote") || l.Contains("pracas_novas") || l.Contains("quarteirao") || l.Contains("grama") || l.Contains("chao") || l.Contains("terreno"); }
  public static string Run() {
    if (EditorApplication.isPlaying) return "ERRO: em Play";
    var cn = GameObject.Find("ReeloCityBairros").transform.Find("CasasNovas"); var pai = cn.Find("Vila_O12I");
    Physics.SyncTransforms();
    int n = 0, flut = 0, ent = 0; var sobre = new List<string>(); var probl = new List<string>(); float maxFl = 0, maxEn = 0; long tri = 0;
    foreach (Transform u in pai) {
      n++; var lg = u.GetComponentInChildren<LODGroup>(); var rs = lg ? lg.GetLODs()[0].renderers.Where(r => r).ToArray() : u.GetComponentsInChildren<Renderer>();
      foreach (var r in rs) { var f = r.GetComponent<MeshFilter>(); if (f && f.sharedMesh) for (int i = 0; i < f.sharedMesh.subMeshCount; i++) tri += f.sharedMesh.GetIndexCount(i) / 3; }
      var b = rs.Select(r => r.bounds).Aggregate((x, y) => { x.Encapsulate(y); return x; });
      var proprios = new HashSet<Collider>(u.GetComponentsInChildren<Collider>(true));
      // pegada local: usa a caixa do LOD0 no espaço da casa
      Vector3 mn = Vector3.positiveInfinity, mx = Vector3.negativeInfinity;
      foreach (var r in rs) { var f = r.GetComponent<MeshFilter>(); if (!f || !f.sharedMesh) continue; var mb = f.sharedMesh.bounds;
        for (int i = 0; i < 8; i++) { var c = new Vector3((i & 1) == 0 ? mb.min.x : mb.max.x, (i & 2) == 0 ? mb.min.y : mb.max.y, (i & 4) == 0 ? mb.min.z : mb.max.z); var w = u.InverseTransformPoint(f.transform.TransformPoint(c)); mn = Vector3.Min(mn, w); mx = Vector3.Max(mx, w); } }
      float base0 = b.min.y; float dMax = -9, dMin = 9;
      for (int i = 0; i <= 2; i++) for (int j = 0; j <= 2; j++) {
        var lp = new Vector3(Mathf.Lerp(mn.x, mx.x, 0.1f + 0.4f * i), mn.y, Mathf.Lerp(mn.z, mx.z, 0.1f + 0.4f * j)); var wp = u.TransformPoint(lp);
        var hits = Physics.RaycastAll(new Vector3(wp.x, b.max.y + 5, wp.z), Vector3.down, b.size.y + 20, ~0, QueryTriggerInteraction.Ignore).Where(h => !proprios.Contains(h.collider)).OrderBy(h => h.distance);
        var h0 = hits.FirstOrDefault(); if (!h0.collider) continue; float d = base0 - h0.point.y; dMax = Mathf.Max(dMax, d); dMin = Mathf.Min(dMin, d); }
      if (dMin > 0.10f) { flut++; maxFl = Mathf.Max(maxFl, dMin); probl.Add($"FLUTUA {u.name} {dMin:F2}"); }
      if (-dMax > 0.30f) { ent++; maxEn = Mathf.Max(maxEn, -dMax); probl.Add($"ENTERRADA {u.name} {-dMax:F2}"); }
      var cw = u.TransformPoint((mn + mx) / 2); var ext = Vector3.Scale((mx - mn) / 2, u.lossyScale) - new Vector3(0.05f, 0, 0.05f); ext.y = Mathf.Max(0.1f, ext.y - 0.3f);
      var cen = new Vector3(cw.x, base0 + 0.3f + ext.y, cw.z);
      foreach (var c in Physics.OverlapBox(cen, ext, u.rotation, ~0, QueryTriggerInteraction.Ignore)) {
        if (proprios.Contains(c) || Chao(c) || c.bounds.size.x > 80 || c.bounds.size.z > 80) continue;
        sobre.Add(u.name + " x " + Cam(c.transform)); }
    }
    int sobra = cn.Cast<Transform>().SelectMany(g => g.Cast<Transform>()).Count(t => t.name.Contains("Praca_Casa1"));
    System.IO.File.WriteAllLines("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-12/o12i/conferir.txt", probl.Concat(sobre.Select(s => "SOBREPOE " + s)));
    return $"casas novas={n} tri_LOD0={tri} flutuando={flut} (máx {maxFl:F2}) enterradas>0,30={ent} (máx {maxEn:F2}) sobreposições={sobre.Count} [{string.Join(" | ", sobre.Take(8))}] Praca_Casa1 restantes em CasasNovas={sobra}";
  } }
