using UnityEngine; using UnityEngine.AI; using System.Linq;
public static class Script { public static string Run() { var ns = Object.FindObjectsByType<PipaVerse.NavegacaoNpc>(FindObjectsSortMode.None);
  var ags = Object.FindObjectsByType<NavMeshAgent>(FindObjectsSortMode.None).Where(a => a.GetComponent<PipaVerse.Morador>()).ToList();
  int obst = Object.FindObjectsByType<NavMeshObstacle>(FindObjectsSortMode.None).Length;
  var peds = Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsSortMode.None).Count(m => m.info != null && m.info.kind == "pedestre");
  return $"pedestres {peds}; navegação {ns.Length} (ativas {ns.Count(n => n.Ativa)}); agentes no NavMesh {ags.Count(a => a.isOnNavMesh)}/{ags.Count}, andando {ags.Count(a => a.velocity.magnitude > 0.3f)}; obstáculos {obst}"; } }
