// O12G — SÓ LÊ: cena ativa, se tem mudança não salva, e quantos prédios LP_ existem.
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  var c = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
  int lp = Object.FindObjectsByType<LODGroup>(FindObjectsInactive.Include, FindObjectsSortMode.None).Count(l => l.name.StartsWith("LP_"));
  return $"{c.path} dirty={c.isDirty} LP={lp} play={EditorApplication.isPlaying}";
} }
