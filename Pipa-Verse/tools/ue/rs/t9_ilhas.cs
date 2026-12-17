// T9: só lê — ilhas (pedras) da malha original Objeto_4_Pedras perto da mecânica
using UnityEngine; using UnityEditor; using System.Text; using System.Linq; using System.Collections.Generic;
public static class Script {
  static int[] par; static int Raiz(int a) { while (par[a] != a) a = par[a] = par[par[a]]; return a; } static void Une(int a, int b) { a = Raiz(a); b = Raiz(b); if (a != b) par[a] = b; }
  public static string Run(){
    var sb = new StringBuilder();
    var pt = GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Rua/Objeto_4_Pedras"); var M = pt.transform.localToWorldMatrix;
    Mesh po = AssetDatabase.LoadAllAssetsAtPath("Assets/PipaVerse/Cenario/ReeloCity/Malhas/Vila_Rua.asset").OfType<Mesh>().FirstOrDefault(x => x.name == "Objeto_4_Pedras");
    var v = po.vertices; par = Enumerable.Range(0, v.Length).ToArray();
    var pos = new Dictionary<Vector3Int, int>(); for (int i = 0; i < v.Length; i++) { var k = Vector3Int.RoundToInt(v[i] * 1000f); if (pos.TryGetValue(k, out var j)) Une(i, j); else pos[k] = i; }
    for (int s = 0; s < po.subMeshCount; s++) { var t = po.GetTriangles(s); for (int i = 0; i < t.Length; i += 3) { Une(t[i], t[i + 1]); Une(t[i], t[i + 2]); } }
    var grupos = Enumerable.Range(0, v.Length).GroupBy(Raiz).ToList();
    sb.AppendLine($"original: {v.Length} v, {po.triangles.Length/3} tris, {grupos.Count} ilhas, mesh pos {pt.transform.position}");
    foreach (var g in grupos) { var w = g.Select(i => M.MultiplyPoint3x4(v[i])).ToList(); float x0 = w.Min(p => p.x), x1 = w.Max(p => p.x);
      if (x1 < -14 || x0 > 1) continue; sb.AppendLine($" ilha x {x0:F2}..{x1:F2} z {w.Min(p=>p.z):F2}..{w.Max(p=>p.z):F2} y {w.Min(p=>p.y):F3}..{w.Max(p=>p.y):F3} v{g.Count()}"); }
    return sb.ToString();
  }
}
