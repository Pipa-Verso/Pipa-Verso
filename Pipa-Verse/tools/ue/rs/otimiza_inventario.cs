// 20/10/2026: inventário da memória de vídeo da cena aberta (fora do Play, só leitura). Junta toda textura usada pelos materiais
// dos renderers da cena (ligados e desligados) e de Resources, com o tamanho NA GPU (formato × resolução × mips), agrupado por
// pasta. Grava tools/otimiza/inventario.tsv (uma textura por linha) e devolve o resumo.
using System.Collections.Generic; using System.IO; using System.Linq; using UnityEditor; using UnityEngine;
public static class Script {
  static long Bytes(Texture t) {
    if (t is Texture2D t2) {
      long b = 0; int w = t2.width, h = t2.height;
      float bpp = BitsPorPixel(t2.format);
      for (int m = 0; m < t2.mipmapCount; m++) { b += (long)(System.Math.Max(1, w >> m) * (long)System.Math.Max(1, h >> m) * bpp / 8f); }
      return b; }
    return UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(t);
  }
  static float BitsPorPixel(TextureFormat f) {
    switch (f) {
      case TextureFormat.DXT1: case TextureFormat.BC4: case TextureFormat.DXT1Crunched: return 4;
      case TextureFormat.DXT5: case TextureFormat.BC5: case TextureFormat.BC7: case TextureFormat.BC6H: case TextureFormat.DXT5Crunched: return 8;
      case TextureFormat.RGBA32: case TextureFormat.ARGB32: case TextureFormat.BGRA32: return 32;
      case TextureFormat.RGB24: return 32;   // a GPU guarda RGB24 como 32 bits
      case TextureFormat.RGBAHalf: return 64; case TextureFormat.RGBAFloat: return 128;
      case TextureFormat.R8: case TextureFormat.Alpha8: return 8; case TextureFormat.R16: case TextureFormat.RG16: return 16;
      default: return 32; }
  }
  public static string Run() {
    var usos = new Dictionary<Texture, HashSet<string>>();
    var renders = Resources.FindObjectsOfTypeAll<Renderer>().Where(r => r.gameObject.scene.IsValid()).ToList();
    foreach (var r in renders)
      foreach (var m in r.sharedMaterials) {
        if (m == null) continue;
        foreach (var n in m.GetTexturePropertyNames()) { var t = m.GetTexture(n); if (t == null) continue;
          if (!usos.TryGetValue(t, out var s)) usos[t] = s = new HashSet<string>(); if (s.Count < 3) s.Add(r.transform.root.name); } }
    var linhas = new List<(string pasta, string caminho, string nome, int w, int h, string fmt, long b, string onde)>();
    foreach (var kv in usos) {
      var t = kv.Key; var p = AssetDatabase.GetAssetPath(t); if (string.IsNullOrEmpty(p)) p = "(gerada em código/cena)";
      var pasta = p.Contains("/") ? string.Join("/", p.Split('/').Take(System.Math.Min(5, p.Split('/').Length - 1))) : p;
      linhas.Add((pasta, p, t.name, t.width, t.height, t is Texture2D t2 ? t2.format.ToString() : t.GetType().Name, Bytes(t), string.Join(",", kv.Value))); }
    Directory.CreateDirectory("D:/Pipa Verse/Pipa-Verse/tools/otimiza");
    File.WriteAllLines("D:/Pipa Verse/Pipa-Verse/tools/otimiza/inventario.tsv",
      new[] { "MB\tlargura\taltura\tformato\tpasta\tcaminho\ttextura\tobjetos" }.Concat(linhas.OrderByDescending(l => l.b).Select(l => $"{l.b / 1048576f:F1}\t{l.w}\t{l.h}\t{l.fmt}\t{l.pasta}\t{l.caminho}\t{l.nome}\t{l.onde}")));
    long tot = linhas.Sum(l => l.b);
    var porPasta = linhas.GroupBy(l => l.pasta).Select(g => (g.Key, g.Sum(x => x.b), g.Count())).OrderByDescending(x => x.Item2).Take(18);
    var porFmt = linhas.GroupBy(l => l.fmt).Select(g => $"{g.Key}:{g.Sum(x => x.b) / 1048576}MB/{g.Count()}").Take(8);
    long malhas = 0; var vistas = new HashSet<Mesh>();
    foreach (var mf in Resources.FindObjectsOfTypeAll<MeshFilter>()) if (mf.gameObject.scene.IsValid() && mf.sharedMesh != null && vistas.Add(mf.sharedMesh)) malhas += UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(mf.sharedMesh);
    foreach (var sk in Resources.FindObjectsOfTypeAll<SkinnedMeshRenderer>()) if (sk.gameObject.scene.IsValid() && sk.sharedMesh != null && vistas.Add(sk.sharedMesh)) malhas += UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(sk.sharedMesh);
    return $"texturas {linhas.Count}: {tot / 1048576} MB | malhas {vistas.Count}: {malhas / 1048576} MB | renderers {renders.Count} || " + string.Join(" ; ", porPasta.Select(x => $"{x.Key}={x.Item2 / 1048576}MB/{x.Item3}")) + " || " + string.Join(" ", porFmt);
  }
}
