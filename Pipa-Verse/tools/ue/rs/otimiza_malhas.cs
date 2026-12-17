// 20/10/2026: inventário das malhas da cena (fora do Play, só leitura): memória por pasta de origem, triângulos, quantas estão com
// Read/Write ligado (cópia na RAM além da placa) e as 15 maiores. Grava tools/otimiza/malhas.tsv.
using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script {
  public static string Run() {
    var usos = new Dictionary<Mesh, int>();
    foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (mf.sharedMesh) { usos.TryGetValue(mf.sharedMesh, out var n); usos[mf.sharedMesh] = n + 1; }
    foreach (var sk in Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) if (sk.sharedMesh) { usos.TryGetValue(sk.sharedMesh, out var n); usos[sk.sharedMesh] = n + 1; }
    var l = usos.Select(kv => { var m = kv.Key; var p = AssetDatabase.GetAssetPath(m); if (string.IsNullOrEmpty(p)) p = "(na cena/gerada)";
      var pasta = p.Contains("/") ? string.Join("/", p.Split('/').Take(System.Math.Min(5, p.Split('/').Length - 1))) : p;
      return (m, p, pasta, mb: UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(m) / 1048576f, tris: (long)m.triangles.LongCount() / 3, rw: m.isReadable, n: kv.Value); }).ToList();
    System.IO.File.WriteAllLines("D:/Pipa Verse/Pipa-Verse/tools/otimiza/malhas.tsv",
      new[] { "MB\ttriangulos\tleitura\tusos\tpasta\tcaminho\tmalha" }.Concat(l.OrderByDescending(x => x.mb).Select(x => $"{x.mb:F2}\t{x.tris}\t{x.rw}\t{x.n}\t{x.pasta}\t{x.p}\t{x.m.name}")));
    var pp = l.GroupBy(x => x.pasta).Select(g => $"{g.Key}={g.Sum(x => x.mb):F0}MB/{g.Count()}m/{g.Sum(x => x.tris * x.n) / 1000}kTri").OrderByDescending(s => float.Parse(s.Split('=')[1].Split('M')[0])).Take(14);
    return $"malhas {l.Count}: {l.Sum(x => x.mb):F0} MB, leitura ligada {l.Count(x => x.rw)} ({l.Where(x => x.rw).Sum(x => x.mb):F0} MB), triângulos na cena {l.Sum(x => x.tris * x.n) / 1000000}M || " + string.Join(" ; ", pp);
  }
}
