using System.Reflection;
public static class Script { public static string Run() {
  var F = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
  var j = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Jogo>();
  var cg = j.GetType().GetField("criacaoGenies", F).GetValue(j);
  cg.GetType().GetMethod("Voltar", F).Invoke(cg, null);
  return "voltar; tela=" + j.GetType().GetField("tela", F).GetValue(j);
} }
