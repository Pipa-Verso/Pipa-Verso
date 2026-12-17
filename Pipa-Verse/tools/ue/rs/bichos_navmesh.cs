// Lista cada bicho da mata: posição, se está no NavMesh e o estado da animação.
using UnityEngine; using System.Linq; using System.Text;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora"; var sb = new StringBuilder();
  foreach (var b in Object.FindObjectsByType<PipaVerse.BichoMata>(FindObjectsSortMode.None)) { var ag = b.GetComponent<UnityEngine.AI.NavMeshAgent>(); var an = b.GetComponentInChildren<Animator>();
    bool perto = UnityEngine.AI.NavMesh.SamplePosition(b.transform.position, out var h, 3f, UnityEngine.AI.NavMesh.AllAreas);
    sb.Append($"{b.name} {b.transform.position.ToString("F1")} naMalha {ag.isOnNavMesh} ativo {ag.enabled} malhaMaisPerto {(perto ? Vector3.Distance(h.position, b.transform.position).ToString("F1") : "nenhuma<3m")} speed {an.speed:F2} | "); }
  return sb.ToString(); } }
