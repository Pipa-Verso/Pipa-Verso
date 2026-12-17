var sb = new System.Text.StringBuilder();
foreach (var r in UnityEngine.Object.FindObjectsByType<UnityEngine.Renderer>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None)) sb.Append(r.name + "@" + r.gameObject.scene.name + "; ");
foreach (var s in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects()) sb.Append(" raiz:" + s.name);
return sb.ToString();
