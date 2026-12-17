using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  Physics.SyncTransforms(); var ap = new List<GameObject>();
  foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)) { if (!t.name.StartsWith("Arbusto_muro")) continue;
    var b = t.GetComponentInChildren<Renderer>().bounds;
    var hs = Physics.RaycastAll(new Vector3(b.center.x, b.min.y + 3f, b.center.z), Vector3.down, 6f, ~0, QueryTriggerInteraction.Ignore).Where(h => !h.collider.transform.IsChildOf(t)).OrderBy(h => h.distance).ToArray();
    if (hs.Length == 0 || Mathf.Abs(hs[0].point.y - b.min.y) > 0.15f) ap.Add(t.gameObject); }
  var nomes = string.Join(",", ap.Select(g => g.name)); foreach (var g in ap) Object.DestroyImmediate(g);
  var sc = EditorSceneManager.GetActiveScene(); EditorSceneManager.MarkSceneDirty(sc);
  return $"apagados {ap.Count}: {nomes} salva={EditorSceneManager.SaveScene(sc)}"; } }
