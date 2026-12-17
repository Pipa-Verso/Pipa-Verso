using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var an = j.personagem.Animator;
  var sk = Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsSortMode.None).Where(r => r.enabled && (r.bounds.center - j.transform.position).magnitude < 3f).ToArray();
  var hb = an.GetBoneTransform(HumanBodyBones.Hips);
  return $"jogador {j.transform.position:F2} | animator {an.name} hips {(hb ? hb.position.ToString("F2") : "-")} | skinned perto: " + string.Join(", ", sk.Take(6).Select(r => r.name + "@" + r.bounds.center.ToString("F2") + " raiz=" + r.transform.root.name));
} }
