using UnityEngine; using UnityEditor; using System.Text; using System.Linq;
public static class Script { public static string Run() {
    var sb = new StringBuilder();
    foreach (var t in Resources.FindObjectsOfTypeAll<Transform>().Where(t => t.gameObject.scene.IsValid() && t.name.StartsWith("Casa_G122_Paredes"))) {
        var mf = t.GetComponent<MeshFilter>(); var m = mf.sharedMesh; var mc = t.GetComponent<MeshCollider>();
        int frente = 0; var v = m.vertices; var tr = m.triangles; var M = t.localToWorldMatrix;
        for (int i = 0; i < tr.Length; i += 3) { Vector3 a = M.MultiplyPoint3x4(v[tr[i]]), b = M.MultiplyPoint3x4(v[tr[i+1]]), c = M.MultiplyPoint3x4(v[tr[i+2]]); var cc = (a+b+c)/3; var n = Vector3.Cross(b-a,c-a).normalized; if (Mathf.Abs(cc.z-55f)<0.03f && n.z>0.9f) frente++; }
        sb.AppendLine($"{t.name} ativo={t.gameObject.activeInHierarchy} mesh={m.name} tri={tr.Length/3} frente={frente} asset={AssetDatabase.GetAssetPath(m)} collider={(mc ? mc.sharedMesh?.name : "-")}");
    }
    return sb.ToString();
} }
