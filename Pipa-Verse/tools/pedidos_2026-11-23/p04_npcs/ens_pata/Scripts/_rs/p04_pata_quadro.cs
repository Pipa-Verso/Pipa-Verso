// 25/11/2026 (P04_V5d, cão deslizando): DADOS POR QUADRO dos cães para achar o vTrote/vCorrida de cada raça FORA do Unity (mesmo método das pessoas:
// pata de apoio recuando em relação à raiz ÷ anim.speed = velocidade natural do clipe). @ARG@ = "<seg>" | "ler".
// Grava em medidas/pata_quadro.csv, para os cães (CaoDoDono) a até 40 m do jogador: t; nome; raça (nome do objeto); estado (clipe); anim.speed;
// raiz x,z; frente x,z; e as 4 pontas mais baixas da malha (as patas) x,y,z.
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { const string ARG = "@ARG@";
  const string ARQ = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p04_npcs/medidas/pata_quadro.csv";
  static List<(Component c, Animator an, Transform[] patas)> alvos = new List<(Component, Animator, Transform[])>(); static double t0, dur; static string id; static int quadro;
  static System.Text.StringBuilder sb;
  public static string Run() {
    if (ARG == "ler") return System.IO.File.Exists(ARQ) ? $"{System.IO.File.ReadAllLines(ARQ).Length - 1} linhas" : "sem arquivo";
    if (!EditorApplication.isPlaying) return "fora do Play";
    dur = double.Parse(ARG, System.Globalization.CultureInfo.InvariantCulture); var j = PipaVerse.Jogador.Atual; Vector3 pj = j != null ? j.transform.position : Vector3.zero;
    alvos.Clear();
    foreach (var c in Object.FindObjectsByType<PipaVerse.CaoDoDono>(FindObjectsSortMode.None)) {
      if ((c.transform.position - pj).sqrMagnitude > 40f * 40f) continue;
      var an = c.GetComponentInChildren<Animator>(); var smr = c.GetComponentInChildren<SkinnedMeshRenderer>(); if (an == null || smr == null) continue;
      var patas = smr.bones.Where(b => b != null).OrderBy(b => b.position.y).Take(4).ToArray(); alvos.Add((c, an, patas));
    }
    sb = new System.Text.StringBuilder("t;nome;estado;anim_speed;raiz_x;raiz_z;frente_x;frente_z;p0_x;p0_y;p0_z;p1_x;p1_y;p1_z;p2_x;p2_y;p2_z;p3_x;p3_y;p3_z\n");
    t0 = EditorApplication.timeSinceStartup; id = System.Guid.NewGuid().ToString(); SessionState.SetString("p04_pata", id);
    EditorApplication.update -= Tick; EditorApplication.update += Tick; return $"{alvos.Count} cães: " + string.Join(", ", alvos.Select(x => x.c.name));
  }
  static void Tick() {
    if (SessionState.GetString("p04_pata", "") != id || !EditorApplication.isPlaying) { EditorApplication.update -= Tick; return; }
    if (Time.frameCount == quadro) return; quadro = Time.frameCount; var ci = System.Globalization.CultureInfo.InvariantCulture; float t = (float)(EditorApplication.timeSinceStartup - t0);
    foreach (var (c, an, patas) in alvos) {
      if (c == null || an == null) continue; var ci0 = an.GetCurrentAnimatorClipInfo(0); string est = ci0.Length > 0 ? ci0[0].clip.name : "-";
      var r = c.transform.position; var fw = c.transform.forward;
      var lin = new List<string> { t.ToString("0.000", ci), c.name, est, an.speed.ToString("0.000", ci), r.x.ToString("0.0000", ci), r.z.ToString("0.0000", ci), fw.x.ToString("0.000", ci), fw.z.ToString("0.000", ci) };
      foreach (var p in patas) { var q = p != null ? p.position : Vector3.zero; lin.Add(q.x.ToString("0.0000", ci)); lin.Add(q.y.ToString("0.0000", ci)); lin.Add(q.z.ToString("0.0000", ci)); }
      sb.AppendLine(string.Join(";", lin));
    }
    if (t < dur) return;
    EditorApplication.update -= Tick; System.IO.File.WriteAllText(ARQ, sb.ToString());
  }
}
