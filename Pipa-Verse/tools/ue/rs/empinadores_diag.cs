using UnityEngine; using UnityEngine.AI; using System.Collections; using System.Reflection; using System.Text; using System.Linq;
// Em Play (13/10): estado de cada empinador + por que a Arena não recebeu nenhum (NavMesh / céu aberto ao redor de 371,49)
public static class Script { public static string Run() {
    var jogo = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    var T = typeof(PipaVerse.Jogo); const BindingFlags I = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    var missao = T.GetField("missao", I).GetValue(jogo);
    var lista = (IList)missao.GetType().GetField("praca_", I).GetValue(missao);
    var sb = new StringBuilder();
    foreach (var e in lista) { var ty = e.GetType();
        var go = (GameObject)ty.GetField("go").GetValue(e); var k = (PipaVerse.Pipa)ty.GetField("kite").GetValue(e);
        sb.AppendLine($"{go.name} g{ty.GetField("grupo").GetValue(e)} pos {go.transform.position:F0} pipa {k.state} ativa {k.Active} linha {k.lineLength:F0} alt {k.AlturaAcimaDaMao():F0} correndo {ty.GetField("correndo").GetValue(e)}"); }
    var c = new Vector3(371f, 0, 49f);
    sb.AppendLine("Arena: navmesh " + (NavMesh.SamplePosition(c, out var h, 40f, NavMesh.AllAreas) ? h.position.ToString("F1") : "nada"));
    for (int x = -30; x <= 30; x += 10) for (int z = -30; z <= 30; z += 10) {
        var p = c + new Vector3(x, 0, z); string s;
        if (!NavMesh.SamplePosition(p, out var hh, 5f, NavMesh.AllAreas)) s = "-";
        else s = Physics.Raycast(hh.position + Vector3.up * 2.2f, Vector3.up, out var r, 40f, ~0, QueryTriggerInteraction.Ignore) ? $"teto:{r.collider.name}@{r.distance:F0}" : $"ABERTO y{hh.position.y:F1}";
        sb.Append($"[{x},{z}] {s}  "); if (z == 30) sb.AppendLine(); }
    var v = T.GetField("vento", I)?.GetValue(jogo);
    return sb.ToString();
} }
