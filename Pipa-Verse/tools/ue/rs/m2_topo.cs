using UnityEngine;
// Para de andar e põe o jogador a 2 m da pipa presa, olhando para ela.
public static class Script { public static string Run() {
    PipaVerse.Jogo.DirTeste = null;
    var pp = GameObject.Find("PipaPresa_Missao2"); var j = Object.FindFirstObjectByType<PipaVerse.Jogador>();
    if (pp == null) return "sem pipa";
    var d = j.Posicao - pp.transform.position; d.y = 0; var p = pp.transform.position + d.normalized * 2f; p.y = pp.transform.position.y;
    j.Teleportar(p + Vector3.up * 0.1f);
    return "perto da pipa, dist " + Vector3.Distance(j.Posicao, pp.transform.position).ToString("F2");
} }
