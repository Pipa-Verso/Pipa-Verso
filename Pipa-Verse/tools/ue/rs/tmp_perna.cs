using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  float Perna(Animator a) { if (!a || !a.isHuman) return -1f; var q = a.GetBoneTransform(HumanBodyBones.LeftUpperLeg); var j = a.GetBoneTransform(HumanBodyBones.LeftLowerLeg); var p = a.GetBoneTransform(HumanBodyBones.LeftFoot); return (j.position - q.position).magnitude + (p.position - j.position).magnitude; }
  var jog = PipaVerse.Jogador.Atual; var aj = jog.GetComponentsInChildren<Animator>().FirstOrDefault(a => a.isHuman && a.avatar);
  float pj = Perna(aj);
  var ks = Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None).Where(x => x.name.StartsWith("Empinador_")).Take(25).Select(x => $"{x.name.Substring(10)} {Perna(x.Animator):F3} ({Perna(x.Animator) / pj:F2}) nat {x.VelocidadeNatural("correr"):F2}");
  return $"jogador perna {pj:F3} m (esc {aj.transform.lossyScale.y:F2}) | " + string.Join(" | ", ks);
} }
