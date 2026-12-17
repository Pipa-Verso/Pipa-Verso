// T3 (12/12/2026): teste do lobby no editor contra o Nakama LOCAL — servidor e bilhete pelo SessionState (só esta sessão do editor).
using UnityEditor; using UnityEngine.SceneManagement;
public static class Script { public static string Run() {
  SessionState.SetString("PV_ServidorTeste", "http://127.0.0.1:17380|chave-servidor-teste");
  SessionState.SetString("PV_Bilhete", "96002c4d-c0a4-4341-9e3c-ef005a372f7c.42650942e1c40e638aab5061d4eaaac03fa538fcf63fb1bb1367fcd214e7a4d2");
  return "teste local ligado; cena=" + SceneManager.GetActiveScene().path + " play=" + EditorApplication.isPlaying; } }
