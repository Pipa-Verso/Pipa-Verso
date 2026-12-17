using UnityEditor; using UnityEngine; using System.Linq; using System.Collections.Generic; using System.IO; using System.Text;
using UnityEngine.Experimental.Rendering;
public static class Script {
 static long Tex(string p, TextureImporter ti, int max, out string info) {
   int w, h; ti.GetSourceTextureWidthAndHeight(out w, out h);
   var ps = ti.GetPlatformTextureSettings("Standalone"); int m = ps.overridden ? ps.maxTextureSize : ti.maxTextureSize; if (max > 0) m = Mathf.Min(m, max);
   float s = Mathf.Min(1f, (float)m / Mathf.Max(1, Mathf.Max(w, h))); long W = (long)(w * s), H = (long)(h * s);
   bool compr = ti.textureCompression != TextureImporterCompression.Uncompressed && (!ps.overridden || !ps.format.ToString().StartsWith("RGBA32"));
   float bpp = compr ? (ti.DoesSourceTextureHaveAlpha() || ti.textureType == TextureImporterType.NormalMap ? 8 : 4) : 32;
   long b = (long)(W * H * bpp / 8 * (ti.mipmapEnabled ? 1.333f : 1f));
   info = $"{W}x{H} {(compr ? "C" : "U")} {ti.textureType}"; return b;
 }
 public static string Run() {
   var cenas = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToList();
   var raiz = new List<string>(cenas);
   raiz.AddRange(AssetDatabase.GetAllAssetPaths().Where(p => p.Contains("/Resources/") && !p.Contains("/Editor/") && !Directory.Exists(p)));
   // assets referenciados pelas configurações do projeto (URP, renderizadores, volume, input...): não estão nas cenas
   foreach (var f in Directory.GetFiles("ProjectSettings", "*.asset"))
     foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(File.ReadAllText(f), "guid: ([0-9a-f]{32})")) {
       var ap = AssetDatabase.GUIDToAssetPath(m.Groups[1].Value); if (!string.IsNullOrEmpty(ap) && !Directory.Exists(ap)) raiz.Add(ap); }
   var dep = new HashSet<string>(AssetDatabase.GetDependencies(raiz.ToArray(), true));
   var porTipo = new Dictionary<string, long[]>(); var linhas = new List<(long, string)>(); var aud = new List<(long, string)>();
   long tTex = 0, tTex1k = 0, tTex512 = 0, tAud = 0;
   foreach (var p in dep) {
     if (p.EndsWith(".cs") || p.EndsWith(".dll")) continue;
     long disco = File.Exists(p) ? new FileInfo(p).Length : 0;
     var tipo = AssetDatabase.GetMainAssetTypeAtPath(p); string tn = tipo == null ? "?" : tipo.Name;
     long est = disco;
     var imp = AssetImporter.GetAtPath(p);
     if (imp is TextureImporter ti) { string inf; est = Tex(p, ti, 0, out inf); string i2; tTex += est; tTex1k += Tex(p, ti, 1024, out i2); tTex512 += Tex(p, ti, 512, out i2); linhas.Add((est, $"{est / 1048576f:F1} MB  {inf}  {p}")); tn = "Textura"; }
     else if (imp is AudioImporter ai) { var ss = ai.defaultSampleSettings; var c = AssetDatabase.LoadAssetAtPath<AudioClip>(p); float len = c ? c.length : 0; int ch = c ? c.channels : 1;
        est = ss.loadType == AudioClipLoadType.DecompressOnLoad ? (long)(len * (c ? c.frequency : 44100) * ch * 2) : (long)(len * 16000 * ch * ss.quality);
        tAud += est; aud.Add((est, $"{est / 1048576f:F1} MB {len:F0}s ch{ch} {ss.loadType} {ss.compressionFormat} q{ss.quality:F2} {p}")); tn = "Audio"; }
     if (!porTipo.ContainsKey(tn)) porTipo[tn] = new long[3]; porTipo[tn][0]++; porTipo[tn][1] += disco; porTipo[tn][2] += est;
   }
   var sb = new StringBuilder();
   sb.AppendLine($"cenas: {string.Join(", ", cenas)}  arquivos dependentes: {dep.Count}");
   sb.AppendLine($"TEXTURAS na memoria (estim.): atual {tTex / 1048576f:F0} MB | se max 1024: {tTex1k / 1048576f:F0} MB | se max 512: {tTex512 / 1048576f:F0} MB");
   sb.AppendLine($"AUDIO na memoria (estim.): {tAud / 1048576f:F0} MB");
   foreach (var kv in porTipo.OrderByDescending(k => k.Value[1])) sb.AppendLine($"{kv.Key}: {kv.Value[0]} arq, disco {kv.Value[1] / 1048576f:F0} MB, estim {kv.Value[2] / 1048576f:F0} MB");
   sb.AppendLine("--- 60 maiores texturas"); foreach (var l in linhas.OrderByDescending(x => x.Item1).Take(60)) sb.AppendLine(l.Item2);
   sb.AppendLine("--- 40 maiores audios"); foreach (var l in aud.OrderByDescending(x => x.Item1).Take(40)) sb.AppendLine(l.Item2);
   File.WriteAllText("D:/Pipa Verse/Pipa-Verse/tools/web/medida_antes.txt", sb.ToString());
   File.WriteAllLines("D:/Pipa Verse/Pipa-Verse/tools/web/dependencias.txt", dep.OrderBy(x => x));
   return sb.ToString().Substring(0, Mathf.Min(3000, sb.Length));
 }}
