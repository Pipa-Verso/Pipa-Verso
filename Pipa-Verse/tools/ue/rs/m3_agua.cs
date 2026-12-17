using UnityEngine; using System.Text;
// Tudo que pode ser água (nome ou material) num raio de 260 m da Laje Nova.
public static class Script { public static string Run() {
    var c = new Vector3(-10, 0, 290); var sb = new StringBuilder();
    foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
    {
        if (Vector3.Distance(new Vector3(r.bounds.center.x, 0, r.bounds.center.z), c) > 260f) continue;
        string mats = ""; foreach (var m in r.sharedMaterials) if (m) mats += m.name + "," ;
        var t = (r.name + " " + mats).ToLower();
        if (t.Contains("agua") || t.Contains("água") || t.Contains("water") || t.Contains("lago") || t.Contains("rio") || t.Contains("piscin") || t.Contains("represa"))
            sb.AppendLine($"{r.name} mats={mats} c={r.bounds.center} ext={r.bounds.extents}");
    }
    return sb.Length == 0 ? "nada" : sb.ToString();
} }
