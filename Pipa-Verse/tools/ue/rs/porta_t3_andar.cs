using UnityEngine; using System.Collections; using System.Linq;
// Em Play (12/10): põe o jogador 3 m fora da porta da T3 e anda para dentro 3,5 s.
public static class Script { public static string Run() {
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>();
    var el = Object.FindObjectsByType<PipaVerse.Centro.ElevadorTorre>(FindObjectsSortMode.None).First(e => e.torre == "T3");
    var d = el.terreo.chamar - el.entrada; d.y = 0; d.Normalize();
    IEnumerator Rot() { j.Teleportar(el.entrada - d * 3f + Vector3.up * 0.3f); yield return new WaitForSeconds(1.5f); PipaVerse.Jogo.DirTeste = d; yield return new WaitForSeconds(3.5f); PipaVerse.Jogo.DirTeste = null; }
    j.StartCoroutine(Rot()); return "andando";
} }
