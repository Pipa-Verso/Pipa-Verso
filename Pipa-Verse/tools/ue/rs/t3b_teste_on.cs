// T3 (12/12/2026): teste do lobby no editor contra o Nakama LOCAL — servidor e bilhete pelo SessionState (só esta sessão do editor).
using UnityEditor; using UnityEngine.SceneManagement;
public static class Script { public static string Run() {
  SessionState.SetString("PV_ServidorTeste", "http://127.0.0.1:17380|chave-servidor-teste");
  SessionState.SetString("PV_Bilhete", "5826d2df-eca1-42c0-8694-dcb03d3fd206.e6814bdede900939af4129b71e928887a766a9ca354b1187805ee2807cf776c6");
  return "teste local ligado; cena=" + SceneManager.GetActiveScene().path + " play=" + EditorApplication.isPlaying; } }
