using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  return string.Join("\n", Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None).Where(x => x.name.StartsWith("Empinador_") && x.GetComponent<PipaVerse.Avatares.PesNoChaoNpc>() != null).Take(30).Select(p => $"{p.name.Substring(10)} fator={p.fatorCorrer:F2} nat={p.VelocidadeNatural("correr"):F2} pernas={(p.Animator && p.Animator.isHuman ? (p.Animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg).position - p.Animator.GetBoneTransform(HumanBodyBones.LeftFoot).position).magnitude : 0):F3}"));
} }
