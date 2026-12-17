using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  var s = "";
  foreach (var c in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(m => m.GetType().Name == "AberturasInstanciadas")) {
    var so = new SerializedObject(c); so.FindProperty("DistanciaPerto").floatValue = 40f; so.FindProperty("DistanciaSombra").floatValue = 15f; so.FindProperty("DistanciaLonge").floatValue = 320f; so.FindProperty("TamanhoCelula").floatValue = 40f; so.ApplyModifiedProperties();
    c.GetType().GetMethod("Carregar").Invoke(c, null); s += c.name + " ";
  }
  UnityEditor.SceneManagement.EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene()); return s;
} }
