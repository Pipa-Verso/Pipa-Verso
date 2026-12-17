// t35 12/11: mede o vão embaixo da cerca do Parque (Cerca_pilar/Cerca_grade): chão sob a peça e dos dois lados
using UnityEngine; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  var raiz = GameObject.Find("ReeloCityBairros/Bairro_Parque"); if (!raiz) return "sem Bairro_Parque";
  var pecas = raiz.transform.Cast<Transform>().Where(t => t.name.StartsWith("Cerca_")).ToList();
  var s = new List<string>(); int vao = 0; float maxv = 0;
  var ex = pecas.First().GetComponentInChildren<MeshRenderer>();
  string info = $"raiz pos{raiz.transform.position:F2} rot{raiz.transform.eulerAngles:F0} n={pecas.Count} ex {ex.name} b{ex.bounds.size:F2} mats:{string.Join(",", ex.sharedMaterials.Select(m=>m?m.name:"-"))} col:{pecas.First().GetComponentsInChildren<Collider>().Length}";
  foreach (var p in pecas) { var rs = p.GetComponentsInChildren<MeshRenderer>(); if (rs.Length == 0) continue; var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
    var cols = new HashSet<Collider>(p.GetComponentsInChildren<Collider>());
    float Chao(Vector3 o) { var hs = Physics.RaycastAll(o + Vector3.up * 5f, Vector3.down, 60f).Where(h => !cols.Contains(h.collider) && !h.collider.name.StartsWith("Cerca_")).OrderBy(h => h.distance); var h0 = hs.FirstOrDefault(); return h0.collider ? h0.point.y : -999f; }
    // direção perpendicular: lado curto da caixa
    var perp = b.size.x < b.size.z ? Vector3.right : Vector3.forward;
    float c0 = Chao(b.center), cA = Chao(b.center + perp * 1.2f), cB = Chao(b.center - perp * 1.2f);
    float gap = b.min.y - c0; if (gap > 0.03f) { vao++; maxv = Mathf.Max(maxv, gap); }
    s.Add($"{p.name} c{b.center:F1} base{b.min.y:F2} chao{c0:F2} lados{cA:F2}/{cB:F2} vao{gap:F2}");
  }
  System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t35_cerca/medir.txt", info + "\n" + string.Join("\n", s));
  return info + $" | com vão>3cm: {vao}, máx {maxv:F2} m";
} }
