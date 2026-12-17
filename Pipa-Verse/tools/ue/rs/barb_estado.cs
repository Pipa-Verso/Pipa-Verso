using UnityEngine;
public static class Script { public static string Run() {
    var p = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var capa = GameObject.Find("CapaBarbeiro");
    var c = capa != null ? capa.GetComponent<PipaVerse.Demo.CapaBarbeiroGravada>() : null;
    return $"t={Time.time:F1} pose={p.PoseClipe} q={p.PoseQuadro:F1} capa={(capa != null)} quadroCapa={(c != null ? c.Quadro : -1):F1} pos={p.Posicao}";
} }
