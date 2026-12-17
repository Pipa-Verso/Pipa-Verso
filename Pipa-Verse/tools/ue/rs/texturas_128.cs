// 28/10/2026: acha e reimporta as texturas que foram importadas com o Override Max Texture Size = 128 (já desligado).
// NÃO carrega textura nenhuma na memória (a 1ª versão carregava e derrubou o editor): compara o tamanho do arquivo importado
// (Library) com o mínimo que ela teria no tamanho original (0,5 byte/pixel, a compressão mais forte). Lote de TAMANHO a partir de INICIO.
using System.IO; using System.Linq; using UnityEditor; using UnityEditor.Experimental; public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "em Play: nada feito";
  var todos = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets" }).Select(AssetDatabase.GUIDToAssetPath).Where(p => p.StartsWith("Assets/") && AssetImporter.GetAtPath(p) is TextureImporter).Distinct().OrderBy(p => p).ToArray();
  var lote = todos.Skip(INICIO).Take(TAMANHO).ToArray(); var alvo = new System.Collections.Generic.List<string>();
  foreach (var p in lote) {
    var ti = (TextureImporter)AssetImporter.GetAtPath(p); ti.GetSourceTextureWidthAndHeight(out int w, out int h);
    if (System.Math.Max(w, h) <= 128) continue;
    int max = ti.maxTextureSize; float esc = System.Math.Min(1f, max / (float)System.Math.Max(w, h)); long minimo = (long)(w * esc * h * esc * 0.5f);
    var id = AssetDatabaseExperimental.LookupArtifact(new ArtifactKey(new GUID(AssetDatabase.AssetPathToGUID(p)))); if (!id.isValid) continue;
    if (!AssetDatabaseExperimental.GetArtifactPaths(id, out var arqs)) continue;
    long bytes = arqs.Where(File.Exists).Sum(a => new FileInfo(a).Length);
    if (bytes < minimo * 0.5f) alvo.Add(p);
  }
  var sw = System.Diagnostics.Stopwatch.StartNew();
  AssetDatabase.StartAssetEditing(); try { foreach (var p in alvo) AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceUpdate); } finally { AssetDatabase.StopAssetEditing(); }
  return $"total {todos.Length} | lote {INICIO}-{INICIO + lote.Length} | encolhidas {alvo.Count} reimportadas em {sw.Elapsed.TotalSeconds:F0} s: {string.Join(", ", alvo.Take(6).Select(Path.GetFileName))}"; } }
