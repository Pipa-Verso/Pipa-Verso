var sb = new System.Text.StringBuilder();
var nomes = new[] { "calcada_obj9_12c843_0_0", "calcada_obj4_572480_200_0", "calcada_obj4_572480_0_0", "obj18_1c2241", "obj15_9372b9", "asfalto_obj3_ce25f7_200_0", "asfalto_obj3_ce25f7_0_0", "grama_obj2_85fddd_200_0" };
foreach (var r in UnityEngine.Object.FindObjectsByType<UnityEngine.MeshFilter>(UnityEngine.FindObjectsSortMode.None))
{
    if (System.Array.IndexOf(nomes, r.name) < 0) continue;
    var m = r.sharedMesh; var mr = r.GetComponent<UnityEngine.MeshRenderer>();
    var V = m.vertices; float ymin = 1e9f, ymax = -1e9f; foreach (var v in V) { var w = r.transform.TransformPoint(v); ymin = System.Math.Min(ymin, w.y); ymax = System.Math.Max(ymax, w.y); }
    sb.AppendLine($"{r.name} | mesh='{m.name}' leg={m.isReadable} vc={m.vertexCount} V.len={V.Length} sub={m.subMeshCount} tris={m.triangles.Length/3} | meshB={m.bounds.center}/{m.bounds.size} | rendB={mr.bounds.center}/{mr.bounds.size} | y[{ymin:F2},{ymax:F2}] | path={UnityEditor.AssetDatabase.GetAssetPath(m)} static={mr.gameObject.isStatic} scale={r.transform.lossyScale}");
}
System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/ue/log_diag_chao.txt", sb.ToString());
return sb.ToString();
