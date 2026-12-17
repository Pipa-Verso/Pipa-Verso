using UnityEngine; using System.Reflection; using UnityEngine.UI;
public static class Script { public static string Run() {
    const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    var m = (PipaVerse.Demo.Missao)typeof(PipaVerse.Jogo).GetField("missao", F).GetValue(j);
    var esc = Object.FindFirstObjectByType<PipaVerse.EscadaMaoControle>();
    var h = m.hud; string Txt(string n) { var x = h.GetType().GetField(n, F)?.GetValue(h) as Text; return x != null ? x.text : "?"; }
    var pp = GameObject.Find("PipaPresa_Missao2");
    return $"t={Time.time:F0} fase={m.fase} jog={m.jogador.Posicao} naEscada={(esc != null && esc.Ativo)} pipa={(pp ? pp.transform.position.ToString() : "-")} wps={m.gps.waypoints.Count}\nOBJ: {Txt("objetivoTxt")}\nDICA: {Txt("dicaTxt")}";
} }
