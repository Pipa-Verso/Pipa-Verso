using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  var s = ""; int n = 0;
  foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) {
    if (!r.name.StartsWith("LN_R1_") || r.name.Contains("_LOD1") || r.name.Contains("_LOD2")) continue; n++;
    var mf = r.GetComponent<MeshFilter>(); var m = mf.sharedMesh;
    var go = new GameObject("_t"); go.hideFlags = HideFlags.HideAndDontSave; go.transform.SetPositionAndRotation(r.transform.position, r.transform.rotation); go.transform.localScale = r.transform.lossyScale;
    var mc = go.AddComponent<MeshCollider>(); mc.sharedMesh = m;
    foreach (var p in new[]{ new Vector2(40f,304f), new Vector2(10f,308f), new Vector2(60f,306f) })
      if (mc.Raycast(new Ray(new Vector3(p.x, 30, p.y), Vector3.down), out var h, 60)) { int ti = h.triangleIndex*3; string mat="?"; for (int k=0;k<m.subMeshCount;k++){var d=m.GetSubMesh(k); if(ti>=d.indexStart&&ti<d.indexStart+d.indexCount){mat=r.sharedMaterials[k].name;break;}} s += p + " " + r.name + " y=" + h.point.y.ToString("F2") + " " + mat + " ## "; }
    Object.DestroyImmediate(go); }
  return "LN_R1 lod0: " + n + " ## " + s; } }
