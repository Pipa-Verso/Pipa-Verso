var sb = new System.Text.StringBuilder(); int n = 0;
var raiz = UnityEngine.GameObject.Find("EscadasBlender");
var cols = UnityEngine.GameObject.Find("Colisao").GetComponentsInChildren<UnityEngine.BoxCollider>(true);
foreach (var mc in raiz.GetComponentsInChildren<UnityEngine.MeshCollider>(true))
{
  if (!mc.name.StartsWith("Escada_")) continue;
  var b = mc.bounds; b.Expand(new UnityEngine.Vector3(0.1f, 0.2f, 0.1f));
  foreach (var c in cols)
  {
    var cb = c.bounds;
    if (cb.size.x > 20f || cb.size.z > 20f || UnityEngine.Mathf.Min(cb.size.x, cb.size.z) > 0.75f) continue;
    if (!(b.Contains(cb.min) && b.Contains(cb.max))) continue;
    if (c.enabled) { UnityEditor.Undo.RecordObject(c, "bloco"); c.enabled = false; n++; }
  }
}
var mr = UnityEngine.GameObject.Find("EscadasBlender/Escada_1461")?.GetComponent<UnityEngine.MeshRenderer>();
string mats = mr == null ? "sem renderer" : string.Join(",", System.Linq.Enumerable.Select(mr.sharedMaterials, m => m.name + "(" + m.shader.name + " tex=" + (m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") ? m.GetTexture("_BaseMap").name : "-") + ")"));
var cena = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(cena); UnityEditor.SceneManagement.EditorSceneManager.SaveScene(cena);
return $"desligados={n} salvo | materiais escada: {mats}";
