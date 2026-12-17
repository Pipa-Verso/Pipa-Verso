using UnityEditor; using System.Reflection; public static class Script { public static string Run() {
  var bf = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static;
  return "ApoioRigido=" + (typeof(PipaVerse.Skateboard).GetMethod("ApoioRigido", bf) != null) + " ApoioRoda=" + (typeof(PipaVerse.Bicicleta).GetMethod("ApoioRoda", bf) != null)
    + " pesDistMin=" + (typeof(PipaVerse.Skate).GetField("pesDistMin", bf) != null) + " TirarShapeDeDentro=" + (typeof(PipaVerse.Skate).GetMethod("TirarShapeDeDentro", bf) != null) + " compilando=" + EditorApplication.isCompiling;
} }
