using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script {
  static Vector3Int K(Vector3 p) => new Vector3Int(Mathf.RoundToInt(p.x * 1000), Mathf.RoundToInt(p.y * 1000), Mathf.RoundToInt(p.z * 1000));
  static string Conta(Mesh m) { var V = m.vertices; var T = m.triangles; var d = new Dictionary<(Vector3Int, Vector3Int), int>();
    for (int i = 0; i < T.Length; i += 3) for (int e = 0; e < 3; e++) { var a = K(V[T[i + e]]); var b = K(V[T[i + (e + 1) % 3]]); var k = a.x < b.x || (a.x == b.x && (a.y < b.y || (a.y == b.y && a.z < b.z))) ? (a, b) : (b, a); d[k] = d.TryGetValue(k, out var q) ? q + 1 : 1; }
    var ab = d.Where(kv => kv.Value == 1).ToList(); float L = ab.Sum(kv => Vector3.Distance((Vector3)kv.Key.Item1, (Vector3)kv.Key.Item2) / 1000f);
    return $"{m.name}: tris {T.Length / 3}, arestas abertas {ab.Count} ({L:F1} m)"; }
  public static string Run() { var D = "Assets/PipaVerse/Cenario/ReeloCity/Recortes/";
    return Conta(AssetDatabase.LoadAssetAtPath<Mesh>(D + "Rampa_Guarda_corpos_af2.asset")) + " | " + Conta(AssetDatabase.LoadAssetAtPath<Mesh>(D + "Rampa_Guarda_corpos_t15.asset")); } }
