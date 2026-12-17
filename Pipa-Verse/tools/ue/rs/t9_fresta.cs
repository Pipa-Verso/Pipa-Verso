// T9: só lê — raios verticais finos na faixa da guia em frente à mecânica + faces da Calcadas/Asfalto perto da borda
using UnityEngine; using UnityEditor; using System.Text; using System.Linq; using System.Collections.Generic;
public static class Script {
  public static string Run(){
    var sb = new StringBuilder();
    // 1) raios: por z (0,01 m) num punhado de x, mostra transições de (objeto,y)
    foreach (float x in new[]{ -12.5f, -11.0f, -10.9f, -10.7f, -10.5f, -8.5f, -6.3f, -6.0f, -5.7f, -1.4f, -1.1f, -0.9f, 0.5f }) {
      sb.Append($"x={x}: "); string ult = "";
      for (float z = 57.60f; z <= 59.10f; z += 0.01f) {
        var hs = Physics.RaycastAll(new Vector3(x, 3, z), Vector3.down, 6).OrderBy(h => h.distance).ToArray();
        string s = hs.Length == 0 ? "NADA" : $"{hs[0].collider.name}@{hs[0].point.y:F2}";
        if (s != ult) { sb.Append($"[{z:F2} {s}] "); ult = s; }
      }
      sb.AppendLine();
    }
    // 2) faces renderizadas (não colisor) da Calcadas e Asfalto na faixa x -13..1, z 57.5..58.6
    foreach (var nome in new[]{ "ReeloCityBairros/MalhaViaria/Calcadas", "ReeloCityBairros/MalhaViaria/Asfalto" }) {
      var go = GameObject.Find(nome); var m = go.GetComponent<MeshFilter>().sharedMesh; var M = go.transform.localToWorldMatrix; var v = m.vertices;
      var mats = go.GetComponent<MeshRenderer>().sharedMaterials;
      for (int s = 0; s < m.subMeshCount; s++) { var t = m.GetTriangles(s);
        for (int i = 0; i < t.Length; i += 3) { Vector3 a = M.MultiplyPoint3x4(v[t[i]]), b = M.MultiplyPoint3x4(v[t[i+1]]), c = M.MultiplyPoint3x4(v[t[i+2]]); var ce = (a+b+c)/3;
          if (ce.x < -13 || ce.x > 1 || ce.z < 57.5f || ce.z > 58.6f) continue; var n = Vector3.Cross(b-a, c-a).normalized;
          sb.AppendLine($"  {go.name} sub{s}({mats[s].name}) tri {a.ToString("F2")} {b.ToString("F2")} {c.ToString("F2")} n={n.ToString("F2")}"); } }
      var col = go.GetComponent<MeshCollider>(); sb.AppendLine($"  {go.name} colisor={(col? col.sharedMesh.name : "-")}");
    }
    return sb.ToString();
  }
}
