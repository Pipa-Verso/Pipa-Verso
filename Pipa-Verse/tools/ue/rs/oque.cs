using UnityEngine; using System.Linq;
public static class Script { public static string Run() { var s = "";
  foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None).Where(m => m.name.StartsWith("Rua_saida") || m.name == "Faixas_pedestres" && m.transform.parent.name == "Bairro_Parque")) {
    var m = mf.sharedMesh; var V = m.vertices; var T = m.triangles; var M = mf.transform.localToWorldMatrix; float a = 0;
    for (int k = 0; k < T.Length; k += 3) { var p0 = M.MultiplyPoint3x4(V[T[k]]); var p1 = M.MultiplyPoint3x4(V[T[k + 1]]); var p2 = M.MultiplyPoint3x4(V[T[k + 2]]); a += Vector3.Cross(p1 - p0, p2 - p0).magnitude / 2; }
    var b = mf.GetComponent<Renderer>().bounds; s += $"{mf.name} área {a:F1} m² caixa {b.size.x:F0}x{b.size.z:F0} malha {m.name}; "; }
  return s; } }
