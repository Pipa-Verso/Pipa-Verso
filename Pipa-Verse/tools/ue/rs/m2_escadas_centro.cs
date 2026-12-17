using UnityEngine; using System.Text; using System.Collections.Generic;
// Escadas (por nome) dentro do Bairro_Centro: posição, altura; e os prédios mais altos.
public static class Script { public static string Run() {
    var c = GameObject.Find("Bairro_Centro"); var sb = new StringBuilder();
    var esc = new List<(float, string)>();
    foreach (var t in c.GetComponentsInChildren<Transform>(true))
    {
        var n = t.name.ToLower(); if (!n.Contains("escada")) continue;
        var b = new Bounds(t.position, Vector3.zero); bool tem = false;
        foreach (var r in t.GetComponentsInChildren<Renderer>(true)) { if (!tem) { b = r.bounds; tem = true; } else b.Encapsulate(r.bounds); }
        esc.Add((b.max.y, $"{t.name} pai={t.parent.name} min={b.min} max={b.max}"));
    }
    esc.Sort((a, b) => b.Item1.CompareTo(a.Item1));
    sb.AppendLine("escadas: " + esc.Count);
    for (int i = 0; i < Mathf.Min(15, esc.Count); i++) sb.AppendLine(esc[i].Item2);
    return sb.ToString();
} }
