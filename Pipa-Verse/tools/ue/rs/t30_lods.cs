using UnityEngine; using System.Text; using System.Linq; using System.Collections.Generic;
// 29/10 T30: SÓ LEITURA — compara bounds de cada nível de LOD com o LOD0 (LOD girado/deslocado = prédio de ponta-cabeça/flutuando de longe)
public static class Script {
  static string Caminho(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
  static string F(float v) => v.ToString("F2", System.Globalization.CultureInfo.InvariantCulture);
  public static string Run() {
    var sb = new StringBuilder(); int n = 0, ruins = 0;
    foreach (var raiz in new[]{"ReeloCityBairros/Bairro_Centro","ReeloCityBairros/CasasNovas","ReeloCityBairros/Bairro_LajeNova","ReeloCityBairros/Bairro_Parque","ReeloCityBairros/Bairro_Praca","Lojas_Rodas"}) {
      var g = GameObject.Find(raiz); if (!g) continue;
      foreach (var lg in g.GetComponentsInChildren<LODGroup>(false)) {
        var lods = lg.GetLODs(); if (lods.Length < 2) continue; n++;
        Bounds? b0 = null; foreach (var r in lods[0].renderers) if (r) { if (b0 == null) b0 = r.bounds; else { var x = b0.Value; x.Encapsulate(r.bounds); b0 = x; } }
        if (b0 == null) { sb.AppendLine("LOD0VAZIO\t" + Caminho(lg.transform)); ruins++; continue; }
        for (int k = 1; k < lods.Length; k++) {
          Bounds? bk = null; int nr = 0; foreach (var r in lods[k].renderers) if (r) { nr++; if (bk == null) bk = r.bounds; else { var x = bk.Value; x.Encapsulate(r.bounds); bk = x; } }
          if (bk == null) continue;
          var d0 = b0.Value; var dk = bk.Value;
          float dmin = (dk.min - d0.min).magnitude, dmax = (dk.max - d0.max).magnitude;
          float tol = Mathf.Max(0.5f, d0.size.magnitude * 0.05f);
          if (dmin > tol || dmax > tol) { ruins++; sb.AppendLine($"DIFERE\t{Caminho(lg.transform)}\tLOD{k}\tnR={nr}\tL0=({F(d0.min.x)},{F(d0.min.y)},{F(d0.min.z)})..({F(d0.max.x)},{F(d0.max.y)},{F(d0.max.z)})\tLk=({F(dk.min.x)},{F(dk.min.y)},{F(dk.min.z)})..({F(dk.max.x)},{F(dk.max.y)},{F(dk.max.z)})"); }
        }
      }
    }
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_29-10/predios/lods.txt", $"lodgroups={n} diferentes={ruins}\n" + sb);
    return $"lodgroups={n} diferentes={ruins}";
  }
}
