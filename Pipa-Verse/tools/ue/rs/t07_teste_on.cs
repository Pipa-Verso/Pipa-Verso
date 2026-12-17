// T3 (12/12/2026): teste do lobby no editor contra o Nakama LOCAL — servidor e bilhete pelo SessionState (só esta sessão do editor).
using UnityEditor; using UnityEngine.SceneManagement;
public static class Script { public static string Run() {
  SessionState.SetString("PV_ServidorTeste", "http://127.0.0.1:17380|chave-servidor-teste");
  SessionState.SetString("PV_Bilhete", "ac6824d1-7aef-404b-aa11-f5435a5481a3.239843b4f2ab8a81d5b873e1cacae9ea22053185e4ad19435baa3385cf18dfe3");
  return "teste local ligado; cena=" + SceneManager.GetActiveScene().path + " play=" + EditorApplication.isPlaying; } }
