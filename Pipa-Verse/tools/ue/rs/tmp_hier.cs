using UnityEngine; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  var cont = new Dictionary<string, List<string>>();
  foreach (var p in Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None).Where(x => x.name.StartsWith("Empinador_"))) {
    var pes = p.GetComponentInChildren<PipaVerse.Avatares.PesNoChaoNpc>(true);
    string k = pes == null ? "sem PesNoChaoNpc" : $"pes em {(pes.gameObject == p.gameObject ? "raiz" : "filho " + pes.name)} | agente no mesmo={(pes.GetComponent<UnityEngine.AI.NavMeshAgent>() != null)} | personagem no mesmo={(pes.GetComponent<PipaVerse.Personagem>() != null)} | empinar no mesmo={(pes.GetComponent<PipaVerse.EmpinarComoJogador>() != null)} | limitador={(pes.GetComponent<PipaVerse.Avatares.LimitePernasNpc>() != null)}";
    if (!cont.ContainsKey(k)) cont[k] = new List<string>(); cont[k].Add(p.name.Substring(10));
  }
  return string.Join("\n", cont.Select(x => x.Value.Count + "x " + x.Key + " :: " + string.Join(",", x.Value.Take(8))));
} }
