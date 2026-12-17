// 04/11/2026 agente E (picos-restantes): prova de que o tingimento sem travar dá os MESMOS bytes do caminho antigo.
// 1) leitura: ReadPixels+GetPixels32 (antigo) × AsyncGPUReadback (novo), sRGB e dados;
// 2) mipmaps: Apply(true) do Unity × caixa 2x2 calculada na CPU (variantes);
// 3) compressão: Compress(false) da textura inteira × compressão em ladrilhos 256 (+ cauda com mips) remontada por blocos.
// Roda fora do Play (só lê texturas). Grava em medidas/identidade.txt
using UnityEngine; using UnityEditor; using UnityEngine.Rendering; using System.Text; using System.Diagnostics; using System.Collections.Generic;
public static class Script {
  const int L = 1024, T = 256;
  static StringBuilder sb = new StringBuilder();
  public static string Run() {
    sb.Clear();
    var guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/PipaVerse/TexturasGlb" });
    int n = 0;
    foreach (var g in guids) {
      var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(g));
      if (tex == null || tex.width < 512 || tex.height < 512) continue;
      Testar(tex, false); Testar(tex, true);
      if (++n >= 4) break;
    }
    // sintética com alfa variado e ruído (pior caso para o compressor)
    var s = new Texture2D(L, L, TextureFormat.RGBA32, false, false);
    var px = new Color32[L * L]; var r = new System.Random(7);
    for (int i = 0; i < px.Length; i++) px[i] = new Color32((byte)r.Next(256), (byte)((i % L) / 4), (byte)((i / L) / 4), (byte)(i % 7 == 0 ? 0 : r.Next(256)));
    s.SetPixels32(px); s.Apply(false, false); s.name = "sintetica";
    Testar(s, false); Testar(s, true);
    Object.DestroyImmediate(s);
    System.IO.File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-04/picos-restantes/medidas/identidade.txt", sb.ToString());
    return sb.ToString();
  }

  static void Testar(Texture src, bool dados) {
    bool srgb = !dados || (src is Texture2D t2 && t2.isDataSRGB);
    bool linearTex = dados; // Criar(..., normal) usa linear = normal
    var sw = new Stopwatch();
    sw.Restart(); var a = LerAntigo(src, srgb); double tA = sw.Elapsed.TotalMilliseconds;
    sw.Restart(); var b = LerAsync(src, srgb); double tB = sw.Elapsed.TotalMilliseconds;
    int dif = Dif(a, b);
    sb.AppendLine($"== {src.name} ({src.width}x{src.height}) dados={dados} srgb={srgb}");
    sb.AppendLine($"  leitura: antigo {tA:F1} ms, async {tB:F1} ms (com espera), pixels diferentes: {dif}");
    // antigo: Criar
    var old = new Texture2D(L, L, TextureFormat.RGBA32, true, linearTex);
    old.SetPixels32(a); sw.Restart(); old.Apply(true, false); double tMip = sw.Elapsed.TotalMilliseconds;
    int nm = old.mipmapCount;
    var mipsU = new Color32[nm][];
    for (int m = 0; m < nm; m++) mipsU[m] = old.GetPixels32(m);
    // variantes de mip na CPU
    foreach (var v in new[] { 0, 1, 2 }) {
      var mm = Mips(a, L, L, nm, v, srgb && !linearTex);
      int d = 0, dmax = 0; for (int m = 1; m < nm; m++) { int k = Dif(mm[m], mipsU[m], out int mx); d += k; dmax = Mathf.Max(dmax, mx); }
      sb.AppendLine($"  mips variante {v}: pixels diferentes {d} (dif máx {dmax})");
    }
    sw.Restart(); old.Compress(false); double tC = sw.Elapsed.TotalMilliseconds;
    var fmt = old.format;
    var bytesOld = new byte[nm][]; for (int m = 0; m < nm; m++) bytesOld[m] = old.GetPixelData<byte>(m).ToArray();
    sb.AppendLine($"  Apply(true) {tMip:F1} ms, Compress inteiro {tC:F1} ms -> {fmt}, {nm} mips");
    // novo: ladrilhos sobre os mips do Unity
    sw.Restart(); double maxOp = 0; int ops = 0;
    var bytesNew = Ladrilhos(mipsU, L, L, linearTex, fmt, ref maxOp, ref ops);
    double tN = sw.Elapsed.TotalMilliseconds;
    int bd = 0; for (int m = 0; m < nm; m++) bd += DifB(bytesOld[m], bytesNew[m]);
    sb.AppendLine($"  ladrilhos: {ops} operações, total {tN:F1} ms, maior operação {maxOp:F1} ms; bytes diferentes: {bd}");
    // remontagem final
    var fim = new Texture2D(L, L, fmt, nm, linearTex);
    for (int m = 0; m < nm; m++) fim.SetPixelData(bytesNew[m], m);
    sw.Restart(); fim.Apply(false, false); double tUp = sw.Elapsed.TotalMilliseconds;
    int bf = 0; for (int m = 0; m < nm; m++) bf += DifB(bytesOld[m], fim.GetPixelData<byte>(m).ToArray());
    sb.AppendLine($"  textura final ({fim.format}) envio {tUp:F1} ms, bytes diferentes da antiga: {bf}");
    Object.DestroyImmediate(old); Object.DestroyImmediate(fim);
  }

  static Color32[] LerAntigo(Texture src, bool srgb) {
    var rt = RenderTexture.GetTemporary(L, L, 0, RenderTextureFormat.ARGB32, srgb ? RenderTextureReadWrite.sRGB : RenderTextureReadWrite.Linear);
    var antes = RenderTexture.active; Graphics.Blit(src, rt); RenderTexture.active = rt;
    var tmp = new Texture2D(L, L, TextureFormat.RGBA32, false, !srgb);
    tmp.ReadPixels(new Rect(0, 0, L, L), 0, 0, false);
    RenderTexture.active = antes; RenderTexture.ReleaseTemporary(rt);
    var px = tmp.GetPixels32(); Object.DestroyImmediate(tmp); return px;
  }
  static Color32[] LerAsync(Texture src, bool srgb) {
    var rt = RenderTexture.GetTemporary(L, L, 0, RenderTextureFormat.ARGB32, srgb ? RenderTextureReadWrite.sRGB : RenderTextureReadWrite.Linear);
    var antes = RenderTexture.active; Graphics.Blit(src, rt); RenderTexture.active = antes;
    var req = AsyncGPUReadback.Request(rt, 0, TextureFormat.RGBA32);
    req.WaitForCompletion();
    Color32[] px = req.hasError ? null : req.GetData<Color32>().ToArray();
    RenderTexture.ReleaseTemporary(rt); return px;
  }

  // v0: (a+b+c+d+2)>>2 por canal; v1: (a+b+c+d)>>2; v2: média em linear (sRGB) com arredondamento
  static Color32[][] Mips(Color32[] p0, int w, int h, int n, int v, bool srgb) {
    var r = new Color32[n][]; r[0] = p0;
    for (int m = 1; m < n; m++) {
      int pw = Mathf.Max(1, w >> (m - 1)), ph = Mathf.Max(1, h >> (m - 1)), cw = Mathf.Max(1, pw >> 1), ch = Mathf.Max(1, ph >> 1);
      var p = r[m - 1]; var c = new Color32[cw * ch];
      for (int y = 0; y < ch; y++) for (int x = 0; x < cw; x++) {
        int x0 = Mathf.Min(2 * x, pw - 1), x1 = Mathf.Min(2 * x + 1, pw - 1), y0 = Mathf.Min(2 * y, ph - 1), y1 = Mathf.Min(2 * y + 1, ph - 1);
        var A = p[y0 * pw + x0]; var B = p[y0 * pw + x1]; var C = p[y1 * pw + x0]; var D = p[y1 * pw + x1];
        if (v == 2 && srgb) c[y * cw + x] = new Color32(S(A.r, B.r, C.r, D.r), S(A.g, B.g, C.g, D.g), S(A.b, B.b, C.b, D.b), (byte)((A.a + B.a + C.a + D.a + 2) >> 2));
        else { int k = v == 1 ? 0 : 2; c[y * cw + x] = new Color32((byte)((A.r + B.r + C.r + D.r + k) >> 2), (byte)((A.g + B.g + C.g + D.g + k) >> 2), (byte)((A.b + B.b + C.b + D.b + k) >> 2), (byte)((A.a + B.a + C.a + D.a + k) >> 2)); }
      }
      r[m] = c;
    }
    return r;
  }
  static byte S(byte a, byte b, byte c, byte d) { float l = (Mathf.GammaToLinearSpace(a / 255f) + Mathf.GammaToLinearSpace(b / 255f) + Mathf.GammaToLinearSpace(c / 255f) + Mathf.GammaToLinearSpace(d / 255f)) * 0.25f; return (byte)Mathf.Clamp(Mathf.RoundToInt(Mathf.LinearToGammaSpace(l) * 255f), 0, 255); }

  static byte[][] Ladrilhos(Color32[][] mips, int w, int h, bool linear, TextureFormat fmt, ref double maxOp, ref int ops) {
    int n = mips.Length; var saida = new byte[n][]; var sw = new Stopwatch();
    int bb = fmt == TextureFormat.DXT1 ? 8 : 16;
    var lad = new Texture2D(T, T, TextureFormat.RGBA32, false, linear);
    var tile = new Color32[T * T];
    int m = 0;
    for (; m < n; m++) {
      int lw = Mathf.Max(1, w >> m), lh = Mathf.Max(1, h >> m);
      if (lw < T || lh < T || lw % T != 0 || lh % T != 0) break;
      int bpr = lw / 4; saida[m] = new byte[(lw / 4) * (lh / 4) * bb];
      for (int ty = 0; ty < lh / T; ty++) for (int tx = 0; tx < lw / T; tx++) {
        sw.Restart();
        var src = mips[m];
        for (int y = 0; y < T; y++) System.Array.Copy(src, (ty * T + y) * lw + tx * T, tile, y * T, T);
        lad.Reinitialize(T, T, TextureFormat.RGBA32, false);
        lad.SetPixelData(tile, 0); lad.Compress(false);
        var blocos = lad.GetPixelData<byte>(0);
        int tb = T / 4;
        for (int by = 0; by < tb; by++) {
          int dst = ((ty * tb + by) * bpr + tx * tb) * bb;
          Unity.Collections.NativeArray<byte>.Copy(blocos, by * tb * bb, saida[m], dst, tb * bb);
        }
        double e = sw.Elapsed.TotalMilliseconds; maxOp = System.Math.Max(maxOp, e); ops++;
      }
    }
    if (m < n) {
      sw.Restart();
      int lw = Mathf.Max(1, w >> m), lh = Mathf.Max(1, h >> m);
      var cauda = new Texture2D(lw, lh, TextureFormat.RGBA32, n - m, linear);
      for (int k = 0; k < n - m; k++) cauda.SetPixelData(mips[m + k], k);
      cauda.Compress(false);
      for (int k = 0; k < n - m; k++) saida[m + k] = cauda.GetPixelData<byte>(k).ToArray();
      Object.DestroyImmediate(cauda);
      double e = sw.Elapsed.TotalMilliseconds; maxOp = System.Math.Max(maxOp, e); ops++;
    }
    Object.DestroyImmediate(lad);
    return saida;
  }

  static int Dif(Color32[] a, Color32[] b) => Dif(a, b, out _);
  static int Dif(Color32[] a, Color32[] b, out int mx) {
    mx = 0; if (a == null || b == null) return -1; if (a.Length != b.Length) return -2; int d = 0;
    for (int i = 0; i < a.Length; i++) { var p = a[i]; var q = b[i]; int k = Mathf.Max(Mathf.Max(Mathf.Abs(p.r - q.r), Mathf.Abs(p.g - q.g)), Mathf.Max(Mathf.Abs(p.b - q.b), Mathf.Abs(p.a - q.a))); if (k > 0) { d++; mx = Mathf.Max(mx, k); } }
    return d;
  }
  static int DifB(byte[] a, byte[] b) { if (a == null || b == null) return -1; if (a.Length != b.Length) return -2; int d = 0; for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) d++; return d; }
}
