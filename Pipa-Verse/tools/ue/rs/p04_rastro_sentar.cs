// 25/11/2026 (P04_V5c): RASTRO por quadro do sentar no banco, para provar a causa do corpo ~4–6 cm abaixo do calculado. @ARG@ = "<NPC> <seg> <tag>".
// Por quadro: clipe, AssentoNpc (Medido, Valendo, Dentro, Bumbum, subida medida/suave), PesNoChaoNpc (suspenso, ajuste, congelado, elevacao,
// ElevacaoAplicada, CorrecaoSentado) e a altura do osso do quadril. Grava medidas/rastro_<tag>.csv.
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection;
public static class Script { const string ARG = "@ARG@";
  const BindingFlags BF = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
  static PipaVerse.Personagem p; static PipaVerse.AssentoNpc a; static PipaVerse.AgendaNpc agRef; static Component pes; static double t0, dur; static string id, arq; static int quadro;
  static System.Text.StringBuilder sb;
  static string V(object o, string nome) { if (o == null) return "?"; var t = o.GetType(); var f = t.GetField(nome, BF); var pr = t.GetProperty(nome, BF);
    var v = f != null ? f.GetValue(o) : pr != null ? pr.GetValue(o) : null; return v is float fv ? fv.ToString("0.0000", System.Globalization.CultureInfo.InvariantCulture) : v?.ToString() ?? "?"; }
  public static string Run() {
    if (!EditorApplication.isPlaying) return "fora do Play";
    var w = ARG.Split(' '); var tag = w[w.Length - 1]; dur = double.Parse(w[w.Length - 2], System.Globalization.CultureInfo.InvariantCulture); var nome = string.Join(" ", w.Take(w.Length - 2));
    var m = Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsSortMode.None).FirstOrDefault(x => x.name.Replace("(Clone)", "").Trim() == nome);
    if (m == null) return "não achei " + nome;
    p = m.model; pes = m.GetComponent<PipaVerse.Avatares.PesNoChaoNpc>();
    // 25/11 V5c: o AssentoNpc é posto no objeto do AgendaNpc (AgendaNpc.cs:226); procura nele, no Morador e nos parentes
    var ag = Object.FindObjectsByType<PipaVerse.AgendaNpc>(FindObjectsSortMode.None).FirstOrDefault(x => x.name.Replace("(Clone)", "").Trim() == nome);
    a = (ag != null ? ag.GetComponent<PipaVerse.AssentoNpc>() : null) ?? m.GetComponentInChildren<PipaVerse.AssentoNpc>(true) ?? m.GetComponentInParent<PipaVerse.AssentoNpc>();
    agRef = ag;
    arq = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p04_npcs/medidas/rastro_" + tag + ".csv";
    sb = new System.Text.StringBuilder("t;clipe;medido;valendo;dentro;bumbum;subidaMed;subidaSuave;suspenso;ajuste;congelado;elevacao;ElevacaoAplicada;CorrecaoSentado;quadril_y\n");
    t0 = EditorApplication.timeSinceStartup; id = System.Guid.NewGuid().ToString(); SessionState.SetString("p04_rastro", id);
    EditorApplication.update -= Tick; EditorApplication.update += Tick; return $"rastro de {nome} por {dur} s -> {arq}";
  }
  static void Tick() {
    if (SessionState.GetString("p04_rastro", "") != id || !EditorApplication.isPlaying || p == null) { EditorApplication.update -= Tick; return; }
    if (a == null && agRef != null) a = agRef.GetComponent<PipaVerse.AssentoNpc>();
    if (Time.frameCount == quadro) return; quadro = Time.frameCount; var ci = System.Globalization.CultureInfo.InvariantCulture;
    var hq = p.Animator != null && p.Animator.isHuman ? p.Animator.GetBoneTransform(HumanBodyBones.Hips) : null;
    sb.AppendLine(string.Join(";", ((float)(EditorApplication.timeSinceStartup - t0)).ToString("0.000", ci), p.Animacao ?? "-", V(a, "Medido"), V(a, "Valendo"), V(a, "Dentro"), V(a, "Bumbum"),
      V(a, "subidaMed"), V(a, "subidaSuave"), V(pes, "suspenso"), V(pes, "ajuste"), V(pes, "congelado"), V(pes, "elevacao"), V(pes, "ElevacaoAplicada"), V(pes, "CorrecaoSentado"), hq != null ? hq.position.y.ToString("0.0000", ci) : "?", (pes is Behaviour pb ? pb.isActiveAndEnabled.ToString() : "?"), (a != null ? a.isActiveAndEnabled.ToString() : "?")));
    if (EditorApplication.timeSinceStartup - t0 < dur) return;
    EditorApplication.update -= Tick; System.IO.File.WriteAllText(arq, sb.ToString());
  }
}
