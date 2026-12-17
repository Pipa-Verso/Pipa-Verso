// PP (06/11/2026): no Play pela Abertura — comecar (clica Começar, pula cutscenes) | estado | sair (porta do quarto) | menu (pausa → menu inicial)
using UnityEngine; using System.Reflection; using UnityEngine.SceneManagement;
public static class Script { const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  static object P(object o, string n) => o.GetType().GetProperty(n, F)?.GetValue(o);
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var a = "comecar"; var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
    if (a == "comecar") { PipaVerse.Jogo.PularCutscenesTeste = true; bool m = PipaVerse.Demo.TelaAbertura.MenuAberto; PipaVerse.Demo.TelaAbertura.PercursoComecar(); return "menu=" + m + " começar"; }
    if (a == "sair") { j.GetType().GetMethod("TesteSairDoQuarto", F).Invoke(j, null); return "saindo do quarto"; }
    if (a == "menu") { j.GetType().GetMethod("TesteVoltarAoMenu", F).Invoke(j, null); return "voltando ao menu"; }
    var jog = Object.FindFirstObjectByType<PipaVerse.Jogador>();
    string cenas = ""; for (int i = 0; i < SceneManager.sceneCount; i++) cenas += SceneManager.GetSceneAt(i).name + (SceneManager.GetSceneAt(i).isLoaded ? "" : "(carregando)") + " ";
    return $"ativa={SceneManager.GetActiveScene().name} cenas={cenas} menu={PipaVerse.Demo.TelaAbertura.MenuAberto} jogo={(j != null)} noquarto={(j != null && (bool)P(j, "TesteNoQuarto"))} narua={(j != null && (bool)P(j, "TesteNaRua"))} prologo={(j != null && j.EmPrologo)} pos={(jog != null ? jog.Posicao.ToString("F2") : "-")} t={Time.realtimeSinceStartup:F0}";
  } }
