using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() { var s = "";
  foreach (var n in new[] { "simbolo", "remendo", "remendo_laje" }) {
    foreach (var path in new[] { "Assets/PipaVerse/Resources/TrabalhoPipa/" + n + ".prefab", "Assets/PipaVerse/FonteGlb/TrabalhoPipa/" + n + ".glb" }) {
      var g = AssetDatabase.LoadAssetAtPath<GameObject>(path); if (!g) { s += path + " nao achou | "; continue; }
      foreach (var r in g.GetComponentsInChildren<Renderer>(true)) { Mesh m = r is SkinnedMeshRenderer sk ? sk.sharedMesh : r.GetComponent<MeshFilter>()?.sharedMesh; if (!m) continue;
        s += $"{path.Split('/').Last()}:{r.GetType().Name} v={m.vertexCount} bs={m.blendShapeCount} b={m.bounds.size:F3}";
        if (m.blendShapeCount > 0) { var dv = new Vector3[m.vertexCount]; m.GetBlendShapeFrameVertices(0, 0, dv, null, null); s += $" nome={m.GetBlendShapeName(0)} peso={m.GetBlendShapeFrameWeight(0,0)} maxDelta={dv.Max(d => d.magnitude):F3} lossy={r.transform.lossyScale:F3}"; }
        s += " | "; } } }
  return s; } }
