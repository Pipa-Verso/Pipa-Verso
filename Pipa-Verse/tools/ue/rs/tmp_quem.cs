using UnityEngine; using System.Linq;
public static class Script { public static string Run() { var j = PipaVerse.Jogador.Atual.transform.position;
  var p = Object.FindObjectsByType<PipaVerse.Personagem>(FindObjectsSortMode.None).Where(x => x.name.StartsWith("Empinador_") && (x.ClipeReal ?? "").StartsWith("@ARG@") && (x.transform.position - j).magnitude < 50f).OrderBy(x => (x.transform.position - j).sqrMagnitude).FirstOrDefault();
  return p == null ? "nenhum" : "QUEM=" + p.name; } }
