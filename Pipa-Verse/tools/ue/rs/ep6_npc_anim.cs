// 04/12/2026 (ep. 6): SÓ NO PLAY, só leitura. Para os NPCs andando que deslizam (moço com o cachorro e 3 moradores), 12 amostras a
// cada 0,1 s: pé no espaço do NPC, tempo do clipe, modo do grafo, Animator ligado. Grava npc_anim.txt.
using System.Collections; using System.Linq; using System.Reflection; using System.Text; using UnityEngine; using UnityEngine.Playables;
public static class Script {
  public static string Run() { if (!Application.isPlaying) return "fora";
    Object.FindFirstObjectByType<PipaVerse.Jogo>().StartCoroutine(L()); return "lendo → npc_anim.txt"; }
  static IEnumerator L() { var sb = new StringBuilder();
    var ps = Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None).Where(p => p.name.Contains("Moço com o cachorro") || p.name == "Morador da cidade 32" || p.name == "Morador da cidade 23" || p.name == "Morador da cidade 46").ToList();
    var fG = typeof(PipaVerse.Personagem).GetField("graph", BindingFlags.NonPublic | BindingFlags.Instance);
    var fA = typeof(PipaVerse.Personagem).GetField("atual", BindingFlags.NonPublic | BindingFlags.Instance);
    for (int q = 0; q < 12; q++) { yield return new WaitForSeconds(0.1f);
      foreach (var p in ps) { var an = p.Animator; var pe = an != null && an.isHuman ? an.GetBoneTransform(HumanBodyBones.LeftFoot) : null;
        var g = (PlayableGraph)fG.GetValue(p); var at = (UnityEngine.Animations.AnimationClipPlayable)fA.GetValue(p);
        string tc = at.IsValid() ? at.GetTime().ToString("0.000") : "-";
        var lp = pe != null ? p.transform.InverseTransformPoint(pe.position) : Vector3.zero;
        sb.AppendLine($"{p.name} q{Time.frameCount} peLocal=({lp.x:0.000},{lp.y:0.000},{lp.z:0.000}) tClipe={tc} modo={(g.IsValid() ? g.GetTimeUpdateMode().ToString() : "-")} tocando={(g.IsValid() && g.IsPlaying())} animOn={(an != null && an.enabled)} clip={p.ClipeReal} dist={(p.transform.position - Camera.main.transform.position).magnitude:0}"); } }
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/episodios/ep06_cena4/npc_anim.txt", sb.ToString()); } }
