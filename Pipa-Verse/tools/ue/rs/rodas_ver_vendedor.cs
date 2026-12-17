// 17/10/2026 (vendedores): só lê — como o "Vendedor da loja de pipas" está montado na cena
using UnityEngine; using System.Linq; using System.Text; using System.Reflection;
public static class Script { public static string Run() {
    var sb = new StringBuilder();
    foreach (var info in Object.FindObjectsByType<PipaVerse.MoradorInfo>(FindObjectsSortMode.None).Where(i => i.name.StartsWith("Vendedor")).Take(3)) {
        sb.AppendLine($"{info.name} pai={(info.transform.parent ? info.transform.parent.name : "-")} pos={info.transform.position} kind={info.kind} espera={info.espera} andar={info.andar} rota={info.rota.Count} props={string.Join(",", info.props)}");
        foreach (var c in info.GetComponents<Component>()) {
            sb.Append("   " + c.GetType().Name);
            foreach (var f in c.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance).Take(8)) { try { sb.Append($" {f.Name}={f.GetValue(c)}"); } catch { } }
            sb.AppendLine();
        }
        sb.AppendLine("   filhos: " + string.Join(", ", info.transform.Cast<Transform>().Select(t => t.name).Take(10)));
    }
    sb.AppendLine("total moradores: " + Object.FindObjectsByType<PipaVerse.MoradorInfo>(FindObjectsSortMode.None).Length);
    return sb.ToString();
} }
