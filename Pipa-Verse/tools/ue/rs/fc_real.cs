// 29/10: prova com o código INSTALADO (MontadorAvatar -> AvatarMontado -> FormaCorpo/FormaCorpoOssos), alto e baixo (NPC)
using UnityEngine; using PipaVerse.AvatarProprio;
public static class Script {
  public static string Run() {
    var sb = new System.Text.StringBuilder();
    foreach (var baixo in new[] { false, true })
      foreach (var masc in new[] { true, false }) {
        var rel = System.Diagnostics.Stopwatch.StartNew();
        var g = MontadorAvatar.Montar(MontadorAvatar.FichaPadrao(masc), "t", null, baixo);
        long ms = rel.ElapsedMilliseconds;
        var m = g.GetComponent<AvatarMontado>(); var an = g.GetComponentInChildren<Animator>(); var fx = g.GetComponent<FormaCorpoOssos>();
        float o = (an.GetBoneTransform(HumanBodyBones.LeftUpperArm).position - an.GetBoneTransform(HumanBodyBones.RightUpperArm).position).magnitude;
        int malhas = 0; foreach (var s in g.GetComponentsInChildren<SkinnedMeshRenderer>()) if (s.sharedMesh.name.Contains("_menin")) malhas++;
        sb.Append($"{(baixo ? "NPC" : "jogador")} {(masc ? "menino" : "menina")}: forma={m.Forma} ombro a ombro {o*100:F1} cm, malhas formadas {malhas}, FormaCorpoOssos={(fx != null && fx.enabled)}, {ms} ms\n");
        Object.DestroyImmediate(g);
      }
    return sb.ToString();
  }
}
