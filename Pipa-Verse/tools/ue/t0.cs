var s = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
var sb = new System.Text.StringBuilder(); sb.AppendLine(s.path + " roots=" + s.rootCount);
foreach (var r in s.GetRootGameObjects()) sb.AppendLine(r.name + " filhos=" + r.transform.childCount);
foreach (var n in new[]{"obj2_85fddd","obj3_ce25f7","obj4_572480"}) { var g = UnityEngine.GameObject.Find(n); sb.AppendLine(n + " -> " + (g==null?"null": g.transform.position + " " + g.GetComponent<UnityEngine.Renderer>()?.sharedMaterial?.name + " layer " + g.layer + " path " + UnityEditor.AnimationUtility.CalculateTransformPath(g.transform, null))); }
return sb.ToString();
