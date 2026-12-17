// 25/11/2026 (P04) — Play POR SETORES: devolve se o setor terminou de carregar (cargas em andamento = 0) e quantos moradores,
// assentos (AssentoNpc), animais e cenas Perto_/Medio_ estão carregados perto do jogador, para a rodada só medir com o setor pronto.
using UnityEngine; using UnityEditor;
public static class Script {
  public static string Run() {
    if (!EditorApplication.isPlaying) return "ERRO fora do Play";
    var j = PipaVerse.Jogador.Atual; Vector3 p = j != null ? j.transform.position : Vector3.zero;
    int mor = 0, sent = 0, ani = 0;
    foreach (var m in Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsSortMode.None)) if ((m.transform.position - p).sqrMagnitude < 80f * 80f) mor++;
    foreach (var a in Object.FindObjectsByType<PipaVerse.AssentoNpc>(FindObjectsSortMode.None)) if ((a.transform.position - p).sqrMagnitude < 80f * 80f) sent++;
    foreach (var c in Object.FindObjectsByType<Animator>(FindObjectsSortMode.None))
      if (c.GetComponentInParent<PipaVerse.Morador>() == null && c.GetComponentInParent<PipaVerse.Jogador>() == null && (c.transform.position - p).sqrMagnitude < 80f * 80f) ani++;
    int perto = 0, medio = 0;
    for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++) {
      var s = UnityEngine.SceneManagement.SceneManager.GetSceneAt(i); if (!s.isLoaded) continue;
      if (s.name.StartsWith("Perto_")) perto++; else if (s.name.StartsWith("Medio_")) medio++;
    }
    int and = PipaVerse.Mundo.CenasSetores.EmAndamento;
    return $"pronto={(and == 0)} andamento={and} perto={perto} medio={medio} moradores80={mor} assentosNpc80={sent} outrosAnimators80={ani} jogador={p.x:0},{p.y:0.0},{p.z:0}";
  }
}
