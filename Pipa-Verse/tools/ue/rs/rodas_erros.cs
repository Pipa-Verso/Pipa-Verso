// 17/10/2026 (lojas_rodas): lê o valor compilado de JogoLojasRodas.BALCAO_LOCAL (confirma que a compilação entrou)
using UnityEditor; using System.Reflection; public static class Script { public static string Run() {
    var t = System.Type.GetType("PipaVerse.Jogo, Assembly-CSharp"); var f = t?.GetField("BALCAO_LOCAL", BindingFlags.NonPublic | BindingFlags.Static);
    return $"compilando={EditorApplication.isCompiling} BALCAO_LOCAL={(f != null ? f.GetValue(null) : "?")}";
} }
