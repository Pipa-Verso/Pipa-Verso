// 19/10/2026 (chuva 2c) — SÓ LEITURA, fora do Play: lista candidatos a marquise/toldo/cobertura de loja na cena aberta
// (nome do objeto ou do pai), com caixa no mundo, rotação Y, colisor e caminho; e, nas fachadas das lojas (PF_Shop_*, PF_loja_*),
// os triângulos virados para cima entre 2 e 4,6 m que ficam na frente da parede (marquise embutida na malha da fachada).
// Grava tools/chuva/marquises_fachadas.txt. Também diz se a cena está suja.
using System.Text; using System.Text.RegularExpressions; using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement;
public static class Script {
  static string Caminho(Transform t) { var s = t.name; while (t.parent != null) { t = t.parent; s = t.name + "/" + s; } return s; }
  public static string Run() {
    var sb = new StringBuilder();
    var cena = EditorSceneManager.GetActiveScene(); sb.AppendLine($"cena={cena.name} suja={cena.isDirty}");
    // fachadas das lojas: faces de cima entre 2 e 4,6 m
    var sb2 = new StringBuilder();
    foreach (var raiz in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
      if (!(raiz.name.StartsWith("PF_Shop_") || raiz.name.StartsWith("PF_loja_"))) continue;
      sb.AppendLine($"LOJA|{Caminho(raiz)}|pos={raiz.position}|rotY={raiz.eulerAngles.y:0}");
      foreach (var mf in raiz.GetComponentsInChildren<MeshFilter>(true)) {
        var m = mf.sharedMesh; if (m == null) continue;
        if (!(mf.name.Contains("Facade") || mf.name.Contains("Calcada") || mf.name.Contains("Retorno"))) continue;
        Vector3[] v; int[] tri;
        using (var dados = Mesh.AcquireReadOnlyMeshData(m)) {
          var d = dados[0]; var va = new Unity.Collections.NativeArray<Vector3>(d.vertexCount, Unity.Collections.Allocator.Temp); d.GetVertices(va); v = va.ToArray(); va.Dispose();
          var lt = new System.Collections.Generic.List<int>(); for (int s2 = 0; s2 < d.subMeshCount; s2++) { var ia = new Unity.Collections.NativeArray<int>(d.GetSubMesh(s2).indexCount, Unity.Collections.Allocator.Temp); d.GetIndices(ia, s2); lt.AddRange(ia); ia.Dispose(); } tri = lt.ToArray(); }
        var M = mf.transform.localToWorldMatrix; var L = raiz.worldToLocalMatrix;
        var hist = new System.Collections.Generic.SortedDictionary<int, float>();
        Bounds bb = default; bool tem = false; float area = 0;
        for (int i = 0; i < tri.Length; i += 3) {
          var a = M.MultiplyPoint3x4(v[tri[i]]); var b2 = M.MultiplyPoint3x4(v[tri[i + 1]]); var c = M.MultiplyPoint3x4(v[tri[i + 2]]);
          var nrm = Vector3.Cross(b2 - a, c - a); float ar = nrm.magnitude * 0.5f; if (ar < 1e-4f) continue; nrm /= (2f * ar);
          float y = (a.y + b2.y + c.y) / 3f;
          if (nrm.y < 0.9f || y < 1.9f || y > 4.6f) continue;
          int hk = Mathf.RoundToInt(y * 10f); hist.TryGetValue(hk, out var hv); hist[hk] = hv + ar;
          var la = L.MultiplyPoint3x4(a); var lb = L.MultiplyPoint3x4(b2); var lc = L.MultiplyPoint3x4(c);
          sb2.AppendLine($"    tri local y={(la.y+lb.y+lc.y)/3f:0.00} x={Mathf.Min(la.x,Mathf.Min(lb.x,lc.x)):0.00}..{Mathf.Max(la.x,Mathf.Max(lb.x,lc.x)):0.00} z={Mathf.Min(la.z,Mathf.Min(lb.z,lc.z)):0.00}..{Mathf.Max(la.z,Mathf.Max(lb.z,lc.z)):0.00} area={ar:0.00}");
          if (!tem) { bb = new Bounds(a, Vector3.zero); tem = true; } bb.Encapsulate(a); bb.Encapsulate(b2); bb.Encapsulate(c); area += ar;
        }
        var sb2h = new StringBuilder(); foreach (var kv in hist) sb2h.Append($"{kv.Key/10f:0.0}m:{kv.Value:0.0} ");
        sb.AppendLine($"  hist {sb2h}");
        sb.AppendLine($"  malha {mf.name} verts={v.Length} faces_cima_2a4,6m: {(tem ? $"c={bb.center.x:0.00};{bb.center.y:0.00};{bb.center.z:0.00} t={bb.size.x:0.00};{bb.size.y:0.00};{bb.size.z:0.00} area={area:0.0}" : "nenhuma")}");
      }
      sb.Append(sb2.ToString()); sb2.Clear();
    }
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/chuva/marquises_fachadas.txt", sb.ToString());
    return $"ok; cena suja={cena.isDirty}";
  }
}
