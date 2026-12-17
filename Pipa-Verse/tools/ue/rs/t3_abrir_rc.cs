// T3: abre a cena pedida no editor (só se a atual não estiver suja; não grava nada). ARG = caminho da cena.
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "em Play";
  var a = SceneManager.GetActiveScene(); if (a.isDirty) return "ABORTADO: cena atual suja " + a.path;
  EditorSceneManager.OpenScene("Assets/PipaVerse/Cenas/ReeloCity.unity", OpenSceneMode.Single); return "aberta " + SceneManager.GetActiveScene().path; } }
