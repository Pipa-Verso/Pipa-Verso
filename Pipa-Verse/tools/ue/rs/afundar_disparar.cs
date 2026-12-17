using UnityEngine;
public static class Script {
    public static string Run() {
        if (!Application.isPlaying) return "ERRO: fora do Play";
        var j = Object.FindFirstObjectByType<PipaVerse.Jogador>();
        if (!j.Nadando) return "ERRO: não está nadando (pos " + j.transform.position + ")";
        PipaVerse.Jogo.MergulharTeste = true;
        return "afundar pedido em " + j.transform.position.ToString("F2") + " agua=" + PipaVerse.AguaMundo.Nivel(j.transform.position);
    }
}
