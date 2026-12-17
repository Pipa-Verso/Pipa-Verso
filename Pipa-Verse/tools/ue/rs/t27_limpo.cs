using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  var todos = Resources.FindObjectsOfTypeAll<GameObject>().Where(g => g.scene.IsValid());
  int n = todos.Count(g => g.name.StartsWith("t27_") || g.name == "luz_poste" || g.name == "LampadasPostes" || g.name == "lampada" || (g.name=="Sphere" && g.transform.parent==null));
  var sc = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
  var txt = System.IO.File.ReadAllText(sc.path); int b115 = System.Text.RegularExpressions.Regex.Matches(txt, "--- !u!115 ").Count;
  return "sobras T27 na cena=" + n + " cena=" + sc.path + " suja=" + sc.isDirty + " blocos !u!115 no arquivo=" + b115 + " sol=" + RenderSettings.sun?.intensity;
}}
