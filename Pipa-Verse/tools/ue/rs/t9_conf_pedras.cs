// T9: só lê — pedras e faces do meio-fio nas pontas das rampas
using UnityEngine; using UnityEditor; using System.Text; using System.Linq; using System.Collections.Generic;
public static class Script {
  public static string Run(){
    var sb = new StringBuilder();
    foreach (float x in new[]{ -11.2f, -10.9f, -10.6f, -10.5f, -6.4f, -6.1f, -5.9f, -5.6f, -1.5f, -1.2f }) {
      var hs = Physics.RaycastAll(new Vector3(x, 3, 57.9f), Vector3.down, 6).OrderBy(h => h.distance).Select(h => h.collider.name + "@" + h.point.y.ToString("F3"));
      sb.AppendLine($"x={x} z=57,9: " + string.Join(" ", hs));
    }
    var pt = GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Rua/Objeto_4_Pedras"); var m = pt.GetComponent<MeshFilter>().sharedMesh; var M = pt.transform.localToWorldMatrix; var v = m.vertices;
    var usados = new HashSet<int>(); for (int s = 0; s < m.subMeshCount; s++) foreach (var i in m.GetTriangles(s)) usados.Add(i);
    var xs = usados.Select(i => M.MultiplyPoint3x4(v[i])).Where(p => p.x > -11.5f && p.x < -0.5f).Select(p => p.x.ToString("F2")).Distinct().OrderBy(s => s);
    sb.AppendLine("pedras mesh " + m.name + " x usados: " + string.Join(" ", xs));
    sb.AppendLine("renderer en=" + pt.GetComponent<MeshRenderer>().enabled + " mesh do renderer=" + pt.GetComponent<MeshFilter>().sharedMesh.GetInstanceID() + " asset=" + AssetDatabase.GetAssetPath(m));
    var cal = GameObject.Find("ReeloCityBairros/MalhaViaria/Calcadas"); var cm = cal.GetComponent<MeshFilter>().sharedMesh; var CM = cal.transform.localToWorldMatrix; var cv = cm.vertices;
    int sMF = System.Array.FindIndex(cal.GetComponent<MeshRenderer>().sharedMaterials, q => q && q.name.StartsWith("Meio_fio")); var t = cm.GetTriangles(sMF);
    for (int i = 0; i < t.Length; i += 3) { Vector3 a = CM.MultiplyPoint3x4(cv[t[i]]), b = CM.MultiplyPoint3x4(cv[t[i+1]]), c = CM.MultiplyPoint3x4(cv[t[i+2]]); var ce = (a+b+c)/3; if (ce.x < -13 || ce.x > 1 || ce.z < 58 || ce.z > 58.4f) continue;
      var n = Vector3.Cross(b-a, c-a).normalized; sb.AppendLine($" meio-fio tri centro {ce.ToString("F2")} n={n.ToString("F2")}"); }
    return sb.ToString();
  }
}
