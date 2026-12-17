using UnityEngine; using System.Text; using System.Linq;
// Vasos/plantas na frente das 3 lojas (x 8..42, z 54..60): objetos com nome de vaso/planta e, em malhas combinadas, triângulos na zona.
public static class Script { public static string Run() {
    var sb = new StringBuilder(); var zona = new Bounds(new Vector3(25f, 1.5f, 57f), new Vector3(34f, 3f, 6f));
    string Cam(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
    foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) {
        if (!zona.Intersects(r.bounds)) continue;
        var c = Cam(r.transform); var cl = c.ToLowerInvariant();
        if (cl.Contains("lojas_reelo") || cl.Contains("bicicletas") || cl.Contains("malhaviaria") || cl.Contains("chao_grama")) continue;
        bool nomeVaso = cl.Contains("vaso") || cl.Contains("planta") || cl.Contains("vase") || cl.Contains("plant") || cl.Contains("pot") || cl.Contains("folha") || cl.Contains("flor");
        bool grande = r.bounds.size.x > 20 || r.bounds.size.z > 20;
        if (nomeVaso || !grande) sb.AppendLine($"{(nomeVaso ? "VASO? " : "      ")}{c} centro {r.bounds.center} tam {r.bounds.size}");
        else sb.AppendLine($"COMBINADA {c} tam {r.bounds.size}");
    }
    return sb.ToString();
} }
