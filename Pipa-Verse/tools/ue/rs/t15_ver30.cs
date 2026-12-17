using System.Reflection; public static class Script { public static string Run() {
  var f = typeof(PipaVerse.Jogo).GetField("DESLOC_BANCADA", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
  return f == null ? "SEM CAMPO (nao compilou)" : "DESLOC_BANCADA=" + ((UnityEngine.Vector3)f.GetValue(null)).ToString("F4");
} }
