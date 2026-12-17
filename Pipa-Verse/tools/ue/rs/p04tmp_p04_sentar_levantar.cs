// 25/11/2026 (P04 SENTAR). grafos sentarh9_praca =
//   "reg <tag> <seg> <nome1|nome2>"  registro quadro a quadro do sentar/levantar (raiz x pés): fase (Morador.seatPhase), clipe, raiz x/z, quadril x/y/z,
//                                    pé esquerdo e direito (osso) x/y/z. Grava medidas/lev_<tag>.csv. Não muda nada no jogo.
//   "grafos <tag>"                   censo dos grafos de animação dos NPCs Genies (Personagem.npcGenies) a até 80 m do jogador: modo de tempo, IsPlaying,
//                                    e se o tempo do clipe atual avançou em 0,5 s. Grava medidas/grafos_<tag>.txt (lista os parados).
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using System.Globalization; using System.Reflection; using UnityEngine.Animations; using UnityEngine.Playables;
public static class Script { const string ARG = "grafos sentarh9_praca";
  const string PASTA = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p04_npcs/medidas/";
  static readonly CultureInfo CI = CultureInfo.InvariantCulture; const BindingFlags B = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
  static List<PipaVerse.Morador> alvos; static System.Text.StringBuilder sb; static double t0, dur; static string tag, id; static int quadro;
  static Dictionary<PipaVerse.Personagem, double> tAntes; static List<PipaVerse.Personagem> pers;
  static object V(object o, string n) { if (o == null) return null; var f = o.GetType().GetField(n, B); return f != null ? f.GetValue(o) : null; }
  static string F(float x) => x.ToString("0.0000", CI);
  static double TClipe(PipaVerse.Personagem p) { try { if ((bool)V(p, "temAtual")) return ((AnimationClipPlayable)V(p, "atual")).GetTime(); } catch { } return double.NaN; }
  public static string Run() {
    if (!EditorApplication.isPlaying) return "fora do Play";
    var a = ARG.Split(new[] { ' ' }, 4); tag = a[1]; id = System.Guid.NewGuid().ToString(); SessionState.SetString("p04_sl", id); t0 = EditorApplication.timeSinceStartup; quadro = -1;
    if (a[0] == "grafos") {
      var j = PipaVerse.Jogador.Atual; Vector3 pj = j != null ? j.transform.position : Vector3.zero;
      pers = Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None).Where(p => p != null && p.enabled && p.npcGenies && p.Animator != null && (p.transform.position - pj).sqrMagnitude < 80f * 80f).ToList();
      tAntes = pers.ToDictionary(p => p, p => TClipe(p)); alvos = null; dur = 0.5;
      EditorApplication.update -= Tick; EditorApplication.update += Tick; return $"censo de grafos {tag}: {pers.Count} NPCs";
    }
    dur = double.Parse(a[2], CI); var nomes = a[3].Split('|');
    alvos = Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsSortMode.None).Where(m => m != null && nomes.Any(n => n.Length > 0 && m.name.Contains(n))).Take(8).ToList();
    sb = new System.Text.StringBuilder("t;quadro;nome;fase;clipe;raiz_x;raiz_z;quadril_x;quadril_y;quadril_z;peE_x;peE_y;peE_z;peD_x;peD_y;peD_z\n");
    EditorApplication.update -= Tick; EditorApplication.update += Tick; return $"registro levantar {tag}: {string.Join(", ", alvos.Select(x => x.name))} por {dur:F0} s";
  }
  static void Tick() {
    if (SessionState.GetString("p04_sl", "") != id || !EditorApplication.isPlaying) { EditorApplication.update -= Tick; return; }
    double t = EditorApplication.timeSinceStartup - t0;
    if (alvos == null) {
      if (t < dur) return; EditorApplication.update -= Tick; var o = new System.Text.StringBuilder(); int parados = 0, naoToca = 0, manual = 0;
      foreach (var p in pers) { if (p == null) continue; string modo = "-"; bool toca = false; try { var g = (PlayableGraph)V(p, "graph"); if (g.IsValid()) { modo = g.GetTimeUpdateMode().ToString(); toca = g.IsPlaying(); } else modo = "INVALIDO"; } catch { }
        double ta = tAntes[p], tb = TClipe(p); bool andou = !double.IsNaN(ta) && !double.IsNaN(tb) && System.Math.Abs(tb - ta) > 1e-4; if (!toca) naoToca++; if (modo == "Manual") manual++;
        bool umaVez = p.Terminou();
        if (!andou && !umaVez) { parados++; o.Append($"  PARADO {p.name} | {p.Animacao} t {tb.ToString("0.000", CI)} | modo {modo} IsPlaying {toca} | Animator {p.Animator.name} ligado {p.Animator.enabled} | dist câmera {(Camera.main != null ? (Camera.main.transform.position - p.transform.position).magnitude : -1f):F0} m\n"); } }
      System.IO.File.WriteAllText(PASTA + "grafos_" + tag + ".txt", $"NPCs Genies a 80 m: {pers.Count} | IsPlaying falso: {naoToca} | modo Manual: {manual} | tempo do clipe PARADO em 0,5 s (sem ser clipe de uma vez terminado): {parados}\n" + o); return; }
    if (Time.frameCount == quadro) return; quadro = Time.frameCount;
    foreach (var m in alvos) { if (m == null || m.model == null) continue; var an = m.model.Animator; if (an == null || !an.isHuman) continue;
      Transform h = an.GetBoneTransform(HumanBodyBones.Hips), e = an.GetBoneTransform(HumanBodyBones.LeftFoot), d = an.GetBoneTransform(HumanBodyBones.RightFoot); if (h == null || e == null || d == null) continue;
      var r = m.transform.position;
      sb.Append(((float)t).ToString("0.000", CI)).Append(';').Append(quadro).Append(';').Append(m.name).Append(';').Append((V(m, "seatPhase") as string) ?? "-").Append(';').Append(m.model.Animacao ?? "-").Append(';')
        .Append(F(r.x)).Append(';').Append(F(r.z)).Append(';').Append(F(h.position.x)).Append(';').Append(F(h.position.y)).Append(';').Append(F(h.position.z)).Append(';')
        .Append(F(e.position.x)).Append(';').Append(F(e.position.y)).Append(';').Append(F(e.position.z)).Append(';').Append(F(d.position.x)).Append(';').Append(F(d.position.y)).Append(';').Append(F(d.position.z)).Append('\n'); }
    if (t < dur) return; EditorApplication.update -= Tick; System.IO.File.WriteAllText(PASTA + "lev_" + tag + ".csv", sb.ToString());
  }
}
