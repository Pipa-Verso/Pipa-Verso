// 25/11/2026 (P04 SENTAR): sonda quadro a quadro de QUEM põe a pose de um NPC mandado sentar no banco. sentarh9_banco 30 Morador da cidade 35 = "<tag> <seg> <parte do nome>".
// Por <seg> s, todo quadro: fase da AgendaNpc, clipe pedido (Animacao) e clipe real (nomeReal), tempo do clipe atual, mistura (fadeT/fadeDur),
// clipe anterior ainda ligado, pesos do mixer, modo de tempo do grafo (GameTime/Manual) e se toca, Animator ligado, y do quadril, ângulo da coxa
// com a vertical, PesNoChaoNpc (suspenso, elevacao, ElevacaoAplicada, coxaAlto, quadril "deixado" = Animator não escreveu) e AssentoNpc
// (Medido, Valendo, Subida, Frente). Grava medidas/sonda_<tag>.csv. Não muda nada no jogo.
using UnityEngine; using UnityEditor; using System.Linq; using System.Globalization; using System.Reflection; using UnityEngine.Animations; using UnityEngine.Playables;
public static class Script { const string ARG = "sentarh9_banco 30 Morador da cidade 35";
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p04_npcs/medidas/";
  static readonly CultureInfo CI = CultureInfo.InvariantCulture; const BindingFlags B = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
  static PipaVerse.Personagem p; static System.Text.StringBuilder sb; static double t0, dur; static string tag, id; static int quadro;
  static object V(object o, string n) { if (o == null) return null; var t = o.GetType(); var f = t.GetField(n, B); if (f != null) return f.GetValue(o); var pr = t.GetProperty(n, B); return pr != null ? pr.GetValue(o) : null; }
  static string S(object v) { if (v == null) return "-"; if (v is float x) return x.ToString("0.0000", CI); if (v is double d) return d.ToString("0.000", CI); if (v is bool b) return b ? "1" : "0"; return v.ToString().Replace(';', ','); }
  public static string Run() {
    if (!EditorApplication.isPlaying) return "fora do Play";
    var a = ARG.Split(new[] { ' ' }, 3); tag = a[0]; dur = double.Parse(a[1], CI);
    var mor = Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsSortMode.None).FirstOrDefault(x => x != null && x.name.Contains(a[2]));
    p = mor != null ? mor.model : null; if (p == null) return "não achei " + a[2];
    sb = new System.Text.StringBuilder("t;quadro;agenda_fase;pedido;real;t_clipe;fadeT;fadeDur;tem_anterior;clipe_anterior;peso0;peso1;grafo_modo;grafo_toca;pers_ligado;animator;animator_ligado;quadril_y;coxa_graus;pes_obj;suspenso;elevacao;elev_aplic;coxaAlto;deixado;ass_medido;ass_valendo;ass_subida;ass_frente;componentes\n");
    t0 = EditorApplication.timeSinceStartup; id = System.Guid.NewGuid().ToString(); SessionState.SetString("p04_ss", id); quadro = -1;
    EditorApplication.update -= Tick; EditorApplication.update += Tick;
    return $"sonda {tag}: {mor.name} por {dur:F0} s";
  }
  static void Tick() {
    if (SessionState.GetString("p04_ss", "") != id || !EditorApplication.isPlaying) { EditorApplication.update -= Tick; return; }
    if (Time.frameCount == quadro) return; bool primeiro = quadro < 0; quadro = Time.frameCount; float t = (float)(EditorApplication.timeSinceStartup - t0);
    if (p != null) {
      var mor = p.GetComponentInParent<PipaVerse.Morador>(); var an = p.Animator; var ag = mor != null ? mor.GetComponent<PipaVerse.AgendaNpc>() : null;
      var pes = mor != null ? mor.GetComponent<PipaVerse.Avatares.PesNoChaoNpc>() : null; var ass = mor != null ? mor.GetComponent<PipaVerse.AssentoNpc>() : null;
      string tClipe = "-", ant = "-", p0 = "-", p1 = "-", modo = "-", toca = "-";
      try { if ((bool)V(p, "temAtual")) tClipe = ((AnimationClipPlayable)V(p, "atual")).GetTime().ToString("0.000", CI); } catch { }
      try { if ((bool)V(p, "temAnterior")) ant = ((AnimationClipPlayable)V(p, "anterior")).GetAnimationClip().name; } catch { }
      try { var mx = (AnimationMixerPlayable)V(p, "mixer"); p0 = mx.GetInputWeight(0).ToString("0.00", CI); p1 = mx.GetInputWeight(1).ToString("0.00", CI); } catch { }
      try { var g = (PlayableGraph)V(p, "graph"); if (g.IsValid()) { modo = g.GetTimeUpdateMode().ToString(); toca = g.IsPlaying() ? "1" : "0"; } else modo = "INVALIDO"; } catch { }
      Transform hips = an != null && an.isHuman ? an.GetBoneTransform(HumanBodyBones.Hips) : null, cx = an != null && an.isHuman ? an.GetBoneTransform(HumanBodyBones.LeftUpperLeg) : null, jx = an != null && an.isHuman ? an.GetBoneTransform(HumanBodyBones.LeftLowerLeg) : null;
      var deix = V(pes, "quadrilDeixado");
      string comps = primeiro && mor != null ? string.Join(" ", mor.GetComponents<MonoBehaviour>().Where(c => c != null).Select(c => c.GetType().Name + (c.enabled ? "" : "(off)"))) : "";
      sb.Append(t.ToString("0.000", CI)).Append(';').Append(quadro).Append(';').Append(S(V(ag, "fase"))).Append(';').Append(p.Animacao ?? "-").Append(';').Append(S(V(p, "nomeReal"))).Append(';').Append(tClipe).Append(';')
        .Append(S(V(p, "fadeT"))).Append(';').Append(S(V(p, "fadeDur"))).Append(';').Append(S(V(p, "temAnterior"))).Append(';').Append(ant).Append(';').Append(p0).Append(';').Append(p1).Append(';').Append(modo).Append(';').Append(toca).Append(';')
        .Append(S(p.enabled)).Append(';').Append(an != null ? an.name : "-").Append(';').Append(an != null ? S(an.enabled) : "-").Append(';').Append(hips != null ? hips.position.y.ToString("0.0000", CI) : "-").Append(';')
        .Append(cx != null && jx != null ? Vector3.Angle(jx.position - cx.position, Vector3.down).ToString("0.0", CI) : "-").Append(';')
        .Append(pes != null ? pes.name + (pes.isActiveAndEnabled ? "" : "(off)") : "SEM").Append(';').Append(S(V(pes, "suspenso"))).Append(';').Append(S(V(pes, "elevacao"))).Append(';').Append(S(V(pes, "ElevacaoAplicada"))).Append(';').Append(S(V(pes, "coxaAlto"))).Append(';')
        .Append(deix != null ? "1" : "0").Append(';').Append(S(V(ass, "Medido"))).Append(';').Append(S(V(ass, "Valendo"))).Append(';').Append(S(V(ass, "Subida"))).Append(';').Append(S(V(ass, "Frente"))).Append(';').Append(comps).Append('\n');
    }
    if ((EditorApplication.timeSinceStartup - t0) < dur) return;
    EditorApplication.update -= Tick; System.IO.File.WriteAllText(PASTA + "sonda_" + tag + ".csv", sb.ToString());
  }
}
