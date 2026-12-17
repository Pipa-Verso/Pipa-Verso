using UnityEngine; using System.Linq;
public static class Script {
  public static string Run() {
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var an = PipaVerse.CorpoLuta.Anim(j);
    var pc = an.GetComponentInParent<PipaVerse.PoseCalculadaGenies>();
    var a = pc.Osso("LeftHandMiddle1"); var b = an.GetBoneTransform(HumanBodyBones.LeftMiddleProximal);
    var todos = pc.transform.GetComponentsInChildren<Transform>(true).Where(t => t.name == "LeftHandMiddle1").Select(t => t.position + " pai " + t.parent.name + " raiz " + t.root.name);
    return $"jog {j.transform.position}\nOsso(): {a?.position} {(a == b)}\nGetBone: {b?.position} {b?.name}\nanim: {an.transform.position} {an.name}\ntodos: {string.Join(" | ", todos)}";
  }
}
