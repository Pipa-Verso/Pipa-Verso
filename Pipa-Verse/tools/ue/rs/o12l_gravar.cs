// O12L (15/11): grava a ReeloCity aberta (só ela; recusa em Play ou se a cena ativa for outra).
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  var c = SceneManager.GetActiveScene(); if (!c.path.EndsWith("Cenas/ReeloCity.unity")) return "ERRO: cena ativa " + c.path;
  bool ok = EditorSceneManager.SaveScene(c); AssetDatabase.SaveAssets(); return "gravada=" + ok + " " + c.path; } }
