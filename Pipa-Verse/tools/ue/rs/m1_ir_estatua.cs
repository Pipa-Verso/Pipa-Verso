using UnityEngine; using System.Reflection;
// Desmonta e põe o jogador a 4 m do ponto de espera (na plataforma), de frente para a estátua.
public static class Script { public static string Run() {
    const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    var m = (PipaVerse.Demo.Missao)typeof(PipaVerse.Jogo).GetField("missao", F).GetValue(j);
    var pd = (PipaVerse.Pedalar)typeof(PipaVerse.Jogo).GetField("pedalar", F).GetValue(j);
    pd.Desmontar();
    var e = GameObject.Find("Estatua_Digo"); var f = e.transform.forward; f.y = 0; f.Normalize();
    m.jogador.Teleportar(m.pontoEstatua + f * 4f + Vector3.up * 0.3f);
    return "jogador em " + m.jogador.Posicao;
} }
