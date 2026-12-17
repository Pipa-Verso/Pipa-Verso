using UnityEditor; public static class Script { public static string Run() {
    var ms = AssetDatabase.LoadAssetAtPath<MonoScript>("Assets/PipaVerse/Scripts/Animais/GalinhasMundo.cs");
    return $"monoscript={(ms != null)} classe={(ms != null && ms.GetClass() != null)} compilando={EditorApplication.isCompiling} lockReload? auto={EditorPrefs.GetInt("kAutoRefreshMode", -9)} assemblies={string.Join(",", UnityEditor.Compilation.CompilationPipeline.GetAssemblies().Length)}";
} }
