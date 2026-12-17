using UnityEngine; using System.Reflection; using UnityEngine.UI;
public static class Script { public static string Run() {
    const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    var m = (PipaVerse.Demo.Missao)typeof(PipaVerse.Jogo).GetField("missao", F).GetValue(j);
    var mg = Object.FindFirstObjectByType<PipaVerse.Mergulho>();
    var c = GameObject.Find("CarretelLago_Missao3");
    var h = m.hud; string Txt(string n) { var x = h.GetType().GetField(n, F)?.GetValue(h) as Text; return x != null ? x.text : "?"; }
    var it = PipaVerse.Demo.Interativos.MaisProximo(m.jogador.Posicao);
    return $"t={Time.time:F0} fase={m.fase} jog={m.jogador.Posicao} submerso={(mg != null && mg.Submerso)} carretel={(c ? c.transform.position.ToString() : "-")} dist={(c ? Vector3.Distance(c.transform.position, m.jogador.Posicao).ToString("F2") : "-")} perto={(it ? it.name : "-")} digo={m.digo.transform.position} dialogo={m.dialogo.Ativo}\nOBJ: {Txt("objetivoTxt")}\nDICA: {Txt("dicaTxt")}";
} }
