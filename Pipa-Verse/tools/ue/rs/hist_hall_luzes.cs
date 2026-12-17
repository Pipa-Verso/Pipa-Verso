using UnityEditor; using UnityEditor.SceneManagement; using UnityEngine;
// Luz do Hall da Fama: cada spot ilumina a sua fotografia (luz quente em cone) e 3 luzes gerais no salão.
public static class Script { public static string Run() {
  var ex = GameObject.Find("Hall_Exposicao"); if (ex == null) return "sem exposição";
  var velho = ex.transform.Find("Luzes_Hall"); if (velho != null) Object.DestroyImmediate(velho.gameObject);
  var raiz = new GameObject("Luzes_Hall").transform; raiz.SetParent(ex.transform, true); int n = 0;
  foreach (var t in ex.GetComponentsInChildren<Transform>()) {
    if (!t.name.StartsWith("Spot_Lente")) continue;
    var r = t.GetComponent<Renderer>(); var c = r ? r.bounds.center : t.position;
    var go = new GameObject("Luz_" + t.name); go.transform.SetParent(raiz, true); go.transform.position = c;
    go.transform.rotation = Quaternion.LookRotation(new Vector3(0, -0.9f, 0.55f));     // para baixo e para a parede do fundo (+z)
    var l = go.AddComponent<Light>(); l.type = LightType.Spot; l.spotAngle = 55; l.range = 4.5f; l.intensity = 2.2f; l.color = new Color(1f, 0.9f, 0.72f); l.shadows = LightShadows.None; n++;
  }
  foreach (var x in new[] { 760f, 770f, 780f }) {
    var go = new GameObject("Luz_Salao"); go.transform.SetParent(raiz, true); go.transform.position = new Vector3(x, 3.9f, 113.5f);
    var l = go.AddComponent<Light>(); l.type = LightType.Point; l.range = 14f; l.intensity = 1.4f; l.color = new Color(1f, 0.95f, 0.85f); l.shadows = LightShadows.None;
  }
  EditorSceneManager.MarkSceneDirty(ex.scene); EditorSceneManager.SaveScene(ex.scene);
  return $"luzes do Hall: {n} spots + 3 gerais";
} }
