using UnityEngine; using System.Reflection;
public static class Script { public static string Run() {
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var mg = j.GetComponent<PipaVerse.Mergulho>();
    var est = typeof(PipaVerse.Mergulho).GetField("est", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(mg);
    var H = (Vector3)typeof(PipaVerse.Mergulho).GetField("H", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(mg);
    var inc = (float)typeof(PipaVerse.Mergulho).GetField("inclina", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(mg);
    float baixo = 9f; foreach (var r in j.GetComponentsInChildren<SkinnedMeshRenderer>()) if (r.enabled) baixo = Mathf.Min(baixo, r.bounds.min.y);
    float? ag = PipaVerse.AguaMundo.Nivel(j.transform.position);
    float fundo = Physics.Raycast(new Vector3(H.x, 5f, H.z), Vector3.down, out var h, 40f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore) ? h.point.y : -99f;
    return $"t={Time.time:F1} est={est} clipe={j.PoseClipe}:{j.PoseQuadro:F0} inclina={inc:F0} folego={mg.Folego:F1} prof_quadril={(ag ?? 0) - H.y:F2} fundo_prof={(ag ?? 0) - fundo:F2} malha-fundo={baixo - fundo:F2} cap={j.transform.position:F1}";
} }
