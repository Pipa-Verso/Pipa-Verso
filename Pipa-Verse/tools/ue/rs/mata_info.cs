using UnityEngine; using UnityEngine.AI; using System.Linq;
public static class Script { public static string Run() {
  var grupos = Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r => { var n = r.name.ToLower(); return n.Contains("lago") || n.Contains("mata") || n.Contains("bosque") || n.Contains("trilha") || n.Contains("parque") || n.Contains("morro") || n.Contains("riacho") || n.Contains("gramado") || n.Contains("campo_"); })
    .GroupBy(r => r.name.Split('_')[0] + "_" + (r.name.Split('_').Length > 1 ? r.name.Split('_')[1] : "")).Select(g => { var b = g.First().bounds; foreach (var r in g) b.Encapsulate(r.bounds); return $"{g.Key} x{g.Count()} centro ({b.center.x:F0},{b.center.y:F0},{b.center.z:F0}) tam ({b.size.x:F0}x{b.size.z:F0})"; });
  var arv = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t => t.name.StartsWith("Arvore")).Select(t => t.position).ToList();
  var b2 = new Bounds(arv.FirstOrDefault(), Vector3.zero); foreach (var p in arv) b2.Encapsulate(p);
  return (string.Join(" | ", grupos.Take(30)) + $" || árvores {arv.Count} em {b2.min.ToString("F0")}–{b2.max.ToString("F0")}").Replace("\"", "'"); } }
