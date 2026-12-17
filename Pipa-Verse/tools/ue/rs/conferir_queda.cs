public static class Script { public static string Run() {
  var r = PipaVerse.Demo.PipaManobras.Roteiros["queda_de_bico"]; return "passos=" + r.Count + " min=" + r[1].alturaMin + " compilando=" + UnityEditor.EditorApplication.isCompiling;
} }
