using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
    var casa = new Vector3(20f, 3.03f, -9f); int m = PipaVerse.Tri.MascaraCenario;
    for (int a = 0; a < 24; a++) {
        var d = Quaternion.Euler(0, a * 15, 0) * Vector3.forward; var p = casa + d * 3.2f;
        if (!Physics.Raycast(p + Vector3.up * 2, Vector3.down, out var h, 3f, m) || Mathf.Abs(h.point.y - casa.y) > 0.2f) continue;
        if (Physics.Linecast(h.point + Vector3.up * 1.4f, casa + Vector3.up * 0.3f, m)) continue;
        if (Physics.CheckCapsule(h.point + Vector3.up * 0.4f, h.point + Vector3.up * 1.5f, 0.35f, m)) continue;
        var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); j.Teleportar(h.point);
        return $"jogador em {h.point} (rumo {a * 15}°)";
    }
    return "nenhum ponto livre";
} }
