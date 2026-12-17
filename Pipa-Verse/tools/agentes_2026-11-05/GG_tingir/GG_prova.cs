// 05/11/2026 agente GG (tingir-sem-cpu): prova de qualidade do compressor por job (TingirDxt) contra o Texture2D.Compress da Unity,
// FORA do Play, com o código REAL do TingirRoupas (por reflexão). Para algumas texturas de roupa do projeto: lê os pixels, roda o
// Calcular (tingimento + trama) e faz a textura final (a) pelo caminho antigo da Unity (RGBA32/RGB24 → Apply(mips) → Compress) e
// (b) pelo CriarSemTravar novo (jobs Burst). Compara decodificado bloco a bloco em todos os níveis e grava prints lado a lado.
using UnityEngine; using UnityEditor; using System.Reflection; using System.Text; using System.Collections; using System.Collections.Generic;
public static class Script {
  const string EVID = "D:/Pipa Verse/Pipa-Verse/production/qa/evidence/tingir-job-2026-11-05/";
  static System.Type tT; static BindingFlags bf = BindingFlags.NonPublic | BindingFlags.Static;
  public static string Run() {
    if (Application.isPlaying) return "rodar fora do Play";
    System.IO.Directory.CreateDirectory(EVID);
    var sb = new StringBuilder();
    tT = System.Type.GetType("PipaVerse.Avatares.TingirRoupas, Assembly-CSharp");
    var tD = System.Type.GetType("PipaVerse.Avatares.TingirDxt, Assembly-CSharp");
    sb.AppendLine($"TingirDxt.Disponivel = {tD.GetProperty("Disponivel").GetValue(null)}; plataforma {Application.platform}; Burst {Unity.Burst.BurstCompiler.IsEnabled}");
    var mCalc = tT.GetMethod("Calcular", bf); var mCriar = tT.GetMethod("CriarSemTravar", bf);
    var tSaida = tT.GetNestedType("Saida", BindingFlags.NonPublic);
    var fSemOrc = tT.GetField("provaSemOrcamento", bf); var fLeg = tT.GetField("provaLegivel", bf); var fAnt = tT.GetField("provaCaminhoAntigo", bf);
    var guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/PipaVerse/TexturasGlb" });
    var casos = new List<(string tecido, bool pintar, Color cor, bool brancos)> {
      ("malha", true, new Color(0.8f, 0.15f, 0.12f), false), ("jeans", false, Color.white, false), ("xadrez", true, new Color(0.2f, 0.3f, 0.6f), true),
      ("trico", true, new Color(0.9f, 0.8f, 0.3f), false), ("moletom", true, new Color(0.1f, 0.5f, 0.3f), false), ("couro", false, Color.white, false) };
    double somaDif = 0, somaN = 0, maxMedia = 0, somaErrU = 0, somaErrJ = 0, msJob = 0, msUnity = 0; int maxAbs = 0, nCasos = 0, k = 0;
    fSemOrc.SetValue(null, true); fLeg.SetValue(null, true); fAnt.SetValue(null, false);
    try {
    foreach (var g in guids) {
      var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(g));
      if (tex == null || tex.width < 512) continue;
      var caso = casos[k % casos.Count];
      var alb = Ler(tex, false); var nrm = Ler(tex, true);
      var args = new object[] { alb, nrm, caso.pintar, caso.cor, caso.brancos, null, caso.tecido, 1.4f / 1024f, null, null, false };
      mCalc.Invoke(null, args);
      var saiA = (Color32[])args[8]; var saiN = (Color32[])args[9];
      // fosco (pele/cabelo): alfa = lisura reduzida, DXT5 com alfa
      var fosco = (Color32[])alb.Clone(); for (int i = 0; i < fosco.Length; i++) fosco[i].a = (byte)(((i * 37) % 251) * 0.45f + 40);
      var lista = new List<(Color32[] px, bool linear, bool semAlfa, string rot)> { (saiA, false, true, "cor_DXT1"), (saiA, false, false, "cor_DXT5"), (fosco, true, false, "fosco_DXT5") };
      if (saiN != null) lista.Add((saiN, true, true, "normal_DXT1"));
      foreach (var (px, linear, semAlfa, rot) in lista) {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var u = new Texture2D(1024, 1024, semAlfa ? TextureFormat.RGB24 : TextureFormat.RGBA32, true, linear);
        u.SetPixels32(px); u.Apply(true, false);
        var mipsU = new List<Color32[]>(); for (int m = 0; m < u.mipmapCount; m++) mipsU.Add(u.GetPixels32(m));   // referência sem compressão
        u.Compress(false); u.Apply(false, false);
        msUnity += sw.Elapsed.TotalMilliseconds;
        sw.Restart();
        var saida = System.Activator.CreateInstance(tSaida, true);
        var e = (IEnumerator)mCriar.Invoke(null, new object[] { (Color32[])px.Clone(), 1024, 1024, linear, "prova", true, saida, semAlfa });
        while (e.MoveNext()) { }
        msJob += sw.Elapsed.TotalMilliseconds;
        var j = (Texture2D)tSaida.GetField("tex").GetValue(saida);
        if (j == null) { sb.AppendLine($"{tex.name} {rot}: job = null"); Object.DestroyImmediate(u); continue; }
        var linha = new StringBuilder($"{tex.name} [{caso.tecido}{(caso.pintar ? " tingido" : "")}] {rot}: Unity {u.format}/{u.mipmapCount} job {j.format}/{j.mipmapCount}");
        double dTot = 0, nTot = 0; int dMax = 0; double dA = 0;
        for (int m = 0; m < u.mipmapCount && m < j.mipmapCount; m++) {
          var a = u.GetPixels32(m); var b = j.GetPixels32(m); var s = mipsU[m];
          double d = 0, eu = 0, ej = 0, da = 0; int mx = 0, acima8 = 0;
          int nn = Mathf.Min(a.Length, Mathf.Min(b.Length, s.Length)); if (nn != a.Length || nn != b.Length) linha.Append($" [nível {m}: {a.Length}/{b.Length}/{s.Length} px]"); for (int i = 0; i < nn; i++) {
            int dr = Mathf.Abs(a[i].r - b[i].r), dg = Mathf.Abs(a[i].g - b[i].g), db = Mathf.Abs(a[i].b - b[i].b);
            d += dr + dg + db; mx = Mathf.Max(mx, Mathf.Max(dr, Mathf.Max(dg, db))); if (dr > 8 || dg > 8 || db > 8) acima8++;
            eu += Mathf.Abs(a[i].r - s[i].r) + Mathf.Abs(a[i].g - s[i].g) + Mathf.Abs(a[i].b - s[i].b);
            ej += Mathf.Abs(b[i].r - s[i].r) + Mathf.Abs(b[i].g - s[i].g) + Mathf.Abs(b[i].b - s[i].b);
            da += Mathf.Abs(a[i].a - b[i].a);
          }
          if (m == 0) {
            linha.Append($" | nível0: job×Unity médio {d / (3.0 * a.Length):F2}/255 máx {mx} px>8: {100.0 * acima8 / a.Length:F2}% | erro vs fonte: Unity {eu / (3.0 * a.Length):F2} job {ej / (3.0 * a.Length):F2}{(semAlfa ? "" : $" | alfa job×Unity {da / a.Length:F2}")}");
            somaErrU += eu / (3.0 * a.Length); somaErrJ += ej / (3.0 * a.Length);
          }
          dTot += d; nTot += 3.0 * a.Length; dMax = Mathf.Max(dMax, mx); dA += da;
        }
        linha.Append($" | todos os níveis: médio {dTot / nTot:F2} máx {dMax}");
        sb.AppendLine(linha.ToString());
        somaDif += dTot; somaN += nTot; maxAbs = Mathf.Max(maxAbs, dMax); maxMedia = System.Math.Max(maxMedia, dTot / nTot); nCasos++;
        if (k < 3 && rot != "cor_DXT5") Print(px, u, j, EVID + $"prova_{k}_{caso.tecido}_{rot}.png");
        Object.DestroyImmediate(u); Object.DestroyImmediate(j);
      }
      if (++k >= 6) break;
    }
    } finally { fSemOrc.SetValue(null, false); fLeg.SetValue(null, false); }
    sb.Insert(0, $"RESUMO: {nCasos} texturas, erro médio RGB job×Unity (todos os níveis) {somaDif / somaN:F3}/255, pior textura {maxMedia:F3}/255, maior diferença num canal {maxAbs}/255; " +
                 $"erro vs fonte (nível 0, média) Unity {somaErrU / nCasos:F3} job {somaErrJ / nCasos:F3}; tempo (editor, fora do Play) Unity {msUnity / nCasos:F1} ms/textura na thread principal, job {msJob / nCasos:F1} ms/textura de relógio\n");
    System.IO.File.WriteAllText(EVID + "prova_qualidade.txt", sb.ToString());
    return sb.ToString();
  }
  static Color32[] Ler(Texture src, bool dados) {
    bool srgb = !dados || (src is Texture2D t2 && t2.isDataSRGB);
    var rt = RenderTexture.GetTemporary(1024, 1024, 0, RenderTextureFormat.ARGB32, srgb ? RenderTextureReadWrite.sRGB : RenderTextureReadWrite.Linear);
    var antes = RenderTexture.active; Graphics.Blit(src, rt); RenderTexture.active = rt;
    var tmp = new Texture2D(1024, 1024, TextureFormat.RGBA32, false, !srgb);
    tmp.ReadPixels(new Rect(0, 0, 1024, 1024), 0, 0, false);
    RenderTexture.active = antes; RenderTexture.ReleaseTemporary(rt);
    var px = tmp.GetPixels32(); Object.DestroyImmediate(tmp); return px;
  }
  // recorte 256x256 do nível 0 ampliado 2x: fonte | Unity Compress | job | |job-Unity| x16 (preto = igual)
  static void Print(Color32[] src, Texture2D u, Texture2D j, string arq) {
    const int R = 256, Z = 2, X0 = 384, Y0 = 384;
    var pu = u.GetPixels32(0); var pj = j.GetPixels32(0);
    int W = R * Z;
    var o = new Texture2D(W * 4 + 12, W, TextureFormat.RGBA32, false);
    var po = new Color32[(W * 4 + 12) * W];
    for (int i = 0; i < po.Length; i++) po[i] = new Color32(255, 255, 255, 255);
    for (int y = 0; y < W; y++) for (int x = 0; x < W; x++) {
      int i = (Y0 + y / Z) * 1024 + X0 + x / Z;
      var S = src[i]; var A = pu[i]; var B = pj[i]; S.a = A.a = B.a = 255;
      int row = y * (W * 4 + 12);
      po[row + x] = S; po[row + W + 4 + x] = A; po[row + 2 * (W + 4) + x] = B;
      po[row + 3 * (W + 4) + x] = new Color32((byte)Mathf.Min(255, 16 * Mathf.Abs(A.r - B.r)), (byte)Mathf.Min(255, 16 * Mathf.Abs(A.g - B.g)), (byte)Mathf.Min(255, 16 * Mathf.Abs(A.b - B.b)), 255);
    }
    o.SetPixels32(po); o.Apply();
    System.IO.File.WriteAllBytes(arq, o.EncodeToPNG());
    Object.DestroyImmediate(o);
  }
}
