// t15 (02/12/2026): SÓ LEITURA — lista os filhos do FBX SM_Pista_PISTA_SkateReelo (malha, materiais, submalhas, caixa) e,
// na cena aberta (se for ReeloCity), os filhos das instâncias das pistas com componentes.
using UnityEngine; using UnityEditor; using System.Text; using System.Linq;
public static class Script {
  static string Cam(Transform t) { var s = t.name; for (var p = t.parent; p != null; p = p.parent) s = p.name + "/" + s; return s; }
  public static string Run() {
    var sb = new StringBuilder();
    sb.AppendLine("play=" + EditorApplication.isPlaying + " compilando=" + EditorApplication.isCompiling);
    var fbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/PipaVerse/Environment/SkateParks/PISTA_SkateReelo/Models/SM_Pista_PISTA_SkateReelo.fbx");
    foreach (var t in fbx.GetComponentsInChildren<Transform>(true)) {
      var mf = t.GetComponent<MeshFilter>(); var r = t.GetComponent<MeshRenderer>(); var m = mf ? mf.sharedMesh : null;
      sb.AppendLine($"FBX {Cam(t)} id={GlobalObjectId.GetGlobalObjectIdSlow(t.gameObject).targetObjectId} malha={(m ? m.name + " v" + m.vertexCount + " sub" + m.subMeshCount + " b" + m.bounds.center.ToString("F1") + m.bounds.size.ToString("F1") : "-")} mats={(r ? string.Join(",", r.sharedMaterials.Select(x => x ? x.name : "null")) : "-")}");
    }
    for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++) {
      var c = UnityEngine.SceneManagement.SceneManager.GetSceneAt(i); sb.AppendLine("cena " + c.path + " dirty=" + c.isDirty);
      foreach (var g in c.GetRootGameObjects()) foreach (var t in g.GetComponentsInChildren<Transform>(true))
        if (t.name == "SM_Pista_PISTA_SkateReelo")
          foreach (var f in t.GetComponentsInChildren<Transform>(true)) {
            var r = f.GetComponent<Renderer>(); var mf = f.GetComponent<MeshFilter>();
            sb.AppendLine($"  {Cam(f)} comps={string.Join(",", f.GetComponents<Component>().Select(x => x.GetType().Name))} malha={(mf && mf.sharedMesh ? mf.sharedMesh.name : "-")} mats={(r ? string.Join(",", r.sharedMaterials.Select(x => x ? x.name : "null")) : "-")} caixa={(r ? r.bounds.center.ToString("F1") + r.bounds.size.ToString("F1") : "-")}");
          }
    }
    return sb.ToString();
  }
}
