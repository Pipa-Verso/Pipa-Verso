// 05/11/2026 agente II — reabre a ReeloCity do disco SEM salvar (descarta a sujeira do teste de colisores, que deixou tudo igual)
public static class Script { public static string Run() {
  var c = UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/PipaVerse/Cenas/ReeloCity.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
  return "reaberta suja=" + c.isDirty; } }
