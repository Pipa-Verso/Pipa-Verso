using UnityEngine; using System.Linq;
public static class Script {
  public static string Run() {
    var sb = new System.Text.StringBuilder();
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>();
    var an = PipaVerse.CorpoLuta.Anim(j); sb.AppendLine("anim jogador: " + (an != null ? an.name + " avatar " + (an.avatar != null ? an.avatar.name : "-") : "NULL"));
    var pc = an != null ? an.GetComponentInParent<PipaVerse.PoseCalculadaGenies>() : null; sb.AppendLine("pc: " + (pc != null ? pc.name : "NULL"));
    if (an != null) sb.AppendLine("pcs nos filhos: " + string.Join(",", an.transform.root.GetComponentsInChildren<PipaVerse.PoseCalculadaGenies>(true).Select(p => p.name + "/" + p.transform.parent?.name)));
    foreach (var m in Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsSortMode.None).Where(m => m.name.Contains("telefone") || m.name.Contains("bebendo"))) {
      var av = m.GetComponent<PipaVerse.Avatares.AvatarJogador>();
      sb.AppendLine($"{m.name}: av={(av != null)} pronto={(av != null && av.Pronto)} animVis={(av != null && av.AnimatorVisivel != null)} anim={(PipaVerse.CorpoLuta.Anim(m) != null)}");
    }
    if (pc != null) { foreach (var c in new[]{"pose_kb_jab","pose_kb_direto","pose_kb_circular"}) { bool ok = pc.PontaDoGolpe(c, 6, 1f, out var L, out var o); sb.AppendLine($"{c}: {ok} {o} {L}"); } }
    return sb.ToString();
  }
}
