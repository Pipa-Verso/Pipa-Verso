public static class Script { public static string Run() {
    var t = typeof(PipaVerse.Pedalar);
    return $"DistanciaBike={(t.GetMethod("DistanciaBike") != null)} BikePerto={(t.GetProperty("BikePerto") != null)} parado={PipaVerse.PoseCalculadaGenies.Quadros("pose_parado_bike")} play={UnityEditor.EditorApplication.isPlaying}";
} }
