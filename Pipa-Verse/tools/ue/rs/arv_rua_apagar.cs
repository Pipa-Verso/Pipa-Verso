using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: em Play";
  Physics.SyncTransforms(); var apagar = new List<GameObject>();
  foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)) {
    bool am = t.name.StartsWith("Arbusto_muro"), a401 = t.name == "Arvore_401" && t.parent && t.parent.name == "Bairro_Centro";
    if (!am && !a401) continue; var rs = t.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) continue;
    var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
    var hs = Physics.RaycastAll(new Vector3(b.center.x, b.min.y + 1.2f, b.center.z), Vector3.down, 3f, ~0, QueryTriggerInteraction.Ignore).Where(h => !h.collider.transform.IsChildOf(t)).OrderBy(h => h.distance).ToArray();
    if (hs.Length == 0) continue; var n = hs[0].collider.name;
    if (a401 && n == "Asfalto" || am && n.StartsWith("LN_R1_")) apagar.Add(t.gameObject); }
  var nomes = string.Join(",", apagar.Select(g => g.name));
  foreach (var g in apagar) Object.DestroyImmediate(g);
  var sc = EditorSceneManager.GetActiveScene(); EditorSceneManager.MarkSceneDirty(sc); bool ok = EditorSceneManager.SaveScene(sc);
  return $"apagadas {apagar.Count}: {nomes} | salva={ok}"; } }
