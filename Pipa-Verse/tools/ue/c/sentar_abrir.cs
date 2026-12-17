using System.Reflection; using UnityEngine; using PipaVerse;
public static class Script { public static string Run() {
  var j = Object.FindFirstObjectByType<Jogo>(); var t = typeof(Jogo);
  t.GetMethod("AbrirLoja", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(j, new object[] { "barbearia" });
  var cena = t.GetField("cenaPonto", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(j) as Transform;
  return "interior=" + t.GetField("interiorAtual", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(j) + " cenaPonto=" + (cena != null ? cena.position.ToString("F2") : "null"); } }
