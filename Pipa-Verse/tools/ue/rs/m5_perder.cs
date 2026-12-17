using UnityEngine; using System.Reflection;
// Caminho de perder: jogador passivo (sem piloto, sem puxar), Digo agressivo; ao cair, busca e pega a pipa (F).
public static class Script { public static string Run() {
    const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    var m = (PipaVerse.Demo.Missao)typeof(PipaVerse.Jogo).GetField("missao", F).GetValue(j);
    var p = m.pipaJogador; var tj = typeof(PipaVerse.Jogo);
    PipaVerse.Jogo.PilotoTeste = false; PipaVerse.Jogo.PuxarTeste = false; PipaVerse.Jogo.SoltarTeste = p.Active && p.lineLength < 30f;
    var dr = typeof(PipaVerse.Demo.Missao).GetField("digoRival", F).GetValue(m) as PipaVerse.Rival; if (dr != null) dr.aggression = 1f;
    var jog = (PipaVerse.Jogador)tj.GetField("jogador", F).GetValue(j); string acao = "";
    if (p.state == PipaVerse.EstadoPipa.Perdida) { jog.Teleportar(p.position + Vector3.up * 0.5f); p.Pegar(); acao = " (pegou de volta)"; }
    if (m.dialogo.Ativo) { var av = typeof(PipaVerse.Demo.Dialogo).GetMethod("Avancar", F); av.Invoke(m.dialogo, null); av.Invoke(m.dialogo, null); }
    return $"t={Time.time:F0} fase={m.fase} pipa={p.state} linha={p.lineLength:F0} desg={p.lineWear:F2}{acao}";
} }
