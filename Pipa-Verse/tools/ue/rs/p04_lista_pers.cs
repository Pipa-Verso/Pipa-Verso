// 25/11/2026 (P04): diagnóstico do p04_natural — lista os Personagem perto do jogador com os campos do filtro.
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script {
  public static string Run() {
    if (!EditorApplication.isPlaying) return "fora do Play";
    var j = PipaVerse.Jogador.Atual; var pj = j != null ? j.transform.position : Vector3.zero;
    var sb = new System.Text.StringBuilder($"jogador {pj} | ");
    var todos = Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsInactive.Include, FindObjectsSortMode.None);
    sb.Append($"total {todos.Length} | ");
    foreach (var x in todos.OrderBy(x => (x.transform.position - pj).sqrMagnitude).Take(8)) {
      var an = x.Animator;
      sb.Append($"[{x.name} d={(x.transform.position - pj).magnitude:0} en={x.enabled} ativo={x.gameObject.activeInHierarchy} genies={x.npcGenies} anim={(an != null ? an.name : "null")} humano={(an != null && an.isHuman)} pe={(an != null && an.isHuman && an.GetBoneTransform(HumanBodyBones.LeftFoot) != null)} clip={x.Animacao} mor={(x.GetComponentInParent<PipaVerse.Morador>() != null)}] ");
    }
    return sb.ToString().Replace("\"", "'");
  }
}
