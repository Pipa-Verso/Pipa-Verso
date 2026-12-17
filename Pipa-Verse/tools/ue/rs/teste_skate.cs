// 20/10/2026: reproduz "não consigo andar de skate" (Eduardo). ARG:
//  ir      — põe o jogador ao lado do skate do jogador (Skate_do_jogador) e diz a distância/estado
//  montar  — AlternarMontar(true) como o E
//  andar   — segura frente + remar (FrenteTeste/CorrerTeste) e mede o deslocamento em 3 s (grava tools/otimiza/skate.txt)
//  estado  — skate ativo, fase, velocidade, posição, congelado, o que o E mostraria
using UnityEngine; using UnityEditor; using System.Reflection;
public static class Script {
  const string ARG = "@ARG@"; const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  static object G(object o, string n) { var f = o.GetType().GetField(n, F); return f != null ? f.GetValue(o) : o.GetType().GetProperty(n, F)?.GetValue(o); }
  static Vector3 p0; static double fim;
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); var jog = (PipaVerse.Jogador)G(j, "jogador");
    var sk = jog.GetComponent<PipaVerse.Skate>(); var go = GameObject.Find("Skate_do_jogador"); if (go == null || go.GetComponent<PipaVerse.Skateboard>().Montado) { }
    if (ARG == "ir") { if (go == null) return "Skate_do_jogador NÃO existe na cena";
      jog.Teleportar(go.transform.position + go.transform.right * 0.9f + Vector3.up * 0.1f); return "jogador ao lado do skate em " + go.transform.position; }
    if (ARG == "montar") return "AlternarMontar → " + sk.AlternarMontar(true) + " ativo=" + sk.Ativo + " dist=" + sk.DistanciaSkate();
    if (ARG.StartsWith("andar")) { p0 = jog.transform.position; PipaVerse.Skate.FrenteTeste = 1f; PipaVerse.Skate.CorrerTeste = ARG.EndsWith("_w") ? false : true; fim = EditorApplication.timeSinceStartup + 6;
      EditorApplication.update += Medir; return "andando 3 s"; }
    return $"anim={G(sk, "anim")} skate existe={(go != null)} ativo={sk.Ativo} fase={G(sk, "fase")} v={G(sk, "v")} congelado={jog.congelado} grounded={jog.grounded} pos={jog.transform.position} distSkate={sk.DistanciaSkate()} enabled={sk.enabled}";
  }
  static void Medir() {
    if (Application.isPlaying && EditorApplication.timeSinceStartup < fim) return;
    EditorApplication.update -= Medir; PipaVerse.Skate.FrenteTeste = null; PipaVerse.Skate.CorrerTeste = null;
    var jog = Object.FindFirstObjectByType<PipaVerse.Jogador>();
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/otimiza/skate.txt", $"andou {Vector3.Distance(p0, jog.transform.position):F2} m em 6 s (de {p0} para {jog.transform.position})");
  }
}
