// 04/12/2026 (ep. 6): SÓ NO PLAY, só leitura. Por que o pé do NPC andando fica congelado (Morador 31, Senhor com o cachorro):
// Animator ligado? avatar/humano? grafo do Personagem é o que toca o Animator? saída válida? componentes no corpo. Grava congelado.txt.
using System.Linq; using System.Reflection; using System.Text; using UnityEngine; using UnityEngine.Playables; using UnityEngine.Animations;
public static class Script {
  public static string Run() { if (!Application.isPlaying) return "fora"; var sb = new StringBuilder();
    var lod = Object.FindFirstObjectByType<PipaVerse.LodPersonagens>();
    var listaF = lod != null ? lod.GetType().GetField("anims", BindingFlags.NonPublic | BindingFlags.Instance) : null;
    var lista = listaF != null ? listaF.GetValue(lod) as System.Collections.IList : null;
    foreach (var p in Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None).Where(p => p.name == "Empinador_Caio" || p.name == "Empinador_Igor")) {
      var g = (PlayableGraph)typeof(PipaVerse.Personagem).GetField("graph", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(p);
      var an = p.Animator; var anims = p.GetComponentsInChildren<Animator>(true);
      sb.AppendLine($"== {p.name} ativo={p.isActiveAndEnabled} animator={(an != null ? an.name : "null")} on={(an != null && an.enabled)} ativoGO={(an != null && an.gameObject.activeInHierarchy)} humano={(an != null && an.isHuman)} avatar={(an != null && an.avatar != null ? an.avatar.name : "-")} animadoresFilhos={anims.Length} [{string.Join(",", anims.Select(a => a.name + (a.enabled ? "" : "(off)")))}]");
      if (g.IsValid()) { sb.AppendLine($"  grafo {g.GetEditorName()} modo={g.GetTimeUpdateMode()} tocando={g.IsPlaying()} saidas={g.GetOutputCount()}");
        for (int i = 0; i < g.GetOutputCount(); i++) { var o = g.GetOutput(i); var ao = (AnimationPlayableOutput)o; sb.AppendLine($"  saída {i} alvo={(ao.GetTarget() != null ? ao.GetTarget().name : "null")} peso={o.GetWeight()} mesmoAnimator={ao.GetTarget() == an}"); } }
      var smr = p.GetComponentsInChildren<SkinnedMeshRenderer>(true); sb.AppendLine($"  malhas {smr.Length}: " + string.Join(", ", smr.Take(4).Select(s => s.name + (s.enabled && s.gameObject.activeInHierarchy ? "" : "(oculta)") + " root=" + (s.rootBone != null ? s.rootBone.name : "-"))));
      sb.AppendLine("  comps: " + string.Join(",", p.GetComponents<MonoBehaviour>().Select(c => c.GetType().Name + (c.enabled ? "" : "(off)"))));
      if (lista != null) foreach (var it in lista) { var t = it.GetType(); if (t.GetField("p").GetValue(it) as PipaVerse.Personagem == p) sb.AppendLine($"  LOD: cada={t.GetField("cada").GetValue(it)} meu={t.GetField("meu").GetValue(it)} acc={t.GetField("acc").GetValue(it)} maxDt={t.GetField("maxDt").GetValue(it)} a={( (t.GetField("a").GetValue(it) as Animator)?.name)}"); }
    }
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/episodios/ep06_cena4/congelado.txt", sb.ToString()); return "ok"; } }
