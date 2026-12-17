using UnityEngine; using System.Text; using System.Collections.Generic;
// 19/10/2026: diagnóstico do shape do skate (malha ORIGINAL do pacote, 1 submalha + atlas): peças conectadas (vértices soldados
// pela posição) com nº de triângulos, limites na pose (BakeMesh, espaço do osso da tábua), normal média e a faixa de UV. Só leitura.
public static class Script {
  public static string Run() {
    if (!Application.isPlaying) return "fora do Play";
    var raiz = GameObject.Find("Skates"); var sk = raiz != null && raiz.transform.childCount > 0 ? raiz.transform.GetChild(0) : null;
    SkinnedMeshRenderer smr = null; foreach (var r in sk.GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (r.name.StartsWith("Skating_Board")) smr = r;
    if (smr == null) return "sem shape";
    var orig = smr.sharedMesh; var bake = new Mesh(); smr.BakeMesh(bake);
    var vs = bake.vertices; var uv = orig.uv; var tri = orig.GetTriangles(0);
    var pai = new int[vs.Length]; for (int i = 0; i < pai.Length; i++) pai[i] = i;
    int R(int a) { while (pai[a] != a) { pai[a] = pai[pai[a]]; a = pai[a]; } return a; }
    void U(int a, int b) { a = R(a); b = R(b); if (a != b) pai[a] = b; }
    var pos = new Dictionary<Vector3Int, int>(); var ov = orig.vertices;
    for (int i = 0; i < ov.Length; i++) { var k = Vector3Int.RoundToInt(ov[i] * 10000f); if (pos.TryGetValue(k, out int j)) U(i, j); else pos[k] = i; }
    for (int t = 0; t + 2 < tri.Length; t += 3) { U(tri[t], tri[t + 1]); U(tri[t], tri[t + 2]); }
    var grupos = new Dictionary<int, List<int>>();
    for (int t = 0; t + 2 < tri.Length; t += 3) { int c = R(tri[t]); if (!grupos.TryGetValue(c, out var l)) grupos[c] = l = new List<int>(); l.Add(t); }
    var sb = new StringBuilder($"{orig.name}: {tri.Length / 3} tri, {grupos.Count} peças; up do skate {sk.up}\n");
    foreach (var kv in grupos) {
      Bounds b = default; bool f = true; Vector3 n = Vector3.zero; Vector2 u0 = Vector2.one * 9, u1 = -Vector2.one * 9; int cima = 0, baixo = 0;
      foreach (int t in kv.Value) {
        for (int k = 0; k < 3; k++) { var p = smr.transform.TransformPoint(vs[tri[t + k]]); if (f) { b = new Bounds(p, Vector3.zero); f = false; } else b.Encapsulate(p); var q = uv[tri[t + k]]; u0 = Vector2.Min(u0, q); u1 = Vector2.Max(u1, q); }
        var nn = smr.transform.TransformDirection(Vector3.Cross(vs[tri[t + 1]] - vs[tri[t]], vs[tri[t + 2]] - vs[tri[t]]).normalized);
        n += nn; float d = Vector3.Dot(nn, sk.up); if (d > 0.7f) cima++; else if (d < -0.7f) baixo++;
      }
      sb.AppendLine($"  peça {kv.Value.Count} tri | centro {b.center - sk.position} tam {b.size} | normal {n.normalized} | faces p/ cima {cima} p/ baixo {baixo} | uv {u0}..{u1}");
    }
    return sb.ToString().Replace("\"", "'");
  }
}
