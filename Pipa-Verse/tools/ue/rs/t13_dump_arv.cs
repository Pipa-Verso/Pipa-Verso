// T13 v3: lista (só leitura) árvores/palmeiras perto dos telhados e do Campão: nome, tamanho, materiais
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  var sb = new System.Text.StringBuilder(); var cs = new[] { new Vector3(4.5f, 13f, -82f), new Vector3(771f, 0.5f, 52f) };
  var vistos = new System.Collections.Generic.HashSet<string>();
  foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) {
    if (!cs.Any(c => (r.bounds.center - c).magnitude < 120f)) continue; var n = r.name.ToLowerInvariant();
    var mats = string.Join(",", r.sharedMaterials.Where(m => m).Select(m => m.name));
    bool arv = n.Contains("palm") || n.Contains("arvor") || n.Contains("tree") || n.Contains("coqueir") || mats.ToLower().Contains("bark") || mats.ToLower().Contains("tronco") || mats.ToLower().Contains("palm") || mats.ToLower().Contains("leaf") || mats.ToLower().Contains("folha");
    if (!arv) continue; var k = r.name + "|" + mats; if (!vistos.Add(k)) continue;
    sb.Append($"{r.name} pai={(r.transform.parent ? r.transform.parent.name : "-")} tam={r.bounds.size.ToString("F1")} subs={r.sharedMaterials.Length} mats={mats}\n");
    if (vistos.Count > 60) break;
  }
  return sb.ToString();
}}
