var sb = new System.Text.StringBuilder(); var ci = System.Globalization.CultureInfo.InvariantCulture;
foreach (var r in UnityEngine.Object.FindObjectsByType<UnityEngine.MeshFilter>(UnityEngine.FindObjectsInactive.Include, UnityEngine.FindObjectsSortMode.None))
{
    var rr = r.GetComponent<UnityEngine.Renderer>(); if (rr == null || r.sharedMesh == null) continue;
    var b = rr.bounds; if (b.min.z > -105f || b.max.y < 15f) continue;
    var m = r.sharedMesh; int noMorro = 0; var vs = m.vertices;
    for (int i = 0; i < vs.Length; i++) { var w = r.transform.TransformPoint(vs[i]); if (w.z < -105f && w.y > 3f) noMorro++; }
    if (noMorro == 0) continue;
    sb.Append(r.transform.root.name + "/" + r.name + " verts=" + vs.Length + " noMorro=" + noMorro + " mat=" + (rr.sharedMaterial ? rr.sharedMaterial.name : "-") + " col=" + (r.GetComponent<UnityEngine.Collider>() != null) + " ; ");
}
return sb.ToString();
