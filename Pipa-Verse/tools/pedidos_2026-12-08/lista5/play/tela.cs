// 08/12/2026 lista de 5, item 1 — menu de pausa/inicial: abre as Configurações, lista a linha "Tela cheia", aperta Janela e depois
// Tela cheia (no editor só registra o pedido [Tela]; a troca de verdade é na janela do .exe) e tira foto do cartão.
using System.Linq; using System.Reflection; using UnityEngine; using PipaVerse.Demo;
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    EstadoDemo.SemGravar = true;
    var m = Object.FindObjectsByType<MenuInicial>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault();
    if (m == null) return "sem MenuInicial";
    m.GetType().GetMethod("AbrirConfig", F).Invoke(m, new object[] { true });
    var bs = m.GetComponentsInChildren<UnityEngine.UI.Button>(true).Where(b => b.name.StartsWith("tela_")).ToArray();
    string antes = string.Join(",", bs.Select(b => $"{b.GetComponentInChildren<UnityEngine.UI.Text>().text}={((UnityEngine.UI.Image)b.targetGraphic).color}"));
    int pref0 = PlayerPrefs.GetInt(MenuInicial.CHAVE_TELA, -1);
    bs.FirstOrDefault(b => b.name == "tela_1")?.onClick.Invoke();
    string depois = string.Join(",", bs.Select(b => $"{b.GetComponentInChildren<UnityEngine.UI.Text>().text}={((UnityEngine.UI.Image)b.targetGraphic).color}"));
    bs.FirstOrDefault(b => b.name == "tela_0")?.onClick.Invoke();
    string n = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/lista5_2026-12-08/config_tela_cheia.png";
    System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(n)); ScreenCapture.CaptureScreenshot(n);
    return $"botões {bs.Length}: antes [{antes}] após Janela [{depois}] | modo agora {Screen.fullScreenMode} | pref antes {pref0} depois {PlayerPrefs.GetInt(MenuInicial.CHAVE_TELA, -1)} (teste não grava) | foto {n}";
  }
}
