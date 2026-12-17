// O12L (16/11): no Play — das portas da Vila (LugaresCidade, casas CasaNova_VilaPraca_*): para quantas há CAMINHO COMPLETO no NavMesh
// a partir de um ponto de calçada a 20–40 m (o morador chega na porta?). Também: moradores com agenda andando agora.
using UnityEngine; using UnityEngine.AI; using System.Linq; using System.Text; using System.Collections.Generic;
public static class Script {
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var lc = PipaVerse.LugaresCidade.Instancia; if (lc == null || !lc.Pronto) return "LugaresCidade não pronto";
    var portas = lc.lugares.Where(l => l.tipo == PipaVerse.LugaresCidade.Tipo.Porta && l.nome.StartsWith("CasaNova_VilaPraca_")).ToList();
    int ok = 0, falha = 0; var path = new NavMeshPath(); var sb = new StringBuilder();
    foreach (var l in portas) {
      bool achou = false;
      for (int a = 0; a < 16 && !achou; a++) { float g = a * Mathf.PI / 8f; var q = l.chegada + new Vector3(Mathf.Cos(g), 0, Mathf.Sin(g)) * 25f;
        if (!NavMesh.SamplePosition(q, out var h, 3f, NavMesh.AllAreas)) continue;
        if (NavMesh.CalculatePath(h.position, l.chegada, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete) achou = true; }
      if (achou) ok++; else { falha++; if (sb.Length < 400) sb.Append(l.nome + " "); }
    }
    var ag = Object.FindObjectsByType<PipaVerse.AgendaNpc>(FindObjectsSortMode.None).Where(x => x.isActiveAndEnabled).ToList();
    int andando = ag.Count(x => x.GetComponent<NavMeshAgent>() is NavMeshAgent n && n.enabled && n.velocity.magnitude > 0.3f);
    return $"portas da Vila {portas.Count}: com caminho completo {ok}, sem caminho {falha} {sb}\nmoradores com agenda {ag.Count}, andando agora {andando}";
  }
}
