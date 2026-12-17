// 04/11/2026 (plano de otimização, etapa 2): gera Resources/Mapa/foto_aerea.png com a MESMA câmera e enquadramento da foto ao
// vivo do jogo (FotoAerea: x -1030..235, z -330..615, base 4096 px), salva em 2048 px. Roda FORA do Play (LEI "Unity: não
// quebrar"): abre a ReeloCity em modo de edição; recusa se o Play estiver ligado ou a cena aberta tiver alterações não salvas.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.IO;
public static class Script { public static string Run() {
  if (EditorApplication.isPlaying) return "ERRO: saia do Play (câmera extra em Play derruba o editor)";
  for (int i = 0; i < EditorSceneManager.sceneCount; i++) if (EditorSceneManager.GetSceneAt(i).isDirty) return "ERRO: cena com alterações não salvas: " + EditorSceneManager.GetSceneAt(i).path;
  var cena = EditorSceneManager.OpenScene("Assets/PipaVerse/Cenas/ReeloCity.unity", OpenSceneMode.Single);
  long livre = SystemInfo.systemMemorySize;   // MB totais; a captura usa ~100 MB
  PipaVerse.UI.FotoAerea.CapturaAoVivo = true;
  var f = new PipaVerse.UI.FotoAerea(-1030, 235, -330, 615, 4096, null);
  PipaVerse.UI.FotoAerea.CapturaAoVivo = false;
  var tex = f.RenderizarAgora(2048); f.Liberar();
  if (tex == null) return "ERRO: sem câmera";
  var pasta = "Assets/PipaVerse/Resources/Mapa"; Directory.CreateDirectory(pasta);
  var arq = pasta + "/foto_aerea.png"; File.WriteAllBytes(arq, tex.EncodeToPNG()); int w = tex.width, h = tex.height; Object.DestroyImmediate(tex);
  AssetDatabase.ImportAsset(arq, ImportAssetOptions.ForceUpdate);
  var imp = (TextureImporter)AssetImporter.GetAtPath(arq);
  imp.textureType = TextureImporterType.Default; imp.sRGBTexture = true; imp.alphaSource = TextureImporterAlphaSource.None;
  imp.mipmapEnabled = true; imp.wrapMode = TextureWrapMode.Clamp; imp.filterMode = FilterMode.Trilinear; imp.anisoLevel = 4;
  imp.maxTextureSize = 2048; imp.npotScale = TextureImporterNPOTScale.ToLarger;   // DXT com mips só em potência de 2; o mapa usa UV normalizado imp.textureCompression = TextureImporterCompression.Compressed; imp.compressionQuality = 100;
  imp.ignoreMipmapLimit = true; imp.isReadable = false; imp.streamingMipmaps = false;   // LEI: imagem de interface sem streaming
  foreach (var (plat, fmt) in new[] { ("Standalone", TextureImporterFormat.DXT1), ("WebGL", TextureImporterFormat.DXT1), ("Android", TextureImporterFormat.ASTC_6x6) })
    imp.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = plat, overridden = true, maxTextureSize = 2048, format = fmt, compressionQuality = 100 });
  imp.SaveAndReimport();
  var t = AssetDatabase.LoadAssetAtPath<Texture2D>(arq);
  return $"{arq}: {w}x{h}, no jogo {t.width}x{t.height} {t.format}, {UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(t) / 1024} KB (cena {cena.name})";
} }
