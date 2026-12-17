using UnityEngine; using System.Reflection; using UnityEngine.UI;
public static class Script { public static string Run() {
    const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    var m = (PipaVerse.Demo.Missao)typeof(PipaVerse.Jogo).GetField("missao", F).GetValue(j);
    var r = GameObject.Find("RabiolaPerdida_Missao4");
    var h = m.hud; string Txt(string n) { var x = h.GetType().GetField(n, F)?.GetValue(h) as Text; return x != null ? x.text : "?"; }
    string chao = "-"; if (r && Physics.Raycast(r.transform.position + Vector3.up * 2, Vector3.down, out var hh, 5f)) chao = hh.collider.name;
    return $"t={Time.time:F0} fase={m.fase} jog={m.jogador.Posicao} digo={m.digo.transform.position} rabiola={(r ? r.transform.position.ToString() : "-")} chao={chao} dialogo={m.dialogo.Ativo}\nOBJ: {Txt("objetivoTxt")}\nDICA: {Txt("dicaTxt")}";
} }
