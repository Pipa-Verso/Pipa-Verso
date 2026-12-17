using UnityEngine;
public static class Script {
    public static string Run() {
        if (!Application.isPlaying) return "ERRO: fora do Play";
        var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var af = j.GetComponent<PipaVerse.Afundar>();
        var an = j.GetComponentInChildren<Animator>(); Transform hip = null;
        foreach (var t in j.GetComponentsInChildren<Transform>()) if (t.name == "Hips") { hip = t; break; }
        float? ag = PipaVerse.AguaMundo.Nivel(j.transform.position);
        float baixo = 9f;
        foreach (var r in j.GetComponentsInChildren<SkinnedMeshRenderer>()) baixo = Mathf.Min(baixo, r.bounds.min.y);
        float fundo = Physics.Raycast(j.transform.position + Vector3.up * 3f, Vector3.down, out var h, 40f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore) ? h.point.y : -99f;
        return $"t={Time.time:F2} peso={j.PesoCena:F2} ativo={af?.Ativo} nadando={j.Nadando} congelado={j.congelado} pose={j.PoseCenaAtiva} q={j.PoseQuadro:F0} capsula={j.transform.position:F2} quadril={(hip ? hip.position.ToString("F2") : "?")} quadril-agua={(hip && ag != null ? (hip.position.y - ag.Value).ToString("F2") : "?")} baixo-fundo={(baixo - fundo):F2} fundo={fundo:F2}";
    }
}
