// o12e 12/11/2026: em Play, acha onde estão (centro dos bounds) os renderers que usam alguns materiais da tarefa e a hora do dia.
using UnityEngine; using System.Text; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play";
  var alvos = new[]{ "Metal_Painted_Bumpy_Blue_5cm_compr", "Wall_001_compr", "Material_007_compr", "06___Default_003_compr", "CF_Ferro_grade_compr", "EN_Aco_Galvanizado_compr", "Material_36_003_compr" };
  var sb = new StringBuilder(); var j = PipaVerse.Jogador.Atual; sb.AppendLine("jogador " + (j ? j.transform.position.ToString() : "-"));
  var rs = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None);
  foreach (var a in alvos) {
    var l = rs.Where(r => r.sharedMaterials.Any(m => m && m.name == a)).ToList();
    sb.Append(a + " n=" + l.Count + ": ");
    foreach (var r in l.Take(4)) sb.Append(r.bounds.center.ToString("F0") + " " + r.transform.root.name + "/" + r.name + " | ");
    sb.AppendLine();
  }
  sb.AppendLine("hora=" + PipaVerse.CicloDiaNoite.Hora);
  return sb.ToString(); } }
