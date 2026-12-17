using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var g = GameObject.Find("Pedras_fundo"); if (g == null) return "sem Pedras_fundo";
  var rs = g.GetComponentsInChildren<MeshRenderer>(true);
  var j = Object.FindFirstObjectByType<PipaVerse.Jogador>().transform.position;
  var perto = rs.OrderBy(r => (r.bounds.center - j).sqrMagnitude).Take(3).Select(r => $"{r.name} {r.bounds.center:F1} tam {r.bounds.size:F2} on={r.enabled && r.gameObject.activeInHierarchy} vis={r.isVisible} mat={(r.sharedMaterial ? r.sharedMaterial.name : "-")}");
  return $"{rs.Length} renderers, ativos {rs.Count(r => r.enabled && r.gameObject.activeInHierarchy)}, visíveis {rs.Count(r => r.isVisible)} | jogador {j:F1} | " + string.Join(" ; ", perto);
} }
