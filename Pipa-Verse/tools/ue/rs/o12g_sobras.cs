// O12G — SÓ LÊ: onde estão as malhas antigas que sobraram (PrediosCentro / Praca_Casa2.glb / Predio1.glb) e colisores com essas malhas.
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script {
  static string C(Transform t) { var s = t.name; while (t.parent != null) { t = t.parent; s = t.name + "/" + s; } return s; }
  static bool Velha(Mesh m) { if (m == null) return false; var p = AssetDatabase.GetAssetPath(m); return p.Contains("/PrediosCentro/") || p.EndsWith("Praca_Casa2.glb") || p.EndsWith("Predio1.glb") || p.EndsWith("Praca_Casa2_LOD1.glb") || p.EndsWith("Predio1_LOD1.glb"); }
  public static string Run() {
    var a = Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(m => Velha(m.sharedMesh)).Select(m => C(m.transform) + " <" + System.IO.Path.GetFileName(AssetDatabase.GetAssetPath(m.sharedMesh)) + "> ativo=" + m.gameObject.activeInHierarchy + " rend=" + (m.GetComponent<MeshRenderer>() != null));
    var b = Object.FindObjectsByType<MeshCollider>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(m => Velha(m.sharedMesh)).Select(m => "COL " + C(m.transform));
    var r = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(t => t.name == "Predio_3_old_residential_building_4k").Select(t => C(t) + " filhos=" + t.childCount + " comps=" + string.Join(",", t.GetComponentsInChildren<Component>(true).Select(c => c.GetType().Name).Distinct()));
    return string.Join(" || ", a.Concat(b).Concat(r));
  }
}
