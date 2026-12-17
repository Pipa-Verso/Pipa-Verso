// 08/12/2026 item 1 na PAUSA (dentro da cidade): abre o menu de pausa, Configurações, aperta Janela e Tela cheia, foto, fecha.
using System.Linq; using System.Reflection; using UnityEngine; using UnityEditor; using PipaVerse.Demo;
public static class Script {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  static int quadros; static MenuInicial m; static EditorApplication.CallbackFunction cb;
  public static string Run() {
    EstadoDemo.SemGravar = true;
    m = Object.FindObjectsByType<MenuInicial>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault();
    m.Mostrar(true, true);
    m.GetType().GetMethod("AbrirConfig", F).Invoke(m, new object[] { true });
    var bs = m.GetComponentsInChildren<UnityEngine.UI.Button>(true).Where(b => b.name.StartsWith("tela_")).ToArray();
    bs.First(b => b.name == "tela_1").onClick.Invoke(); bs.First(b => b.name == "tela_0").onClick.Invoke();
    string cores = string.Join(",", bs.Select(b => $"{b.GetComponentInChildren<UnityEngine.UI.Text>().text}={((UnityEngine.UI.Image)b.targetGraphic).color}"));
    ScreenCapture.CaptureScreenshot("D:/Pipa Verse/Pipa-Verse/production/qa/evidence/lista5_2026-12-08/config_tela_cheia_pausa.png");
    quadros = 0; if (cb != null) EditorApplication.update -= cb;
    cb = () => { if (++quadros >= 30) { m.GetType().GetMethod("AbrirConfig", F).Invoke(m, new object[] { false }); m.Mostrar(false); EditorApplication.update -= cb; cb = null; } };
    EditorApplication.update += cb;
    return $"pausa aberta; botões depois de Tela cheia: {cores}; pref {PlayerPrefs.GetInt(MenuInicial.CHAVE_TELA, -1)} (teste não grava)";
  }
}
