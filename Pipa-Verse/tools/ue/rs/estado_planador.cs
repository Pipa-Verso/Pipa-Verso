using UnityEngine;
public static class Script { public static string Run() {
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>();
    if (j == null) return $"t={Time.time:F1} sem jogador";
    var pl = j.GetComponent<PipaVerse.Planador>();
    return $"t={Time.time:F1} pos={j.Posicao:F1} grounded={j.grounded} congelado={j.congelado} planador={(pl != null)} podePlanar={(pl != null && pl.podePlanar)} ativo={(pl != null && pl.Ativo)}";
} }
