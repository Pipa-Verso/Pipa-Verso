public static class Script { public static string Run() {
    var p = typeof(PipaVerse.Pedalar).GetProperty("BikePerto"); var ht = System.Type.GetType("PipaVerse.UI.HudUI+Estado, Assembly-CSharp") ?? System.Type.GetType("PipaVerse.HudUI+Estado, Assembly-CSharp"); var h = ht?.GetField("dicaBike");
    return $"BikePerto={(p != null)} dicaBike={(h != null)} play={UnityEditor.EditorApplication.isPlaying}";
} }
