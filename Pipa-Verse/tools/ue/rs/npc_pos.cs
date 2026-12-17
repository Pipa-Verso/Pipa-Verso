using UnityEngine; using System.Linq;
public static class Script {
    public static string Run() {
        var m = GameObject.Find("Moradores"); var sb = new System.Text.StringBuilder($"t={Time.time:F1}\n");
        foreach (Transform t in m.transform) { bool chao = Physics.Raycast(t.position + Vector3.up, Vector3.down, out var h, 3f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore); sb.Append($"{t.name.Split(' ')[0]}:{t.position.x:F1},{t.position.z:F1},dy{(chao ? (t.position.y - h.point.y).ToString("F2") : "NADA")} ; "); }
        return sb.ToString();
    }
}
