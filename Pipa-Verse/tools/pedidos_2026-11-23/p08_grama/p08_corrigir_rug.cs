// P08 — CORREÇÃO CANDIDATA 1 (hipótese "rugosidade lida como 0": o canal R das JPG cinza G1_*_Rug não chega ao shader).
// Fora do Play, COM a trava. Rodar: bash rs.sh "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p08_grama/p08_corrigir_rug.cs" 300
// Só as 2 texturas de rugosidade (cópia dos .meta em antes/): importa como Single Channel no canal R, sRGB off, formato do PC
// BC4 (1 canal, 4 bits/pixel: metade do DXT1 — pesa MENOS), máx. 1024 (orçamento das otimizações), mips ligados, sem streaming
// (como as outras do G1). O shader lê .r: com BC4 o R é o valor da foto. Material, shader, cor e malha não mudam.
// ATENÇÃO: simular_chao.py mostra que rugosidade 0 NÃO deixa o chão branco-azulado a 45° (caso B ≈ caso A). Só aplicar se o
// p08_diag_editor.cs ou o comando "chao" do Play mostrar GPU_media.r ≈ 0 em _TerraR/_GramaR.
// Desfazer: copiar antes/G1_Terra_Rug.jpg.meta e antes/G1_Grama_Rug.jpg.meta de volta e reimportar.
using UnityEngine; using UnityEditor; using System.Text;
public static class Script {
  public static string Run() {
    if (Application.isPlaying) return "NÃO: está em Play";
    if (!System.IO.Directory.Exists("D:/Pipa Verse/Pipa-Verse/tools/.trava_unity")) return "NÃO: sem a trava";
    var sb = new StringBuilder();
    foreach (var p in new[] { "Assets/PipaVerse/Cenario/ReeloCity/Vegetacao_G1/Texturas/G1_Terra_Rug.jpg", "Assets/PipaVerse/Cenario/ReeloCity/Vegetacao_G1/Texturas/G1_Grama_Rug.jpg" }) {
      var imp = AssetImporter.GetAtPath(p) as TextureImporter; if (imp == null) { sb.Append($"{p} não achado; "); continue; }
      imp.textureType = TextureImporterType.SingleChannel;
      var ts = new TextureImporterSettings(); imp.ReadTextureSettings(ts); ts.singleChannelComponent = TextureImporterSingleChannelComponent.Red; imp.SetTextureSettings(ts);
      imp.sRGBTexture = false; imp.mipmapEnabled = true; imp.streamingMipmaps = false; imp.maxTextureSize = 1024;
      var pc = imp.GetPlatformTextureSettings("Standalone"); pc.overridden = true; pc.maxTextureSize = 1024; pc.format = TextureImporterFormat.BC4; imp.SetPlatformTextureSettings(pc);
      imp.SaveAndReimport();
      var t = AssetDatabase.LoadAssetAtPath<Texture2D>(p); sb.Append($"{System.IO.Path.GetFileName(p)} -> {t.format} {t.width}x{t.height}; ");
    }
    return sb.ToString();
  }
}
