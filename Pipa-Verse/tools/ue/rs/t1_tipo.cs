// leitura pura: os tipos da tarefa 1 estão compilados?
public static class Script { public static string Run() {
  var a = System.Type.GetType("PipaVerse.UI.InstrucaoLoja, Assembly-CSharp"); var b = System.Type.GetType("PipaVerse.UI.ConfigInstrucaoLoja, Assembly-CSharp");
  var m = System.Type.GetType("PipaVerse.Jogo, Assembly-CSharp")?.GetMethod("AtualizarInstrucaoLoja", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
  return $"InstrucaoLoja={a != null} Config={b != null} Jogo.AtualizarInstrucaoLoja={m != null} play={UnityEditor.EditorApplication.isPlaying}"; } }
