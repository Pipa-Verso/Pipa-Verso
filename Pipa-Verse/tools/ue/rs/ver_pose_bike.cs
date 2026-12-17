public static class Script { public static string Run() {
    var ta = UnityEngine.Resources.Load<UnityEngine.TextAsset>("pose_pedalar");
    return $"quadros={PipaVerse.PoseCalculadaGenies.Quadros("pose_pedalar")} textasset={(ta != null)} meta={System.IO.File.Exists("Assets/PipaVerse/Resources/pose_pedalar.json.meta")}";
} }
