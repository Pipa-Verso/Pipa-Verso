// 20/10/2026: a ÚLTIMA compilação falhou? (o log guarda erros de compilações intermediárias, que não valem)
public static class Script { public static string Run() =>
  $"play={UnityEditor.EditorApplication.isPlaying} compilando={UnityEditor.EditorApplication.isCompiling} falhou={UnityEditor.EditorUtility.scriptCompilationFailed}"; }
