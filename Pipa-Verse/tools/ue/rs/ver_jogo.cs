using UnityEngine;
public static class Script { public static string Run() {
    var g = GameObject.Find("Jogo"); var jg = GameObject.Find("Jogador");
    var sb = new System.Text.StringBuilder($"t={Time.time:F1} Jogo:");
    foreach (var c in g.GetComponents<Component>()) sb.Append(" " + c.GetType().Name + (c is Behaviour b && !b.enabled ? "(off)" : ""));
    sb.Append(" | Jogador:");
    foreach (var c in jg.GetComponents<Component>()) sb.Append(" " + c.GetType().Name);
    return sb.ToString();
} }
