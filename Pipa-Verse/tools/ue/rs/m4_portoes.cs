using UnityEngine; using System.Text;
public static class Script { public static string Run() {
    var sb = new StringBuilder(); var p = GameObject.Find("Bairro_Parque");
    foreach (var t in p.GetComponentsInChildren<Transform>(true))
    {
        var n = t.name; if (!(n.EndsWith("_piso") || n.StartsWith("Gramado_campo") || n.StartsWith("Alameda_piso") || n.StartsWith("Praca_palco") || n.StartsWith("Passeio_lago"))) continue;
        var r = t.GetComponent<Renderer>(); if (!r) continue;
        sb.AppendLine($"{n} c={r.bounds.center} ext={r.bounds.extents}");
    }
    return sb.ToString();
} }
