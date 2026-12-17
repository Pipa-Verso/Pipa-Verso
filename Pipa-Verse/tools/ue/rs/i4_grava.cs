// 11/11/2026 item4: grava (a cada 10 quadros, por N s, depois do LateUpdate) altura do quadril do Genies, do motor, ajuste e elevação.
// Arg i4_grava.txt: "ligar N" ou "ler". Guarda no AppDomain (o rs compila um assembly novo a cada chamada).
using UnityEngine; using System.Linq; using System.IO; using System.Text; using System.Reflection; using UnityEngine.Rendering;
public static class Script {
  public static string Run() { var arg = File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/rs/i4_grava.txt").Trim().Split(' ');
    if (arg[0] == "ler") { var s = System.AppDomain.CurrentDomain.GetData("i4_log") as StringBuilder; return s == null ? "nada" : s.ToString(); }
    var mo = Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).First(m => m.name == "Morador sentado");
    var av = mo.GetComponent<PipaVerse.Avatares.AvatarJogador>(); var pes = mo.GetComponent<PipaVerse.Avatares.PesNoChaoNpc>();
    var hips = av.AnimatorVisivel.GetBoneTransform(HumanBodyBones.Hips); var pe = av.AnimatorVisivel.GetBoneTransform(HumanBodyBones.LeftFoot);
    Transform hm = null; foreach (var t in mo.model.Animator.GetComponentsInChildren<Transform>(true)) if (t.name == "Hips") { hm = t; break; }
    var sb = new StringBuilder(); System.AppDomain.CurrentDomain.SetData("i4_log", sb); float fim = Time.time + float.Parse(arg[1]); int q = 0;
    var fPh = typeof(PipaVerse.Morador).GetField("seatPhase", BindingFlags.Instance | BindingFlags.NonPublic);
    System.Action<ScriptableRenderContext, System.Collections.Generic.List<Camera>> h = null;
    h = (ctx, cams) => { if (Time.time > fim || mo == null || hips == null) { RenderPipelineManager.beginContextRendering -= h; return; } if (++q % 10 != 0) return;
      sb.AppendLine($"{Time.time:F1} {fPh.GetValue(mo)} {mo.model.Animacao} quadril {hips.position.y - 6f:F3} motor {(hm != null ? hm.position.y - 6f : -1):F3} pe {pe.position.y - 6f:F3} ajuste {pes.Ajuste:F3} elev {pes.ElevacaoAplicada:F3} susp {pes.suspenso}"); };
    RenderPipelineManager.beginContextRendering += h; return "gravando " + arg[1] + " s"; } }
