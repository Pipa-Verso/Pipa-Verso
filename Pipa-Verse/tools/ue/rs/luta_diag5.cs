using UnityEngine; using System.Linq;
public static class Script {
  public static string Run() {
    var sb = new System.Text.StringBuilder();
    foreach (var m in Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsSortMode.None).Where(m => m.name.Contains("telefone") || m.name.Contains("bebendo"))) {
      var an = PipaVerse.CorpoLuta.Anim(m); var h = an.GetBoneTransform(HumanBodyBones.Head); var hp = an.GetBoneTransform(HumanBodyBones.Hips);
      sb.AppendLine($"{m.name}: raiz {m.transform.position} head {h.position} hips {hp.position} anim {an.transform.position} {an.name}");
    }
    return sb.ToString();
  }
}
