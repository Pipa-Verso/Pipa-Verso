var sb = new System.Text.StringBuilder(); int n = 0;
foreach (var r in UnityEngine.GameObject.Find("ModelosCenario").GetComponentsInChildren<UnityEngine.Renderer>(true))
{
    if (!r.name.ToLower().Contains("arvore") && !(r.transform.parent && r.transform.parent.name.ToLower().Contains("arvore"))) continue;
    if (n++ > 6) break;
    sb.Append(r.transform.parent?.name + "/" + r.name + " on=" + r.enabled + "/" + r.gameObject.activeInHierarchy + " mats=");
    foreach (var m in r.sharedMaterials) sb.Append((m ? m.name + "(" + (m.shader ? m.shader.name : "sem shader") + ")" : "NULO") + ",");
    sb.Append(" ; ");
}
return sb.ToString();
