using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using System.Text;
// T08 21/10: SÓ LÊ — estrutura das árvores (grande/ArvGLB_folhas x GLB_3/4) para planejar a troca por modelo já aprovado.
public static class Script { public static string Run() {
  var sb = new StringBuilder();
  var alvo = new[] { "LIB_Arvore_grande", "LIB_Arvore_grande_claro", "LIB_Arvore_grande_escuro", "ArvGLB_folhas", "LIB_ArvoreGLB_3", "LIB_ArvoreGLB_4" };
  foreach (var nome in alvo) {
    var mfs = Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(m => m.sharedMesh && m.sharedMesh.name == nome).ToList();
    sb.AppendLine($"== {nome}: {mfs.Count} ativos={mfs.Count(m => m.gameObject.activeInHierarchy)} asset={(mfs.Count > 0 ? AssetDatabase.GetAssetPath(mfs[0].sharedMesh) : "")}");
    foreach (var m in mfs.Take(2)) {
      var t = m.transform; sb.AppendLine($"   {Cam(t)} pos={t.position:F2} rot={t.eulerAngles:F1} esc={t.lossyScale:F2} comps=[{string.Join(",", t.GetComponents<Component>().Select(c => c.GetType().Name))}] filhos={t.childCount} pai_comps=[{(t.parent ? string.Join(",", t.parent.GetComponents<Component>().Select(c => c.GetType().Name)) : "")}] static={GameObjectUtility.GetStaticEditorFlags(t.gameObject)} lodgroup_pai={(t.GetComponentInParent<LODGroup>() ? Cam(t.GetComponentInParent<LODGroup>().transform) : "-")} bounds={m.GetComponent<Renderer>().bounds.size:F2} mats={string.Join(",", m.GetComponent<Renderer>().sharedMaterials.Select(x => x ? x.name : "null"))}");
    }
  }
  return sb.ToString();
}
static string Cam(Transform t) { var l = new List<string>(); while (t) { l.Insert(0, t.name); t = t.parent; } return string.Join("/", l); }
}
