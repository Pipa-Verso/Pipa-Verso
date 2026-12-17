// T28: só lê (não altera nada): teclas das vagas compiladas e se DescerApertado/EDaInteracao existem
public static class Script { public static string Run() {
  var t = typeof(PipaVerse.Jogo); var F = System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Public;
  return $"vagas={PipaVerse.Entrada.LetrasVagas()} DescerApertado={t.GetProperty("DescerApertado",F)!=null} EDaInteracao={t.GetMethod("EDaInteracao",F)!=null} play={UnityEditor.EditorApplication.isPlaying} falhou={UnityEditor.EditorUtility.scriptCompilationFailed}";
} }
