using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq;
public static class Script { public static string Run() {
  if (Application.isPlaying) return "em Play: nada";
  var car = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(t => t.name == "Carretel_v3"); if (car == null) return "sem";
  Undo.RecordObject(car, "t02 afastar"); var p0 = car.position; car.position = p0 + new Vector3(0f, 0f, 0.15f);
  EditorSceneManager.MarkSceneDirty(car.gameObject.scene); bool ok = EditorSceneManager.SaveScene(car.gameObject.scene);
  return "de " + p0.ToString("F3") + " para " + car.position.ToString("F3") + " salvo=" + ok; } }
