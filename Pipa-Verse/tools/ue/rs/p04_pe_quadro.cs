// 25/11/2026 (P04_V4): DADOS POR QUADRO para achar a causa do deslizar FORA do Unity (sem patch às cegas). @ARG@ = "<seg>" | "ler".
// Escolhe 2 empinadores e 1 morador (Personagem Genies, os mais perto do jogador), manda cada um andar em LINHA RETA 14 m à frente
// (NavMeshAgent do PersonagemMovel / NavegacaoNpc.IrPara) e grava, por quadro, em medidas/pe_quadro.csv:
// t; nome; clipe; fase (0..1 do clipe atual); velocidade do clipe; raiz x,z; pé E x,y,z; pé D x,y,z; frente x,z; deltaTime.
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection; using System.Collections.Generic;
using UnityEngine.Animations; using UnityEngine.Playables;
public static class Script { const string ARG = "@ARG@";
  const string ARQ = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p04_npcs/medidas/pe_quadro.csv";
  static readonly FieldInfo fAtual = typeof(PipaVerse.Personagem).GetField("atual", BindingFlags.NonPublic | BindingFlags.Instance);
  static List<PipaVerse.Personagem> alvos = new List<PipaVerse.Personagem>(); static double t0, dur; static string id; static int quadro;
  static System.Text.StringBuilder sb;
  public static string Run() {
    if (ARG == "ler") return System.IO.File.Exists(ARQ) ? $"{System.IO.File.ReadAllLines(ARQ).Length - 1} linhas em pe_quadro.csv" : "sem arquivo";
    if (!EditorApplication.isPlaying) return "fora do Play";
    dur = double.Parse(ARG, System.Globalization.CultureInfo.InvariantCulture);
    var j = PipaVerse.Jogador.Atual; Vector3 pj = j != null ? j.transform.position : Vector3.zero;
    var todos = Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None).Where(p => p.enabled && p.npcGenies && p.Animator != null && p.Animator.isHuman)
                      .OrderBy(p => (p.transform.position - pj).sqrMagnitude).ToList();
    alvos = todos.Where(p => p.GetComponent<PipaVerse.EmpinarComoJogador>() != null).Take(2).ToList();
    // 25/11 V5d: 2 moradores que ANDAM (têm NavegacaoNpc) — a V5c pegou um morador sentado sem navegação
    alvos.AddRange(todos.Where(p => p.GetComponent<PipaVerse.Morador>() != null && p.GetComponent<PipaVerse.EmpinarComoJogador>() == null && p.GetComponent<PipaVerse.NavegacaoNpc>() != null && !(p.Animacao ?? "").StartsWith("sentado")).Take(2));
    var ret = new System.Text.StringBuilder("andando em reta: ");
    foreach (var p in alvos) {
      var fr = p.transform.forward; fr.y = 0; fr.Normalize(); var alvo = p.transform.position + fr * 14f;
      if (UnityEngine.AI.NavMesh.SamplePosition(alvo, out var h, 3f, UnityEngine.AI.NavMesh.AllAreas)) alvo = h.position;
      var mov = p.GetComponent<PipaVerse.Demo.PersonagemMovel>(); var nav = p.GetComponent<PipaVerse.NavegacaoNpc>();
      // 25/11 (P04, depois da V5d): pelo Ir() do jogo — o SetDestination direto deixava indo=false, o PersonagemMovel.cs:125 saía cedo
      // (travaAnim do empinador) e o corpo andava com pipa_parado: os 280/625 cm da V5d eram da FERRAMENTA, não do jogo
      if (mov != null && mov.agente != null && mov.agente.enabled && mov.agente.isOnNavMesh) mov.Ir(alvo, 1.4f);
      else if (nav != null) nav.IrPara(alvo);
      ret.Append($"{p.name} ({(mov != null ? "PersonagemMovel" : nav != null ? "NavegacaoNpc" : "?")}) ");
    }
    sb = new System.Text.StringBuilder("t;nome;clipe;fase;vel_clipe;raiz_x;raiz_z;peE_x;peE_y;peE_z;peD_x;peD_y;peD_z;frente_x;frente_z;dt;humanScale;lossyY;vel_agente\n");
    t0 = EditorApplication.timeSinceStartup; id = System.Guid.NewGuid().ToString(); SessionState.SetString("p04_pq", id);
    EditorApplication.update -= Tick; EditorApplication.update += Tick;
    return ret.ToString();
  }
  // 25/11 (P04): velocidade do agente (NavMeshAgent do PersonagemMovel ou do NavegacaoNpc) — o casamento clipe × agente
  static float VelAgente(PipaVerse.Personagem p) { var ag = p.GetComponentInParent<UnityEngine.AI.NavMeshAgent>(); if (ag == null || !ag.enabled) return -1f; var v = ag.velocity; v.y = 0; return v.magnitude; }
  static void Tick() {
    if (SessionState.GetString("p04_pq", "") != id || !EditorApplication.isPlaying) { EditorApplication.update -= Tick; return; }
    if (Time.frameCount == quadro) return; quadro = Time.frameCount;
    var ci = System.Globalization.CultureInfo.InvariantCulture; float t = (float)(EditorApplication.timeSinceStartup - t0);
    foreach (var p in alvos) {
      if (p == null || p.Animator == null) continue; var an = p.Animator;
      var e = an.GetBoneTransform(HumanBodyBones.LeftFoot); var d = an.GetBoneTransform(HumanBodyBones.RightFoot); if (e == null || d == null) continue;
      float fase = -1f, vel = -1f;
      try { var pl = (AnimationClipPlayable)fAtual.GetValue(p); if (pl.IsValid()) { var c = pl.GetAnimationClip(); fase = c != null && c.length > 0 ? (float)(pl.GetTime() % c.length / c.length) : -1f; vel = (float)pl.GetSpeed(); } } catch { }
      var r = p.transform.position; var fw = p.transform.forward;
      sb.AppendLine(string.Join(";", new[] { t.ToString("0.000", ci), p.name, p.Animacao ?? "-", fase.ToString("0.000", ci), vel.ToString("0.000", ci),
        r.x.ToString("0.0000", ci), r.z.ToString("0.0000", ci), e.position.x.ToString("0.0000", ci), e.position.y.ToString("0.0000", ci), e.position.z.ToString("0.0000", ci),
        d.position.x.ToString("0.0000", ci), d.position.y.ToString("0.0000", ci), d.position.z.ToString("0.0000", ci), fw.x.ToString("0.000", ci), fw.z.ToString("0.000", ci), Time.deltaTime.ToString("0.0000", ci),
        an.humanScale.ToString("0.0000", ci), an.transform.lossyScale.y.ToString("0.0000", ci), VelAgente(p).ToString("0.000", ci) }));
    }
    if (t < dur) return;
    EditorApplication.update -= Tick; System.IO.File.WriteAllText(ARQ, sb.ToString());
  }
}
