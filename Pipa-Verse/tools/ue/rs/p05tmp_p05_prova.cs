// 24/11/2026 (P05, prova depois de gerar): NO PLAY, só lê — modo do PlayCidade (precisa dizer "cidade em pedaços"), cenas carregadas
// (núcleo + Perto_*/Medio_*/Longe_*; qualquer outra é listada) e memória do processo. ARG = rótulo; acrescenta em medidas/prova_play.txt.
using UnityEngine; using UnityEngine.SceneManagement; using System.Linq;
public static class Script {
  const string ARG = "postes_fim";
  public static string Run() {
    var nomes = Enumerable.Range(0, SceneManager.sceneCount).Select(i => SceneManager.GetSceneAt(i)).Where(c => c.isLoaded).Select(c => c.name).ToList();
    int perto = nomes.Count(n => n.StartsWith("Perto_")), medio = nomes.Count(n => n.StartsWith("Medio_")), longe = nomes.Count(n => n.StartsWith("Longe_"));
    var outras = nomes.Where(n => !n.StartsWith("Perto_") && !n.StartsWith("Medio_") && !n.StartsWith("Longe_")).ToList();
    var p = System.Diagnostics.Process.GetCurrentProcess(); p.Refresh();
    var j = Object.FindFirstObjectByType<PipaVerse.Jogador>();
    var r = $"{System.DateTime.Now:dd/MM HH:mm:ss} {ARG}: {PipaVerse.EditorTools.Cidade.PlayCidade.Descricao} | play={Application.isPlaying} | cenas {nomes.Count} (Perto {perto}, Medio {medio}, Longe {longe}; outras: {string.Join(", ", outras)}) | processo working set {p.WorkingSet64 / 1048576} MB | jogador {(j ? j.transform.position.ToString("F1") : "-")}";
    System.IO.File.AppendAllText("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p05_postes_fios/medidas/prova_play.txt", r + "\n");
    return r;
  }
}
