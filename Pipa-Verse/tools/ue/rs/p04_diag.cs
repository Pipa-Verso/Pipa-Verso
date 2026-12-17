// 23/11/2026 (P04): diagnóstico no Play (só leitura). @ARG@ = "cam" | "lod <nome>" | "anim <nome>"
// cam: onde está a Camera.main e o jogador. lod: estado do LodPersonagens para o Animator visível do NPC <nome> (cada, meu, enabled,
// distância à câmera). anim: grafo do Personagem, Animator, bones mudando entre dois Update manuais.
using UnityEngine; using UnityEditor; using System.Linq; using System.Reflection; using System.Collections;
public static class Script {
  const string ARG = "@ARG@";
  const BindingFlags BF = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public | BindingFlags.Static;
  public static string Run() {
    if (!EditorApplication.isPlaying) return "fora do Play";
    var a = ARG.Split(new[] { ' ' }, 2); var sb = new System.Text.StringBuilder();
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var cam = Camera.main;
    if (a[0] == "cam") {
      sb.AppendLine($"jogador {j.transform.position:F1} | Camera.main {(cam != null ? cam.name + " " + cam.transform.position.ToString("F1") + " ativa=" + cam.isActiveAndEnabled : "NULL")}");
      foreach (var c in Camera.allCameras) sb.AppendLine($"  câmera {c.name} tag={c.tag} {c.transform.position:F1} depth={c.depth} on={c.isActiveAndEnabled}");
      return sb.ToString();
    }
    if (a[0] == "animc") {   // Animator com controlador (cão): Update manual desligado x ligado
      var go = GameObject.Find(a[1]); if (go == null) return "não achei " + a[1];
      var ac = go.GetComponentInChildren<Animator>(true); var sm = ac.GetComponentInChildren<SkinnedMeshRenderer>();
      var osso = sm.bones.Where(x => x != null).OrderBy(x => x.position.y).First(); var q0 = osso.localRotation;
      bool era = ac.enabled; ac.enabled = false; ac.Update(0.3f); var q1 = osso.localRotation;
      ac.enabled = true; ac.Update(0.3f); var q2 = osso.localRotation; ac.enabled = era;
      return $"{go.name} controlador={(ac.runtimeAnimatorController != null)} | Update(0,3) desligado: {Quaternion.Angle(q0, q1):0.0}° | ligado: {Quaternion.Angle(q1, q2):0.0}°";
    }
    var lod = Object.FindFirstObjectByType<PipaVerse.LodPersonagens>();
    var fAnims = typeof(PipaVerse.LodPersonagens).GetField("anims", BF);
    var lista = fAnims.GetValue(lod) as IList;
    var p = Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None).FirstOrDefault(x => x.name == a[1]);
    if (p == null) return "não achei " + a[1];
    var an = p.Animator;
    sb.AppendLine($"{p.name}: Personagem.enabled={p.enabled} Animacao={p.Animacao} Animator={(an != null ? an.name : "null")} enabled={(an != null && an.enabled)} cull={(an != null ? an.cullingMode.ToString() : "-")} d_cam={(cam != null ? Vector3.Distance(cam.transform.position, p.transform.position) : -1):0.0}");
    foreach (var o in lista) {
      var t = o.GetType(); var aa = t.GetField("a").GetValue(o) as Animator;
      if (aa != an) continue;
      sb.AppendLine($"  LOD: cada={t.GetField("cada").GetValue(o)} meu={t.GetField("meu").GetValue(o)} fixo={t.GetProperty("fixo").GetValue(o)} clipe={t.GetField("clipe").GetValue(o)}");
    }
    var g = typeof(PipaVerse.Personagem).GetField("graph", BF).GetValue(p);
    var gi = (UnityEngine.Playables.PlayableGraph)g;
    sb.AppendLine($"  grafo válido={gi.IsValid()} tocando={(gi.IsValid() && gi.IsPlaying())} modo={(gi.IsValid() ? gi.GetTimeUpdateMode().ToString() : "-")}");
    if (a[0] == "anim" && an != null) {
      var perna = an.GetBoneTransform(HumanBodyBones.LeftUpperLeg); var r0 = perna.localRotation;
      bool era = an.enabled; an.enabled = false; an.Update(0.3f); var r1 = perna.localRotation;
      sb.AppendLine($"  Animator.Update(0,3) com Animator desligado: coxa girou {Quaternion.Angle(r0, r1):0.0}°");
      if (gi.IsValid()) { gi.Evaluate(0.3f); var r2 = perna.localRotation; sb.AppendLine($"  graph.Evaluate(0,3) com Animator desligado: coxa girou {Quaternion.Angle(r1, r2):0.0}°"); }
      // ligado + grafo em modo manual: Evaluate escreve?
      an.enabled = true;
      if (gi.IsValid()) { gi.SetTimeUpdateMode(UnityEngine.Playables.DirectorUpdateMode.Manual); var r3 = perna.localRotation; gi.Evaluate(0.3f); var r4 = perna.localRotation;
        sb.AppendLine($"  Animator LIGADO + grafo Manual + Evaluate(0,3): coxa girou {Quaternion.Angle(r3, r4):0.0}°"); gi.SetTimeUpdateMode(UnityEngine.Playables.DirectorUpdateMode.GameTime); }
      var r5 = perna.localRotation; an.Update(0.3f); sb.AppendLine($"  Animator LIGADO + Update(0,3): coxa girou {Quaternion.Angle(r5, perna.localRotation):0.0}°");
      an.enabled = era;
    }
    return sb.ToString();
  }
}
