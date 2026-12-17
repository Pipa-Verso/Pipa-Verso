// 19/10/2026: FORA DO PLAY — salva a ReeloCity (só depois de conferir o diff da cópia).
using UnityEditor; using UnityEditor.SceneManagement;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "RECUSADO: em Play";
  var c = EditorSceneManager.GetActiveScene(); bool ok = EditorSceneManager.SaveScene(c); return $"salva={ok} suja={c.isDirty}"; } }
