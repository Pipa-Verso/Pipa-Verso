// o12j: a ReeloCity ficou marcada como suja logo depois de gravar (sem mudança minha nova): grava de novo, só ela
using UnityEditor.SceneManagement; using UnityEngine.SceneManagement;
public static class Script { public static string Run() {
  if (UnityEditor.EditorApplication.isPlaying) return "ERRO: Play";
  for (int i = 0; i < SceneManager.sceneCount; i++) { var s = SceneManager.GetSceneAt(i);
    if (s.name == "ReeloCity") { bool suja = s.isDirty; bool ok = EditorSceneManager.SaveScene(s); return $"suja={suja} gravou={ok} agora suja={s.isDirty}"; } }
  return "ReeloCity não aberta"; } }
