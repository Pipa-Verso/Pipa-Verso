// O12L (16/11): no Play — quem são os CapsuleCollider "Morador*": caminho, componentes, NavMeshAgent (no NavMesh? velocidade? destino),
// AgendaNpc/VidaNpc, posição; e quantos andaram desde a última chamada.
using UnityEngine; using UnityEngine.AI; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script {
  const string CH = "o12l_moradores";
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var ant = System.AppDomain.CurrentDomain.GetData(CH) as Dictionary<int, Vector3> ?? new Dictionary<int, Vector3>(); var novo = new Dictionary<int, Vector3>();
    var sb = new StringBuilder(); int n = 0, andaram = 0, noNav = 0, comAg = 0;
    foreach (var c in Object.FindObjectsByType<CapsuleCollider>(FindObjectsSortMode.None).Where(c => c.name.StartsWith("Morador"))) {
      n++; var t = c.transform; var p = t.position; novo[c.GetInstanceID()] = p; bool anda = ant.TryGetValue(c.GetInstanceID(), out var q) && (p - q).magnitude > 0.5f; if (anda) andaram++;
      var ag = c.GetComponentInParent<NavMeshAgent>(); if (ag != null) { comAg++; if (ag.isOnNavMesh) noNav++; }
      var cam = t.name; var x = t.parent; int k = 0; while (x != null && k++ < 3) { cam = x.name + "/" + cam; x = x.parent; }
      if (sb.Length < 2500) sb.Append($"{cam} p={p:F1} anda={anda} comps=[{string.Join(",", t.GetComponents<Component>().Select(z => z.GetType().Name))}] agente={(ag == null ? "-" : $"on={ag.isOnNavMesh} en={ag.enabled} v={ag.velocity.magnitude:F2} dest={(ag.hasPath ? ag.destination.ToString("F0") : "-")} st={ag.pathStatus}")}\n");
    }
    System.AppDomain.CurrentDomain.SetData(CH, novo);
    return $"Morador*: {n}, andaram {andaram}, com NavMeshAgent {comAg}, no NavMesh {noNav}\n" + sb;
  }
}
