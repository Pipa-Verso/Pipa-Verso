using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var ps = Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None).Where(x => x.name.StartsWith("Empinador_") || x.name.StartsWith("Morador da cidade 3")).Take(14);
  return string.Join(" | ", ps.Select(p => $"{p.name.Replace("Empinador_", "").Replace("Morador da cidade", "M")}: andar {p.VelocidadeNatural("andar"):F2} correr {p.VelocidadeNatural("correr"):F2} esc {p.transform.lossyScale.y:F2}"));
} }
