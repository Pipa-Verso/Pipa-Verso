using UnityEngine; using System.Reflection; using UnityEngine.UI;
public static class Script { public static string Run() {
    const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    var tipo = typeof(PipaVerse.Demo.Missao);
    if (!System.Enum.IsDefined(typeof(PipaVerse.Demo.Missao.Fase), "IrArena")) return "versão velha";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j == null || !Application.isPlaying) return "compilado (fora do Play)";
    var m = (PipaVerse.Demo.Missao)typeof(PipaVerse.Jogo).GetField("missao", F).GetValue(j);
    var h = m.hud; string Txt(string n) { var x = h.GetType().GetField(n, F)?.GetValue(h) as Text; return x != null ? x.text : "?"; }
    var d = m.pontoEstatua - m.jogador.Posicao;
    return $"fase={m.fase} jog={m.jogador.Posicao} alvo={m.pontoEstatua} dist={new Vector2(d.x, d.z).magnitude:F1} digoAtivo={m.digoP.gameObject.activeSelf} wps={m.gps.waypoints.Count} dialogo={m.dialogo.Ativo}\nOBJ: {Txt("objetivoTxt")}\nDICA: {Txt("dicaTxt")}";
} }
