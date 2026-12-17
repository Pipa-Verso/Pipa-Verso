using UnityEngine; using System.Reflection;
// Combate automático: dá linha até LINHA m, depois puxa sempre (PuxarTeste); com a pipa caída/perdida, F (soltar/pegar) por reflexão.
public static class Script { public static string Run() {
    const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    var m = (PipaVerse.Demo.Missao)typeof(PipaVerse.Jogo).GetField("missao", F).GetValue(j);
    var p = m.pipaJogador;
    bool caida = p.state == PipaVerse.EstadoPipa.Caida;
    bool darLinha = p.state == PipaVerse.EstadoPipa.Voando && p.lineLength < 25f && !p.slack;
    PipaVerse.Jogo.SoltarTeste = darLinha;
    PipaVerse.Jogo.PuxarTeste = p.Active && (caida || !darLinha);
    var tx = m.hud.GetType().GetField("objetivoTxt", F).GetValue(m.hud) as UnityEngine.UI.Text; string obj = tx != null ? tx.text : "";
    var dk = typeof(PipaVerse.Demo.Missao).GetField("digoKite", F).GetValue(m) as PipaVerse.Pipa;
    return $"t={Time.time:F0} fase={m.fase} pipa={p.state} linha={p.lineLength:F0} desgaste={p.lineWear:F2} digo={(dk != null ? dk.state.ToString() + " " + dk.lineLength.ToString("F0") + " desg " + dk.lineWear.ToString("F2") : "-")} obj={obj}";
} }
