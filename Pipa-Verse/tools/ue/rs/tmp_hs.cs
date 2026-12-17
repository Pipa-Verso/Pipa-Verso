using UnityEngine; using System.Linq;
public static class Script { public static string Run() { var j = PipaVerse.Jogador.Atual; var an = j.GetComponentsInChildren<Animator>().FirstOrDefault(a => a.isHuman);
  var outros = Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None).Where(p => !p.name.StartsWith("Empinador_") && p.Animator != null && p.Animator.isHuman).Take(4).Select(p => $"{p.name} hs {p.Animator.humanScale:F3} esc {p.Animator.transform.lossyScale.y:F3}");
  return $"jogador hs {an?.humanScale:F3} esc {an?.transform.lossyScale.y:F3} | " + string.Join(" | ", outros); } }
