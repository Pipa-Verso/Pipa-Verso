using System.Linq; using System.Text; using UnityEngine;
public static class Script { public static string Run() {
  var sb = new StringBuilder(); var it = GameObject.Find("Interiores");
  foreach (var n in new[]{"Interior_prologo_adulto","Interior_prologo_crianca"}) { var s = it.transform.Find(n); sb.AppendLine("== " + n);
    var b = new Bounds(s.position, Vector3.zero); bool tem=false;
    foreach (var r in s.GetComponentsInChildren<Renderer>(true)) { if(!tem){b=r.bounds;tem=true;} else b.Encapsulate(r.bounds); sb.AppendLine($"{r.name} c={r.bounds.center:F2} t={r.bounds.size:F2} mats={string.Join(",", r.sharedMaterials.Where(m=>m).Select(m=>m.name))}"); }
    sb.AppendLine($"CAIXA {b.center:F2} {b.size:F2} entrada={s.Find("entrada").position:F2} fwd={s.Find("entrada").forward:F2}"); }
  System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-06/PP_quarto/nomes_quarto.txt", sb.ToString()); return "ok"; } }
