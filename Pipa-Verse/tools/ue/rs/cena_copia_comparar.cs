// 19/10/2026 (chuva/painel): FORA DO PLAY — salva uma CÓPIA da ReeloCity aberta (com as mudanças não salvas) em Temp/ para
// comparar com o arquivo em disco antes de salvar de verdade. Não salva a cena.
using UnityEditor; using UnityEditor.SceneManagement;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "RECUSADO: em Play";
  var c = EditorSceneManager.GetActiveScene();
  bool ok = EditorSceneManager.SaveScene(c, "Temp/ReeloCity_copia.unity", true);
  return $"copia={ok} suja={c.isDirty} caminho={c.path}"; } }
