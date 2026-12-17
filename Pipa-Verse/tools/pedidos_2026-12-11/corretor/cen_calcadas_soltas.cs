// Pedido 11/12 itens 12/13/16 (continuação): na borda do Parque a calçada da cidade (MalhaViaria/Calcadas, Calcadas_t18) perdeu o PISO
// no recorte do parque mas ficou com as faces de meio-fio (Meio_fio.002) em pé, sem piso: ex. x 621,5 e 625 em z 325 (Rua da Brisa Leve,
// junto da cerca): uma vala de 1 m sem topo entre duas guias, e guias duplicadas no mesmo plano das guias novas das calçadas do parque.
// Correção: dentro da área do Parque (x 560..1000, z 150..520) apaga as faces de meio-fio da cidade cujo topo NÃO encosta em piso da
// própria malha da cidade (face solta). O resto da cidade fica igual. Visual = colisor. ARG = ANALISAR | APLICAR
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic; using System.Text;
public static class Script {
  public static string Run() { bool ap = "@ARG@" == "APLICAR"; var sb = new StringBuilder();
    var g = GameObject.Find("ReeloCityBairros/MalhaViaria/Calcadas"); var mf = g.GetComponent<MeshFilter>(); var m = mf.sharedMesh; var W = g.transform.localToWorldMatrix; var v = m.vertices; var mats = g.GetComponent<Renderer>().sharedMaterials;
    int sm = System.Array.FindIndex(mats, x => x && x.name.StartsWith("Meio_fio")); if (sm < 0) return "sem submalha de meio-fio";
    // segmentos de borda/arestas do piso (todas as submalhas de piso), hash 4 m
    var segs = new Dictionary<(int, int), List<(Vector2, Vector2, float)>>();
    for (int s = 0; s < m.subMeshCount; s++) { if (s == sm) continue; var t = m.GetTriangles(s);
      for (int i = 0; i < t.Length; i += 3) { var ps = new[] { W.MultiplyPoint3x4(v[t[i]]), W.MultiplyPoint3x4(v[t[i + 1]]), W.MultiplyPoint3x4(v[t[i + 2]]) }; var c = (ps[0] + ps[1] + ps[2]) / 3f; if (c.x < 550 || c.x > 1010 || c.z < 140 || c.z > 530) continue;
        for (int e = 0; e < 3; e++) { var P = new Vector2(ps[e].x, ps[e].z); var Q = new Vector2(ps[(e + 1) % 3].x, ps[(e + 1) % 3].z); float y = Mathf.Max(ps[e].y, ps[(e + 1) % 3].y); var mn = Vector2.Min(P, Q); var mx = Vector2.Max(P, Q);
          for (int cx = Mathf.FloorToInt(mn.x / 4); cx <= Mathf.FloorToInt(mx.x / 4); cx++) for (int cz = Mathf.FloorToInt(mn.y / 4); cz <= Mathf.FloorToInt(mx.y / 4); cz++) { if (!segs.TryGetValue((cx, cz), out var l)) segs[(cx, cz)] = l = new List<(Vector2, Vector2, float)>(); l.Add((P, Q, y)); } } } }
    bool Encosta(Vector2 q, float ytopo) { if (!segs.TryGetValue((Mathf.FloorToInt(q.x / 4), Mathf.FloorToInt(q.y / 4)), out var l)) return false; foreach (var (P, Q, y) in l) { var d = Q - P; if (d.sqrMagnitude < 1e-8f) continue; float t = Mathf.Clamp01(Vector2.Dot(q - P, d) / d.sqrMagnitude); if ((P + d * t - q).sqrMagnitude < 0.0009f && Mathf.Abs(y - ytopo) < 0.05f) return true; } return false; }
    var tm = m.GetTriangles(sm); var fica = new List<int>(); int tir = 0; float area = 0; var onde = new Dictionary<string, float>();
    for (int i = 0; i < tm.Length; i += 3) { var A = W.MultiplyPoint3x4(v[tm[i]]); var B = W.MultiplyPoint3x4(v[tm[i + 1]]); var C = W.MultiplyPoint3x4(v[tm[i + 2]]); var c = (A + B + C) / 3f;
      bool naArea = c.x >= 560 && c.x <= 1000 && c.z >= 150 && c.z <= 520;
      if (naArea) { var ps = new[] { A, B, C }.OrderByDescending(p => p.y).ToArray(); var a2 = new Vector2(ps[0].x, ps[0].z); var b2 = new Vector2(ps[1].x, ps[1].z); bool ok;
        if ((a2 - b2).sqrMagnitude < 1e-6f) { b2 = new Vector2(ps[2].x, ps[2].z); }
        ok = Encosta(Vector2.Lerp(a2, b2, 0.5f), ps[0].y);
        if (!ok) { tir++; float ar = Vector3.Cross(B - A, C - A).magnitude * 0.5f; area += ar; string k = $"{Mathf.Floor(c.x / 50) * 50:F0},{Mathf.Floor(c.z / 50) * 50:F0}"; onde[k] = onde.TryGetValue(k, out float q) ? q + ar : ar; continue; } }
      fica.Add(tm[i]); fica.Add(tm[i + 1]); fica.Add(tm[i + 2]); }
    sb.Append($"meio-fio da cidade na área do parque: {tir} triângulos soltos ({area:F1} m²) de {tm.Length / 3}; por bloco 50 m: " + string.Join(" ", onde.OrderByDescending(x => x.Value).Take(15).Select(x => $"({x.Key}):{x.Value:F1}")));
    if (!ap) return sb.ToString();
    var nm = Object.Instantiate(m); nm.name = m.name + "_parque_2026-12-11"; nm.SetTriangles(fica, sm); nm.RecalculateBounds();
    string arq = "Assets/PipaVerse/Cenario/ReeloCity/Recortes/Calcadas_t18_parque_2026-12-11.asset"; AssetDatabase.DeleteAsset(arq); AssetDatabase.CreateAsset(nm, arq); AssetDatabase.SaveAssets();
    Undo.RecordObject(mf, "calcadas"); mf.sharedMesh = nm; var mc = g.GetComponent<MeshCollider>(); string colAntes = mc && mc.sharedMesh ? mc.sharedMesh.name : "-"; if (mc && mc.sharedMesh == m) { Undo.RecordObject(mc, "calcadas"); mc.sharedMesh = nm; }
    UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
    return sb.Append($" || APLICADO {arq}; colisor antes={colAntes} agora={(mc && mc.sharedMesh ? mc.sharedMesh.name : "-")}").ToString(); } }
