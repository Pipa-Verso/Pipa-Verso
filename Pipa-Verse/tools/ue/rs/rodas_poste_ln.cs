// 17/10/2026: só lê — postes/objetos altos e finos até 9 m da frente da Reelo Skate da Laje Nova
using UnityEngine; using System.Linq; using System.Text;
public static class Script { public static string Run() {
    var sb = new StringBuilder(); var m = GameObject.Find("Pontos/loja_skate_laje").transform;
    var frente = m.position + m.forward * 3f;
    foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) {
        var b = r.bounds; var c = b.center; if (Vector2.Distance(new Vector2(c.x, c.z), new Vector2(frente.x, frente.z)) > 9f) continue;
        if (b.size.y < 2.5f || Mathf.Max(b.size.x, b.size.z) > 2.5f) continue;
        sb.AppendLine($"{r.name} pai={(r.transform.parent ? r.transform.parent.name : "-")} centro={c} tam={b.size} local_loja={m.InverseTransformPoint(c)}");
    }
    foreach (var a in Object.FindObjectsByType<PipaVerse.AberturasInstanciadas>(FindObjectsSortMode.None)) sb.AppendLine("instanciadas: " + a.name);
    return sb.ToString();
} }
