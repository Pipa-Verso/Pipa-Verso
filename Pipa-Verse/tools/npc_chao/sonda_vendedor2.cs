// 19/10/2026 — sonda 2 (EM PLAY, só por alguns quadros e devolve tudo): no vendedor da loja de rodas, liga/desliga cada
// componente de pose (PesNoChao IK, SemPenetracao, ObjetosNoVisual) e mede pé × piso. Grava tools/npc_chao/sonda2_<hhmmss>.txt
using System.Collections; using System.Linq; using System.Text; using UnityEngine;
public static class Script {
  static StringBuilder sb; static string arq;
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    var v = Object.FindObjectsByType<PipaVerse.Avatares.AvatarJogador>(FindObjectsSortMode.None).FirstOrDefault(a => a.name.StartsWith("Vendedor da Reelo"));
    if (v == null) return "sem vendedor";
    arq = "D:/Pipa Verse/Pipa-Verse/tools/npc_chao/sonda2_" + System.DateTime.Now.ToString("HHmmss") + ".txt"; sb = new StringBuilder();
    jogo.StartCoroutine(Rot(v)); return "sonda2 em " + v.name;
  }
  static string Med(PipaVerse.Avatares.AvatarJogador v) {
    var an = v.AnimatorVisivel; var pe = an.GetBoneTransform(HumanBodyBones.LeftFoot); var q = an.GetBoneTransform(HumanBodyBones.Hips);
    var pn = v.GetComponent<PipaVerse.Avatares.PesNoChaoNpc>(); var p = v.GetComponent<PipaVerse.Personagem>();
    return $"quadril {q.position.y:0.000} pé {pe.position.y:0.000} ajuste {pn.Ajuste:0.000} clipe '{p.Animacao}'";
  }
  static IEnumerator Rot(PipaVerse.Avatares.AvatarJogador v) {
    var comps = new Behaviour[] { v.GetComponent<PipaVerse.PesNoChao>(), v.GetComponent<PipaVerse.Avatares.SemPenetracao>(), (Behaviour)v.GetComponent("ObjetosNoVisual"), v.GetComponent<PipaVerse.Avatares.PesNoChaoNpc>() };
    var pesIk = v.GetComponent<PipaVerse.PesNoChao>();
    if (pesIk != null) sb.AppendLine($"PesNoChao(IK) on={pesIk.isActiveAndEnabled} raiz={(pesIk.raiz != null ? pesIk.raiz.name : "null")} depuracao='{pesIk.depuracao}' quadril={(typeof(PipaVerse.PesNoChao).GetField("quadril", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(pesIk) as Transform)?.parent?.parent?.name}");
    yield return new WaitForEndOfFrame(); sb.AppendLine("tudo ligado: " + Med(v));
    foreach (var c in comps) {
      if (c == null) continue; bool on = c.enabled; c.enabled = false;
      for (int i = 0; i < 5; i++) yield return new WaitForEndOfFrame();
      sb.AppendLine($"sem {c.GetType().Name}: " + Med(v));
      c.enabled = on; for (int i = 0; i < 3; i++) yield return new WaitForEndOfFrame();
    }
    sb.AppendLine("devolvido: " + Med(v));
    System.IO.File.WriteAllText(arq, sb.ToString());
  }
}
