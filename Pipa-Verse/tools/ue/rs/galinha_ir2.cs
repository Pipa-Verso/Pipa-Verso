using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
    int m = PipaVerse.Tri.MascaraCenario; var gal = GameObject.Find("Galinhas").transform.Cast<Transform>().ToArray();
    foreach (var g in gal) for (int a = 0; a < 24; a++) {
        var d = Quaternion.Euler(0, a * 15, 0) * Vector3.forward; var p = g.position + d * 2.6f;
        if (!Physics.Raycast(p + Vector3.up * 2, Vector3.down, out var h, 3f, m) || Mathf.Abs(h.point.y - g.position.y) > 0.15f) continue;
        if (Physics.Linecast(h.point + Vector3.up * 1.4f, g.position + Vector3.up * 0.3f, m)) continue;
        if (Physics.CheckCapsule(h.point + Vector3.up * 0.4f, h.point + Vector3.up * 1.5f, 0.35f, m)) continue;
        // a câmera fica atrás do jogador (lado oposto da galinha): precisa de 3 m livres
        if (Physics.Raycast(h.point + Vector3.up * 1.5f, d, 3.2f, m)) continue;
        Object.FindFirstObjectByType<PipaVerse.Jogador>().Teleportar(h.point);
        return $"perto de {g.name}: jogador em {h.point}";
    }
    return "nenhum";
} }
