public static class Script { public static string Run() {
    var tp = System.Type.GetType("PipaVerse.Planador, Assembly-CSharp");
    return $"Planador={(tp != null)} planar={PipaVerse.PoseCalculadaGenies.Quadros("pose_planar")} pegar={PipaVerse.PoseCalculadaGenies.Quadros("pose_pegar_pipa")} guardar={PipaVerse.PoseCalculadaGenies.Quadros("pose_guardar_pipa")} lados={PipaVerse.PoseCalculadaGenies.Quadros("pose_empinar_lados")} json={(UnityEngine.Resources.Load<UnityEngine.TextAsset>("pipa_planador") != null)}";
} }
