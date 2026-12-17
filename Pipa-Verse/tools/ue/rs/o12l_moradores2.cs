// O12L (16/11): no Play — moradores de ambiente (componente Morador): parados por atividade (CapsuleCollider, Parado=true) x andarilhos
// (CharacterController); quantos andarilhos andaram desde a última chamada. Também moradores com agenda (NavMeshAgent) andando.
using UnityEngine; using UnityEngine.AI; using System.Linq; using System.Collections.Generic;
public static class Script {
  const string CH = "o12l_moradores2";
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var ant = System.AppDomain.CurrentDomain.GetData(CH) as Dictionary<int, Vector3> ?? new Dictionary<int, Vector3>(); var novo = new Dictionary<int, Vector3>();
    var ms = Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsSortMode.None);
    int parados = 0, andarilhos = 0, andaram = 0;
    foreach (var m in ms) { var p = m.transform.position; novo[m.GetInstanceID()] = p;
      if (m.GetComponent<CharacterController>() == null) { parados++; continue; } andarilhos++;
      if (ant.TryGetValue(m.GetInstanceID(), out var q) && (p - q).magnitude > 0.5f) andaram++; }
    System.AppDomain.CurrentDomain.SetData(CH, novo);
    var ag = Object.FindObjectsByType<PipaVerse.AgendaNpc>(FindObjectsSortMode.None).Where(a => a.isActiveAndEnabled).ToList();
    int agAnd = ag.Count(a => a.GetComponent<NavMeshAgent>() is NavMeshAgent n && n.enabled && n.velocity.magnitude > 0.3f);
    return $"Morador (ambiente): {ms.Length} = parados por atividade {parados} + andarilhos {andarilhos} (andaram {andaram}); com agenda {ag.Count}, andando agora {agAnd}";
  }
}
