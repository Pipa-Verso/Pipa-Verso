var g = UnityEngine.GameObject.Find("CasaFavela_LN_162_C_93c793"); if (g == null) return "nao achou";
var sb = new System.Text.StringBuilder();
foreach (var t in g.GetComponentsInChildren<UnityEngine.Transform>(true)) if (t.name == "COL") { foreach (var c in t.GetComponents<UnityEngine.Component>()) sb.Append(c.GetType().Name + (c is UnityEngine.MeshCollider mc ? "(" + (mc.sharedMesh ? mc.sharedMesh.name : "-") + ")" : "") + " "); sb.Append(" ativo=" + t.gameObject.activeInHierarchy + " | "); }
return sb.ToString();
