int desl = 0, del = 0;
var eb = UnityEngine.GameObject.Find("EscadasBlender").transform;
foreach (UnityEngine.Transform t in eb) { var i = t.name.LastIndexOf('_'); if (i > 0 && int.TryParse(t.name.Substring(i + 1), out var id) && id >= 1467 && t.gameObject.activeSelf) { UnityEditor.Undo.RecordObject(t.gameObject, "codex"); t.gameObject.SetActive(false); desl++; } }
foreach (var r in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects()) if (r.name == "EscadasPredios") { UnityEditor.Undo.DestroyObjectImmediate(r); del++; }
UnityEngine.Physics.SyncTransforms();
return "desligados " + desl + " raizes apagadas " + del;
