// T18: quem tem colisor nos 5 prédios (a parede recortada não pode abrir passagem)
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine.SceneManagement; using System.Linq;
public static class Script { public static string Run() {
  var s = "";
  foreach (var (c, p) in new[] { ("Perto_7_7", "Predio_Q15_044"), ("Perto_7_8", "Predio_Q21_045"), ("Perto_7_5", "Predio_Q9_013"), ("Perto_7_5", "Predio_Q4_015"), ("Perto_6_5", "Predio_Q7_024") }) {
    var sc = SceneManager.GetSceneByPath("Assets/PipaVerse/Gerado/Cidade/Setores/" + c + ".unity"); bool abri = !sc.isLoaded;
    if (abri) sc = EditorSceneManager.OpenScene("Assets/PipaVerse/Gerado/Cidade/Setores/" + c + ".unity", OpenSceneMode.Additive);
    var r = sc.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).First(t => t.name == p);
    s += p + ": " + string.Join(", ", r.GetComponentsInChildren<Collider>(true).Select(k => k.name + ":" + k.GetType().Name + (k is MeshCollider mc && mc.sharedMesh ? "(" + mc.sharedMesh.name + ")" : "") + (k.enabled ? "" : "[off]"))) + "; ";
    if (abri) EditorSceneManager.CloseScene(sc, true);
  }
  return s;
}}
