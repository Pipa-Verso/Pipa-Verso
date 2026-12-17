// 30/10/2026: quantas pipas enroscam em poste/fio nos primeiros 90 s de mundo livre (depois do EspacoPipas usar os mesmos postes e
// fios da pipa). Cada enrosco vai para tools/pipa_jogabilidade/teste_play3.txt com o dono e o lugar. Não mexe em nada do jogo.
using System.Collections; using System.IO; using UnityEngine; using PipaVerse;
public static class Script {
  const string ARQ = "D:/Pipa Verse/Pipa-Verse/tools/pipa_jogabilidade/teste_play3.txt";
  static int n; static float t0;
  static void Log(string s) { File.AppendAllText(ARQ, s + "\n"); }
  static void Viu(Pipa dona, Pipa presa) {
    n++; var p = presa.position;
    float ch = Physics.Raycast(p + Vector3.up * 0.5f, Vector3.down, out var h, 80f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore) ? p.y - h.point.y : -1f;
    Log($"{Time.time - t0,5:F1} s  {dona.owner} ({(dona.leve ? "NPC" : "jogador")}) em {p:F1}, {ch:F1} m acima do que tem embaixo");
  }
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    File.WriteAllText(ARQ, "início " + System.DateTime.Now + "\n"); n = 0; t0 = Time.time;
    Pipa.AoEnroscar -= Viu; Pipa.AoEnroscar += Viu;
    Object.FindFirstObjectByType<Jogo>().StartCoroutine(Fim());
    return "medindo 90 s";
  }
  static IEnumerator Fim() {
    yield return new WaitForSeconds(90f);
    Pipa.AoEnroscar -= Viu;
    Log($"FIM: {n} enroscaram em 90 s; penduradas {PipasEnroscadas.Quantas}; trechos de cabo no planejador {PipaVerse.Demo.EspacoPipas.FiosLidos()}");
  }
}
