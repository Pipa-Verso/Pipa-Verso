// T15 (30/10) — prova da rabiola que fica na pipa: grava a escolha cap2_pipa_rab_amarrada=1 (o que a missão faz no fim do
// "amarrar as tiras da rabiola") e refaz a Bancada("Cabresto") pelo código do jogo; conta as malhas rabiola_amarrada_*.
using UnityEngine; using UnityEditor; using System.Reflection; using System.Linq;
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    typeof(PipaVerse.Jogo).GetMethod("Grav", F).Invoke(j, new object[] { "rab_amarrada", "1" });
    typeof(PipaVerse.Jogo).GetMethod("Bancada", F).Invoke(j, new object[] { "Cabresto" });
    var pb = typeof(PipaVerse.Jogo).GetField("pipaBancada", F).GetValue(j) as GameObject;
    if (pb == null) return "sem pipaBancada";
    var r = pb.GetComponentsInChildren<MeshRenderer>(true).Where(x => x.name.StartsWith("rabiola_amarrada_")).ToArray();
    return "rabiola na bancada: " + r.Length + " -> " + string.Join(", ", r.Select(x => x.name + " " + x.bounds.center.ToString("F3") + " tam " + x.bounds.size.ToString("F3")));
  }
}
