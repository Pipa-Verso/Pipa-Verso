using UnityEngine; using System.Text; using System.Collections.Generic;
public static class Script { public static string Run() {
    var sb = new StringBuilder(); var cont = new Dictionary<string,int>();
    foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
    {
        var n = t.name.ToLower();
        if (n.Contains("lago") || n.Contains("agua") || n.Contains("water") || n.Contains("piscina"))
        {
            var b = new Bounds(t.position, Vector3.zero); foreach (var r in t.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
            sb.AppendLine($"AGUA {t.name} pai={(t.parent ? t.parent.name : "-")} c={b.center} ext={b.extents}");
        }
    }
    var em = GameObject.Find("EscadasMao");
    if (em) { foreach (Transform c in em.transform) { var k = c.position.x > 170 && c.position.z > 180 ? "Centro" : c.position.x < 100 && c.position.z > 175 ? "LajeNova" : c.position.x > 540 ? "Parque/Praca" : c.position.x > 199 && c.position.z < 170 ? "Arena" : "Vila"; cont[k] = cont.TryGetValue(k, out var v) ? v + 1 : 1; } sb.AppendLine("EscadasMao filhos=" + em.transform.childCount); foreach (var kv in cont) sb.AppendLine($"  {kv.Key}: {kv.Value}"); }
    foreach (var mb in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (mb.GetType().Name.Contains("Escada")) cont["tipo:" + mb.GetType().Name + "@" + mb.name] = 1;
    foreach (var kv in cont) if (kv.Key.StartsWith("tipo:")) sb.AppendLine(kv.Key);
    return sb.ToString();
} }
