using UnityEngine; using System.Linq; using System.Text;
public static class Script { public static string Run() {
  var sb = new StringBuilder();
  string[] nomes = { "Hall_da_Fama", "Pavilhao_inscricao", "Barraca_conserto_pipa", "Campao_grama_terra", "Praca_redonda", "Escadaria_Central", "Patio_Equipes", "Entrada_Civica", "Passeio_lago" };
  var todos = Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
  foreach (var n in nomes) foreach (var t in todos.Where(x => x.name == n).Take(2)) {
    var rs = t.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) { sb.AppendLine(n + " sem renderer @" + t.position); continue; }
    var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
    sb.AppendLine($"{n}: centro {b.center.x:F0},{b.center.y:F1},{b.center.z:F0} tam {b.size.x:F0}x{b.size.z:F0} topo {b.max.y:F1}");
  }
  var praca = GameObject.Find("ReeloCityBairros/Bairro_Praca");
  if (praca) sb.AppendLine("Praca filhos: " + string.Join("|", praca.transform.Cast<Transform>().Where(t => !t.name.StartsWith("Arbusto") && !t.name.StartsWith("Arvore")).Select(t => t.name)));
  var arena = GameObject.Find("ReeloCityBairros/Bairro_Arena");
  var t3 = todos.Where(x => x.name.StartsWith("Torre_T3")).Select(x => x.name + "@" + x.position).ToArray(); sb.AppendLine("T3: " + string.Join(" ", t3));
  var inter = todos.Where(x => x.name.StartsWith("Interior_") && x.parent && x.parent.name == "Interiores").Select(x => x.name + "@" + x.position); sb.AppendLine("Interiores: " + string.Join(" ", inter));
  return sb.ToString();
} }
