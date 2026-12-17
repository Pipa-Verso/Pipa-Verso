// Fala com a Dona Cida, avança e aceita (chamadas diretas; o diálogo e a escolha são os do jogo).
using System.Reflection; using UnityEngine; using PipaVerse;
public static class Script { public static string Run() {
  var j = Object.FindFirstObjectByType<Jogo>(); var F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  var cida = (Component)typeof(Jogo).GetField("donaCida", F).GetValue(j); var jog = Object.FindFirstObjectByType<Jogador>();
  var casa = (Vector3)typeof(Jogo).GetField("casaCida", F).GetValue(j); jog.Teleportar(casa + new Vector3(0, 0.05f, 2.5f));
  ((PipaVerse.Demo.Interativo)typeof(Jogo).GetField("falarCida", F).GetValue(j)).aoInteragir();
  var d = Object.FindFirstObjectByType<PipaVerse.Demo.Dialogo>(); string fala = "";
  return "falou"; } }
