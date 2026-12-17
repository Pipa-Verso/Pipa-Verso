// Item 12 (11/11/2026): diagnóstico SÓ LEITURA das portas de vidro das 3 lojas no mapa (Reelo Pipas, Reelo Wear, Barbearia).
// Lista renderers e colisores que tocam o vão da porta, vértices dentro da região das folhas e estado da cena.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Text; using System.Linq; using System.Collections.Generic;
public static class Script {
  public static string Run() {
    var sb = new StringBuilder();
    var cena = EditorSceneManager.GetActiveScene();
    sb.AppendLine($"cena {cena.name} suja={cena.isDirty} play={EditorApplication.isPlaying} cenas={EditorSceneManager.sceneCount}");
    // (nome, x0, x1 da porta, yv = linha do vidro)
    var lojas = new (string n, float d0, float d1, float yv)[] { ("pipas", 25.15f, 26.85f, 55.1f), ("roupas", 14.15f, 15.85f, 55.1f), ("barbearia", 39.32f, 40.23f, 55.09f) };
    var rs = Resources.FindObjectsOfTypeAll<MeshRenderer>().Where(r => r.gameObject.scene.IsValid()).ToList();
    var cs = Resources.FindObjectsOfTypeAll<Collider>().Where(c => c.gameObject.scene.IsValid()).ToList();
    foreach (var L in lojas) {
      var reg = new Bounds(); reg.SetMinMax(new Vector3(L.d0 - 0.05f, 0f, L.yv - 0.2f), new Vector3(L.d1 + 0.05f, 2.2f, L.yv + 0.2f));
      sb.AppendLine($"== {L.n} região {reg.min} {reg.max}");
      foreach (var r in rs) {
        if (!r.bounds.Intersects(reg)) continue;
        var mf = r.GetComponent<MeshFilter>(); var m = mf ? mf.sharedMesh : null;
        int n = 0; if (m != null) { try { var v = m.vertices; var tr = r.transform; foreach (var p in v) { var w = tr.TransformPoint(p); if (w.x > L.d0 && w.x < L.d1 && w.y > 0.07f && w.y < 2.06f && w.z > L.yv - 0.06f && w.z < L.yv + 0.08f) n++; } } catch (System.Exception e) { n = -1; sb.AppendLine("  erro " + e.Message); } }
        sb.AppendLine($"  R {Cam(r.transform)} ativo={r.gameObject.activeInHierarchy} mesh={(m ? m.name + " " + AssetDatabase.GetAssetPath(m) + " legivel=" + m.isReadable + " sub=" + m.subMeshCount : "-")} vertsNaFolha={n} static={GameObjectUtility.GetStaticEditorFlags(r.gameObject)} b={r.bounds.min}..{r.bounds.max} lod={(r.GetComponentInParent<LODGroup>(true) ? Cam(r.GetComponentInParent<LODGroup>(true).transform) : "-")} prefab={PrefabUtility.IsPartOfPrefabInstance(r.gameObject)}");
      }
      foreach (var c in cs) {
        Bounds b;
        if (c is BoxCollider bc) { b = new Bounds(bc.transform.TransformPoint(bc.center), Vector3.zero); for (int i = 0; i < 8; i++) b.Encapsulate(bc.transform.TransformPoint(bc.center + Vector3.Scale(bc.size * 0.5f, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1)))); }
        else if (c is MeshCollider mc && mc.sharedMesh) { b = mc.sharedMesh.bounds; var t = c.transform; var bb = new Bounds(t.TransformPoint(b.center), Vector3.zero); for (int i = 0; i < 8; i++) bb.Encapsulate(t.TransformPoint(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1)))); b = bb; }
        else continue;
        if (!b.Intersects(reg)) continue;
        sb.AppendLine($"  C {c.GetType().Name} {Cam(c.transform)} ativo={c.gameObject.activeInHierarchy} trig={c.isTrigger} b={b.min}..{b.max} prefab={PrefabUtility.IsPartOfPrefabInstance(c.gameObject)}");
      }
    }
    return sb.ToString();
  }
  static string Cam(Transform t) { var s = t.name; while (t.parent) { t = t.parent; s = t.name + "/" + s; } return s; }
}
