// 02/12/2026 (lote 02/12, item 10): LEITURA da cabeça do avatar do jogador (Digo_genies2) para a folga punho × rosto da guarda.
// Para cada malha, os vértices presos ao FaceBind/Head (repouso), no referencial do osso Head: caixa e elipsoide que contém 98%.
// Não grava nada.
using UnityEngine; using UnityEditor; using System.Text; using System.Collections.Generic; using System.Linq;
public static class Script {
  public static string Run() {
    var pf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/PipaVerse/Resources/DigoGenies2/Digo_genies2.prefab");
    Transform head = null; foreach (var t in pf.GetComponentsInChildren<Transform>(true)) if (t.name == "Head") { head = t; break; }
    var sb = new StringBuilder(); sb.AppendLine($"play={EditorApplication.isPlaying} head={(head ? head.name : "NULO")} headRot={head.rotation.eulerAngles} lossy={head.lossyScale}");
    var todos = new List<Vector3>();
    foreach (var smr in pf.GetComponentsInChildren<SkinnedMeshRenderer>(true)) {
      var m = smr.sharedMesh; if (m == null) continue;
      Vector3[] v; BoneWeight[] bw; try { v = m.vertices; bw = m.boneWeights; } catch { continue; }
      var bs = smr.bones; var bp = m.bindposes; var lista = new List<Vector3>();
      for (int k = 0; k < v.Length && k < bw.Length; k++) {
        int bi = bw[k].boneIndex0; if (bi < 0 || bi >= bs.Length || bs[bi] == null) continue;
        var n = bs[bi].name; if (n != "FaceBind" && n != "Head" && n != "HeadBind") continue;
        if (bw[k].weight0 < 0.9f) continue;
        // posição de repouso no mundo do prefab = osso(repouso, prefab) * bindpose * vértice
        var w = bs[bi].localToWorldMatrix * bp[bi] * new Vector4(v[k].x, v[k].y, v[k].z, 1f);
        lista.Add(head.InverseTransformPoint(w));
      }
      if (lista.Count == 0) continue;
      var b = new Bounds(lista[0], Vector3.zero); foreach (var p in lista) b.Encapsulate(p);
      sb.AppendLine($"{smr.name}: n={lista.Count} centro={b.center.ToString("F3")} meia={b.extents.ToString("F3")}");
      if (smr.name.ToLower().Contains("hair") || smr.name.ToLower().Contains("cabelo") || smr.name.ToLower().Contains("brow") || smr.name.ToLower().Contains("lash")) continue;
      todos.AddRange(lista);
    }
    if (todos.Count > 0) {
      var b = new Bounds(todos[0], Vector3.zero); foreach (var p in todos) b.Encapsulate(p);
      var c = b.center; var e = b.extents;
      var r = todos.Select(p => { var q = p - c; return new Vector3(q.x / e.x, q.y / e.y, q.z / e.z).magnitude; }).OrderBy(x => x).ToList();
      float p98 = r[(int)(r.Count * 0.98f)], p100 = r[r.Count - 1];
      sb.AppendLine($"ROSTO (sem cabelo): n={todos.Count} centro={c.ToString("F4")} meia={e.ToString("F4")} elipsoide 98%={p98:F3} 100%={p100:F3}");
      // vértices de frente (rosto): raio do elipsoide por setor, para ver bochecha/nariz
    }
    return sb.ToString();
  }
}
