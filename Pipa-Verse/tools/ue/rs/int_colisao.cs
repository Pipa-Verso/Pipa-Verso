using UnityEngine; using System.Text; using System.Linq;
public static class Script { public static string Run() {
    var sb = new StringBuilder();
    var salas = new[] { ("Pipas", new Bounds(new Vector3(25f, 1.5f, 53.1f), new Vector3(9.6f, 2.8f, 3.7f))), ("Wear", new Bounds(new Vector3(14f, 1.3f, 53.1f), new Vector3(9.6f, 2.4f, 3.7f))), ("Barb", new Bounds(new Vector3(38.65f, 1.35f, 52.95f), new Vector3(5.8f, 2.6f, 3.3f))) };
    foreach (var c in Object.FindObjectsByType<Collider>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) {
        foreach (var (n, b) in salas) {
            if (!c.bounds.Intersects(b) || c.isTrigger) continue;
            string cam = c.name; var p = c.transform.parent; while (p) { cam = p.name + "/" + cam; p = p.parent; }
            if (cam.Contains("Lojas_Reelo")) continue;
            sb.AppendLine($"{n}: {cam} [{c.GetType().Name}] layer={LayerMask.LayerToName(c.gameObject.layer)} bounds min={c.bounds.min} max={c.bounds.max}");
        }
    }
    return sb.ToString();
} }
