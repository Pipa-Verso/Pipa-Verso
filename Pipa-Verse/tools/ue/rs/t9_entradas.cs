// T9: só lê — material do meio-fio (cull) e os degraus altos das entradas das casas da Vila (perfil de alturas)
using UnityEngine; using UnityEditor; using System.Text; using System.Linq;
public static class Script {
  public static string Run(){
    var sb = new StringBuilder();
    var cal = GameObject.Find("ReeloCityBairros/MalhaViaria/Calcadas"); var mr = cal.GetComponent<MeshRenderer>();
    foreach (var m in mr.sharedMaterials) sb.AppendLine($"mat {m.name} shader={m.shader.name} cull={(m.HasProperty("_Cull") ? m.GetFloat("_Cull").ToString() : "-")}");
    var mesh = cal.GetComponent<MeshFilter>().sharedMesh; sb.AppendLine("Calcadas mesh " + mesh.name + " path=" + AssetDatabase.GetAssetPath(mesh) + " idx=" + mesh.indexFormat + " v=" + mesh.vertexCount);
    var pe = GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Rua/Objeto_4_Pedras").GetComponent<MeshFilter>().sharedMesh; var v = pe.vertices; var t = pe.triangles;
    int up = 0, dn = 0; for (int i = 0; i < t.Length; i += 3) { var n = Vector3.Cross(v[t[i+1]] - v[t[i]], v[t[i+2]] - v[t[i]]); if (n.y > 0.5f * n.magnitude) up++; if (n.y < -0.5f * n.magnitude) dn++; } sb.AppendLine($"pedras: faces p/ cima {up} p/ baixo {dn}");
    foreach (float x0 in new[]{ -69f, -27f }) {
      for (float x = x0; x <= x0 + 6.5f; x += 0.5f) { sb.Append($"x={x}: ");
        for (float z = 52.5f; z <= 56.01f; z += 0.25f) { if (Physics.Raycast(new Vector3(x, 8, z), Vector3.down, out var h, 12)) sb.Append($"{z:F2}:{h.collider.name.Substring(0, Mathf.Min(14, h.collider.name.Length))}@{h.point.y:F2} "); }
        sb.AppendLine(); }
    }
    return sb.ToString();
  }
}
