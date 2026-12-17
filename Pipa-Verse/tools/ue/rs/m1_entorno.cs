using UnityEngine; using System.Text;
// Mede o chão em volta da estátua (raios de cima) em um anel de 6 a 40 m, a cada 30°.
public static class Script { public static string Run() {
    var e = GameObject.Find("Estatua_Digo"); var sb = new StringBuilder();
    var b = new Bounds(e.transform.position, Vector3.zero); foreach (var r in e.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
    sb.AppendLine($"estatua min={b.min} max={b.max} fwd={e.transform.forward}");
    var c = e.transform.position;
    for (int a = 0; a < 360; a += 30) { sb.Append($"{a,3}°:"); for (float d = 6; d <= 40; d += 4) { var p = c + Quaternion.Euler(0, a, 0) * Vector3.forward * d; p.y = 80; sb.Append(Physics.Raycast(p, Vector3.down, out var h, 200f) ? $" {h.point.y:F1}" : " --"); } sb.AppendLine(); }
    return sb.ToString();
} }
