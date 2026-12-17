// 25/11/2026 (P04, V4): A/B do tornozelo dos empinadores — @ARG@ = "b" desliga o PesNoChaoNpc nos empinadores de índice ímpar
// (ordenados pelo nome; lista gravada em medidas/ab_pes.txt) | "a" religa todos. O censo da mesma rodada mostra o tornozelo de cada um:
// se os desligados ficarem dentro de −35…+20° e os ligados fora, a dorsiflexão vem do ajuste do pé; se ambos fora, vem da POSE do clipe.
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script_ab { const string ARG = "@ARG@";
  public static string Run() {
    if (!EditorApplication.isPlaying) return "fora do Play";
    var emp = Object.FindObjectsByType<PipaVerse.EmpinarComoJogador>(FindObjectsSortMode.None).OrderBy(e => e.name).ToList();
    var sb = new System.Text.StringBuilder($"{System.DateTime.Now:HH:mm:ss} A/B pés ({ARG}): ");
    for (int i = 0; i < emp.Count; i++) {
      foreach (var pn in emp[i].GetComponentsInChildren<PipaVerse.Avatares.PesNoChaoNpc>(true)) {
        bool liga = ARG == "a" || i % 2 == 0; pn.enabled = liga;
        sb.Append($"{emp[i].name}={(liga ? "LIGADO" : "desligado")} ");
      }
    }
    var s = sb.ToString(); System.IO.File.AppendAllText("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p04_npcs/medidas/ab_pes.txt", s + "\n"); return s;
  }
}
