using UnityEngine; using System.Text; using System.Linq; using System.Reflection;
public static class Script { public static string Run() {
    var sb = new StringBuilder();
    foreach (var n in new[] { "AberturasInstanciadas", "AberturasInstanciadas_2", "AberturasInstanciadas_3" }) {
        var g = GameObject.Find("ReeloCityBairros/" + n); if (!g) { sb.AppendLine(n + " ?"); continue; }
        foreach (var c in g.GetComponents<MonoBehaviour>()) {
            sb.AppendLine($"{n}: {c.GetType().FullName}");
            foreach (var f in c.GetType().GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)) {
                var v = f.GetValue(c); string d = v == null ? "null" : v is System.Collections.ICollection col ? $"{v.GetType().Name}[{col.Count}]" : v.ToString();
                sb.AppendLine($"   {f.Name}: {d}");
            }
        }
    }
    return sb.ToString();
} }
