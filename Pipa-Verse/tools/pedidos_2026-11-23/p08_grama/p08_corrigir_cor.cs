// P08 — CORREÇÃO CANDIDATA 2 (hipótese "as texturas de cor não chegam ao shader": o albedo vira o branco padrão do Properties.
// É o único caso que bate com a foto — chão claro e sombra azul; ver simular_chao.py caso C).
// Fora do Play. Rodar: sed "s#@MODO@#seco#" p08_corrigir_cor.cs > ../../ue/rs/p08_cor.cs && bash rs.sh p08_cor.cs 300
//   seco    -> só relata (pode rodar sem a trava; não grava nada)
//   aplicar -> corrige (exige a trava)
// O que corrige, na causa (nada de pintar por cima):
//  1) LN_piso: textura do G1 nula ou trocada é religada pelo GUID original (o de antes/LN_piso.mat, 20/10).
//  2) As 7 texturas do G1 voltam aos ajustes de 20/10 (cor sRGB on; normal tipo NormalMap; rugosidade/máscara lineares), com mips
//     e sem streaming. Máx. 1024 no PC (orçamento das otimizações; a cor média da 1024 é idêntica à da 2048, medida no PipaVerse-Web).
//  3) Pente fino: para cada outro material de chão/grama em uso (lista do auditar_chao.py), conta textura NULA que o shader lê.
using UnityEngine; using UnityEditor; using System.Text; using System.Collections.Generic;
public static class Script {
  const string MODO = "@MODO@";
  static readonly Dictionary<string, string> G1 = new Dictionary<string, string> {
    { "_TerraCor", "22669bc1361cd8f4eb0e90b0a55b20bb" }, { "_TerraN", "0d0d7ac9ffb40334bb54564d34767443" }, { "_TerraR", "855daa7af2a66e54abddef76937a2905" },
    { "_GramaCor", "a5eb0a2fbc1dee741abbdb8435e7a5be" }, { "_GramaN", "32299af068356224cb153baf337ff1bb" }, { "_GramaR", "f48d26fa8a87a104aa98fb8db78ba948" },
    { "_Mascara", "6b63b9d261968064ca3580b3b15cd933" } };
  static readonly string[] OUTROS = { "Cenario/ReeloCity/Materiais/terra.mat", "Cenario/ReeloCity/Materiais/Grama_canteiro.mat", "Cenario/ReeloCity/Materiais/Grama_canteiro.001.mat",
    "Cenario/ReeloCity/Materiais/grama.mat", "Cenario/ReeloCity/Materiais/Grama_campo.mat", "Cenario/ReeloCity/Materiais/LN_terra.mat", "Cenario/ReeloCity/Materiais/Terra_canteiro.mat",
    "Cenario/ReeloCity/Materiais/Terra_canteiro.001.mat", "Cenario/ReeloCity/Materiais/Campao_grama_terra.mat", "Cenario/FrentesPedra/R3_Terra.mat", "Agua/TerrenoMistura.mat",
    "Materiais/tri_grama_9fd68a_1_1_n.mat", "Materiais/tri_terra_ffffff_1_1_n.mat", "Cenario/ReeloCity/GramaCurta/GramaLamina_Campao.mat",
    "Cenario/ReeloCity/Vegetacao_G1/G1_Capim_Alto.mat", "Cenario/ReeloCity/Vegetacao_G1/G1_Grama_Baixa.mat", "Cenario/ReeloCity/Vegetacao_G1/G1_Cartao_Cobertura.mat" };
  public static string Run() {
    if (Application.isPlaying) return "NÃO: está em Play";
    bool aplicar = MODO == "aplicar";
    if (aplicar && !System.IO.Directory.Exists("D:/Pipa Verse/Pipa-Verse/tools/.trava_unity")) return "NÃO: sem a trava";
    var sb = new StringBuilder();
    var m = AssetDatabase.LoadAssetAtPath<Material>("Assets/PipaVerse/Cenario/ReeloCity/Materiais/LN_piso.mat");
    sb.Append($"[{MODO}] LN_piso shader={m.shader.name} erro={ShaderUtil.ShaderHasError(m.shader)} | ");
    int religadas = 0, reimport = 0;
    foreach (var kv in G1) {
      var p = AssetDatabase.GUIDToAssetPath(kv.Value); var certa = AssetDatabase.LoadAssetAtPath<Texture2D>(p); var atual = m.GetTexture(kv.Key);
      bool ok = atual != null && atual == certa;
      sb.Append($"{kv.Key}: {(atual ? atual.name : "NULO")}{(ok ? "" : " -> DEVERIA SER " + System.IO.Path.GetFileName(p))}; ");
      if (aplicar && !ok && certa != null) { m.SetTexture(kv.Key, certa); religadas++; }
      var imp = AssetImporter.GetAtPath(p) as TextureImporter; if (imp == null) continue;
      bool normal = kv.Key.EndsWith("N"), cor = kv.Key.EndsWith("Cor");
      bool muda = imp.streamingMipmaps || imp.sRGBTexture != cor || (normal != (imp.textureType == TextureImporterType.NormalMap)) || !imp.mipmapEnabled;
      if (muda) sb.Append($"(import fora do padrão: sRGB={imp.sRGBTexture} tipo={imp.textureType} stream={imp.streamingMipmaps}) ");
      if (aplicar && muda) {
        imp.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default; imp.sRGBTexture = cor; imp.mipmapEnabled = true; imp.streamingMipmaps = false;
        var pc = imp.GetPlatformTextureSettings("Standalone"); pc.overridden = true; pc.maxTextureSize = 1024; imp.SetPlatformTextureSettings(pc);
        imp.SaveAndReimport(); reimport++;
      }
    }
    if (aplicar && religadas > 0) { EditorUtility.SetDirty(m); AssetDatabase.SaveAssetIfDirty(m); }
    sb.Append($"| religadas {religadas}, reimportadas {reimport} | OUTROS: ");
    int nulos = 0;
    foreach (var o in OUTROS) {
      var mm = AssetDatabase.LoadAssetAtPath<Material>("Assets/PipaVerse/" + o); if (mm == null) { sb.Append($"{o} não achado; "); continue; }
      foreach (var n in mm.GetTexturePropertyNames()) {
        if (n.StartsWith("unity_") || n == "_DetailAlbedoMap" || n == "_DetailNormalMap" || n == "_ParallaxMap" || n == "_EmissionMap" || n == "_SpecGlossMap") continue;
        if (!mm.HasProperty(n) || mm.GetTexture(n) != null) continue;
        if (mm.shader.FindPropertyIndex(n) < 0) continue;   // só conta se o shader declara essa propriedade
        sb.Append($"{System.IO.Path.GetFileName(o)}:{n}=NULO; "); nulos++;
      }
    }
    sb.Append($"| texturas nulas declaradas pelo shader nos outros: {nulos}");
    return sb.ToString();
  }
}
