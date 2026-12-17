// o12k: no Play, cada porta da Vila (lugar do LugaresCidade): o ponto da porta liga por NavMesh a um ponto 8 m para fora (rua)?
// e a um ponto de referência da calçada da Praça (centro do bairro)? Mostra as ilhas.
using UnityEngine; using UnityEngine.AI; using System.Text; using System.Collections.Generic;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play";
  var lc = PipaVerse.LugaresCidade.Instancia; var path = new NavMeshPath(); int n = 0, ok8 = 0, okRef = 0, ok25 = 0; var sb = new StringBuilder(); var ruins = new List<string>();
  NavMesh.SamplePosition(new Vector3(771f, 0.2f, 40f), out var refH, 30f, NavMesh.AllAreas);
  foreach (var l in lc.lugares) {
    if (l.tipo != PipaVerse.LugaresCidade.Tipo.Porta || !l.nome.StartsWith("CasaNova_VilaPraca_")) continue; n++;
    var fora = l.chegada - l.olhar * 8f; bool a = false;
    if (NavMesh.SamplePosition(fora, out var h, 3f, NavMesh.AllAreas)) { NavMesh.CalculatePath(l.chegada, h.position, NavMesh.AllAreas, path); a = path.status == NavMeshPathStatus.PathComplete; }
    if (a) ok8++;
    NavMesh.CalculatePath(l.chegada, refH.position, NavMesh.AllAreas, path); bool b = path.status == NavMeshPathStatus.PathComplete; if (b) okRef++;
    bool c = false; for (int k = 0; k < 8 && !c; k++) { var dd = Quaternion.Euler(0, k * 45f, 0) * Vector3.forward; if (NavMesh.SamplePosition(l.chegada + dd * 25f, out var h2, 5f, NavMesh.AllAreas) && (h2.position - l.chegada).magnitude > 18f) { NavMesh.CalculatePath(l.chegada, h2.position, NavMesh.AllAreas, path); c = path.status == NavMeshPathStatus.PathComplete; } }
    if (c) ok25++;
    if (!c) ruins.Add($"{l.nome.Replace("CasaNova_VilaPraca_", "")} p={l.pos:F0} 8m={a} praça={b} ({path.status})");
  }
  return $"portas Vila {n}: ligam 8 m para fora {ok8}, ligam ao centro da Praça {okRef}, ligam a algum ponto a 18-30 m {ok25}\n" + string.Join("\n", ruins.GetRange(0, Mathf.Min(40, ruins.Count)));
} }
