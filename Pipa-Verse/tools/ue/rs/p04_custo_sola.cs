// 26/11/2026 (P04 SOLA DO APOIO): CUSTO da conta da sola, sem mexer no jogo. "@ARG@" = raio em m (ex.: 60).
// Para cada PesNoChaoNpc ligado a até <raio> m do jogador: cronometra 200 chamadas de FolgaSola() (a mesma conta que o Ajustar faz: pontos
// da sola na pose + chão) e separa quem usa a FAIXA inteira da sola (solaPerto = True, até SOLA_PERTO_M da câmera) de quem usa só o leque.
// Devolve: quantos de cada, pontos por NPC (mediana) e microssegundos por chamada (mediana e soma), e a soma por quadro supondo 3 chamadas
// por NPC por quadro (LateUpdate + depois da pose + SolaDepoisDeTudo). Só lê: FolgaSola não move nada.
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using System.Reflection; using System.Globalization;
public static class Script { const string ARG = "@ARG@";
  public static string Run() {
    if (!EditorApplication.isPlaying) return "fora do Play";
    const BindingFlags B = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public; var ci = CultureInfo.InvariantCulture;
    float raio = float.Parse(ARG.Trim(), ci); var j = PipaVerse.Jogador.Atual; if (j == null) return "sem jogador"; var pj = j.transform.position;
    var fPerto = typeof(PipaVerse.Avatares.PesNoChaoNpc).GetField("solaPerto", B);
    var perto = new List<double>(); var longe = new List<double>(); var nPerto = new List<int>(); var nLonge = new List<int>(); int semPontos = 0;
    var sw = new System.Diagnostics.Stopwatch();
    foreach (var p in Object.FindObjectsByType<PipaVerse.Avatares.PesNoChaoNpc>(FindObjectsSortMode.None)) {
      if (p == null || !p.isActiveAndEnabled || (p.transform.position - pj).sqrMagnitude > raio * raio) continue;
      if (p.PontosDaSola == 0) { semPontos++; continue; }
      p.FolgaSola(); sw.Restart(); for (int i = 0; i < 200; i++) p.FolgaSola(); sw.Stop();
      double us = sw.Elapsed.TotalMilliseconds * 1000.0 / 200.0; bool ehPerto = fPerto != null && (bool)fPerto.GetValue(p);
      (ehPerto ? perto : longe).Add(us); (ehPerto ? nPerto : nLonge).Add(p.PontosDaSola);
    }
    double Med(List<double> l) { if (l.Count == 0) return 0; var o = l.OrderBy(x => x).ToList(); return o[o.Count / 2]; }
    int MedI(List<int> l) { if (l.Count == 0) return 0; var o = l.OrderBy(x => x).ToList(); return o[o.Count / 2]; }
    double soma = perto.Sum() + longe.Sum();
    return string.Format(ci, "CUSTO da sola a até {0:F0} m: faixa inteira (perto) {1} NPCs, leque {2} pontos (mediana; a faixa não entra nesta contagem), {3:F1} µs por chamada (mediana), soma {4:F0} µs | só leque (longe) {5} NPCs, {6} pontos, {7:F1} µs por chamada, soma {8:F0} µs | sem pontos {9} | por quadro com 3 chamadas por NPC: {10:F2} ms",
      raio, perto.Count, MedI(nPerto), Med(perto), perto.Sum(), longe.Count, MedI(nLonge), Med(longe), longe.Sum(), semPontos, soma * 3.0 / 1000.0);
  }
}
