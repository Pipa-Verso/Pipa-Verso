// T3 (12/12/2026): teste do lobby no editor contra o Nakama LOCAL — servidor e bilhete pelo SessionState (só esta sessão do editor).
using UnityEditor; using UnityEngine.SceneManagement;
public static class Script { public static string Run() {
  SessionState.SetString("PV_ServidorTeste", "http://127.0.0.1:17380|chave-servidor-teste");
  SessionState.SetString("PV_Bilhete", "@ARG@");
  return "teste local ligado; cena=" + SceneManager.GetActiveScene().path + " play=" + EditorApplication.isPlaying; } }
