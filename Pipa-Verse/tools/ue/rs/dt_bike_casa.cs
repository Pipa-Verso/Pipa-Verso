using System.Reflection; using UnityEngine; using PipaVerse;
public static class Script { public static string Run() {
  var j = Object.FindFirstObjectByType<Jogo>(); var F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  var b = (Bicicleta)typeof(Jogo).GetField("bikeCida", F).GetValue(j); b.Estacionar(new Vector3(-43.8f, 0.16f, 58.2f), 0f); return $"bike em {b.transform.position:F1}"; } }
