var sb = new System.Text.StringBuilder();
foreach (var g in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects()) if (g.name.ToLower().Contains("escada")) sb.Append(g.name + "(" + g.transform.childCount + ") ");
foreach (var c in UnityEngine.Object.FindObjectsByType<UnityEngine.Collider>(UnityEngine.FindObjectsSortMode.None)) if (c.name.StartsWith("cam_escada")) { sb.Append(" | " + c.name + " pai " + c.transform.parent.name + " raiz " + c.transform.root.name); break; }
return sb.ToString();
