// t35: abre a ReeloCity aditiva (só leitura) e deixa aberta para as próximas chamadas; t35_fechar.cs fecha sem salvar
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement;
public static class Script { public static string Run() { var t0 = Time.realtimeSinceStartup;
  var c = UnityEngine.SceneManagement.SceneManager.GetSceneByPath("Assets/PipaVerse/Cenas/ReeloCity.unity");
  if (!c.isLoaded) c = EditorSceneManager.OpenScene("Assets/PipaVerse/Cenas/ReeloCity.unity", OpenSceneMode.Additive);
  Physics.SyncTransforms(); return $"aberta {c.isLoaded} em {Time.realtimeSinceStartup - t0:F1}s"; } }
