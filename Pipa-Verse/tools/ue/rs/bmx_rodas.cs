using UnityEngine; using System.Text; using System.Linq;
public static class Script { public static string Run() {
    var sb = new StringBuilder();
    foreach (var b in Object.FindObjectsByType<PipaVerse.Bicicleta>(FindObjectsSortMode.None).Take(2)) {
        sb.AppendLine($"{b.name} pos {b.transform.position} rot {b.transform.eulerAngles} Theta={b.Theta}");
        foreach (Transform c in b.transform) {
            if (!(c.name.Contains("Wheel") || c.name.StartsWith("Hear") || c.name.StartsWith("Crank"))) continue;
            var mf = c.GetComponent<MeshFilter>();
            sb.AppendLine($"  {c.name}: localPos {c.localPosition} localRot {c.localEulerAngles} malha centro local {(mf ? mf.sharedMesh.bounds.center.ToString() : "-")} pai {c.parent.name}");
        }
    }
    return sb.ToString();
} }
