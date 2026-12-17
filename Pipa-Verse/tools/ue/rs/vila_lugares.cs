using UnityEngine; using System.Text; using System.Linq;
// Em Play (13/10): onde os empinadores da Vila estão pisando (nome do chão) e áreas abertas da Vila fora da rua (campinho, quadra, lajes)
public static class Script { public static string Run() {
    var sb = new StringBuilder();
    foreach (var go in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t => t.name.StartsWith("Empinador_")))
        if (Physics.Raycast(go.position + Vector3.up * 1f, Vector3.down, out var h, 5f, ~0, QueryTriggerInteraction.Ignore)) sb.AppendLine($"{go.name} {go.position:F0} chão {h.collider.name}");
    var spawn = new Vector3(4f, 0f, 56.5f);
    var nomes = Object.FindObjectsByType<Collider>(FindObjectsSortMode.None)
        .Where(c => (c.bounds.center - spawn).magnitude < 260f && System.Text.RegularExpressions.Regex.IsMatch(c.name, "(?i)campo|campinho|quadra|praca|praça|terreno|laje|largo|pracinha|parquinho|gramado"))
        .Select(c => $"{c.name} centro {c.bounds.center:F0} tam {c.bounds.size:F0}").Distinct().Take(60);
    sb.AppendLine(string.Join("\n", nomes));
    return sb.ToString();
} }
