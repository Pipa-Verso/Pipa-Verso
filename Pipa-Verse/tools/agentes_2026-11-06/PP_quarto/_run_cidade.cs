// PP: cidade = vazia (fecha a ReeloCity sem salvar nada e deixa uma cena vazia, para o Play pela Abertura não ter a cidade
// carregada duas vezes no editor) | cidade (abre a ReeloCity de volta)
using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "em Play";
  if ("cidade" == "vazia") { var c = SceneManager.GetActiveScene(); if (c.isDirty) return "cena ativa com mudança não salva: não fechei"; EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); return "cena vazia"; }
  EditorSceneManager.OpenScene("Assets/PipaVerse/Cenas/ReeloCity.unity", OpenSceneMode.Single); return "ReeloCity aberta"; } }
