using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var l = Object.FindFirstObjectByType<PipaVerse.LodPersonagens>(); if (!l) return "sem LOD";
  var cam = Camera.main.transform.position; string arg = "@ARG@"; if (arg != "ler") l.Perto = float.Parse(arg, System.Globalization.CultureInfo.InvariantCulture);
  var ds = Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None).Where(x => x.name.StartsWith("Empinador_") && (x.transform.position - PipaVerse.Jogador.Atual.transform.position).magnitude < 40f).Select(x => (x.transform.position - cam).magnitude).OrderBy(d => d).ToList();
  return $"Perto={l.Perto} | dist. da câmera das crianças a ≤40 m do jogador: {string.Join(" ", ds.Select(d => d.ToString("F0")))}";
} }
