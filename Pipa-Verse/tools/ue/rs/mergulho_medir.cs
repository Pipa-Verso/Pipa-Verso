using UnityEngine; using System.Reflection;
public static class Script {
    public static string Run() {
        if (!Application.isPlaying) return "ERRO: fora do Play";
        var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var mg = j.GetComponent<PipaVerse.Mergulho>(); var af = j.GetComponent<PipaVerse.Afundar>();
        var est = typeof(PipaVerse.Mergulho).GetField("est", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(mg);
        Transform hip = null; foreach (var t in j.GetComponentsInChildren<Transform>()) if (t.name == "Hips") { hip = t; break; }
        float? ag = PipaVerse.AguaMundo.Nivel(j.transform.position);
        return $"t={Time.time:F1} af={af.Ativo} est={est} folego={mg.Folego:F1} nadando={j.Nadando} pose={j.PoseCenaAtiva}:{j.PoseClipe}:{j.PoseQuadro:F0} peso={j.PesoCena:F2} cap={j.transform.position:F2} quadril-agua={(hip && ag != null ? (hip.position.y - ag.Value).ToString("F2") : "?")}";
    }
}
