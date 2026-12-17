// 23/11/2026 (P02b, coordenador: "Praça: devolver o bloco intertravado fora da pista — regressão do t10 de 12/11"). FORA DO PLAY, com a trava.
// O t10 trocou o Piso_intertravado.mat (piso de TODA a praça: Praca_piso, Praca_redonda_piso_canteiro e uma submalha do
// Preenchimento_frestas) para terra batida (ChaoNatural/_CHAO_TERRA). O Eduardo pediu terra só em volta do campão.
// Só ASSETS (sem cena, sem malha, sem regerar setores):
//  1) copia tools/pedidos_2026-11-23/p02b_intertravado/novo/PisoPraca.shader → Assets/PipaVerse/Shaders/ (cópia do ChaoNatural + intertravado + máscara);
//  2) copia novo/Piso_terra_mascara.png → Cenario/ReeloCity/Texturas/ChaoNatural/ (linear, clamp, sem compressão, 600×360, 0,5 m/px);
//  3) Piso_intertravado.mat → shader PipaVerse/PisoPraca, _BaseMap = u_piso_intertravado.png (a foto de antes do t10, UV ×1),
//     _Mascara, _MascaraCaixa (620; −50; 1/300; 1/180), _PavSuav 0,12 (brilho do Lit de antes); parâmetros da terra do t10 ficam.
// Confere: shader sem erro (ShaderUtil), material com o shader certo; log em tools/pedidos_2026-11-23/p02b_intertravado/aplicar_log.txt.
using UnityEngine; using UnityEditor; using System.IO;
public static class Script {
  const string P = "D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-23/p02b_intertravado/";
  const string SH = "Assets/PipaVerse/Shaders/PisoPraca.shader", MASC = "Assets/PipaVerse/Cenario/ReeloCity/Texturas/ChaoNatural/Piso_terra_mascara.png";
  const string MAT = "Assets/PipaVerse/Cenario/ReeloCity/Materiais/Piso_intertravado.mat", PAV = "Assets/PipaVerse/Cenario/ReeloCity/Texturas/u_piso_intertravado.png";
  public static string Run() {
    if (EditorApplication.isPlayingOrWillChangePlaymode) return "ERRO: em Play";
    var log = new System.Text.StringBuilder("P02b aplicar " + System.DateTime.Now + "\n");
    File.Copy(P + "novo/PisoPraca.shader", SH, true); File.Copy(P + "novo/Piso_terra_mascara.png", MASC, true);
    AssetDatabase.ImportAsset(SH, ImportAssetOptions.ForceUpdate); AssetDatabase.ImportAsset(MASC, ImportAssetOptions.ForceUpdate);
    var ti = (TextureImporter)AssetImporter.GetAtPath(MASC);
    ti.textureType = TextureImporterType.Default; ti.sRGBTexture = false; ti.wrapMode = TextureWrapMode.Clamp; ti.mipmapEnabled = false;
    ti.textureCompression = TextureImporterCompression.Uncompressed; ti.filterMode = FilterMode.Bilinear; ti.maxTextureSize = 1024; ti.npotScale = TextureImporterNPOTScale.None;
    ti.streamingMipmaps = false; ti.isReadable = false; ti.SaveAndReimport();
    var sh = AssetDatabase.LoadAssetAtPath<Shader>(SH); if (sh == null) return "ERRO: shader não importou";
    var msgs = ShaderUtil.GetShaderMessages(sh); int erros = 0; foreach (var mm in msgs) { if (mm.severity == UnityEditor.Rendering.ShaderCompilerMessageSeverity.Error) erros++; log.AppendLine($"shader: {mm.severity} {mm.message} (linha {mm.line})"); }
    log.AppendLine($"shader {sh.name}: erros={erros}, suportado={sh.isSupported}");
    if (erros > 0 || !sh.isSupported) { File.WriteAllText(P + "aplicar_log.txt", log.ToString()); return "ERRO no shader — material NÃO trocado: " + log; }
    var m = AssetDatabase.LoadAssetAtPath<Material>(MAT);
    m.shader = sh; m.DisableKeyword("_CHAO_TERRA");
    m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(PAV)); m.SetTextureScale("_BaseMap", Vector2.one); m.SetTextureOffset("_BaseMap", Vector2.zero);
    m.SetTexture("_Mascara", AssetDatabase.LoadAssetAtPath<Texture2D>(MASC));
    m.SetVector("_MascaraCaixa", new Vector4(620f, -50f, 1f / 300f, 1f / 180f)); m.SetFloat("_MascaraRuido", 0.35f); m.SetFloat("_PavSuav", 0.12f);
    EditorUtility.SetDirty(m); AssetDatabase.SaveAssets();
    log.AppendLine($"material {m.name}: shader={m.shader.name} _BaseMap={m.GetTexture("_BaseMap")?.name} _Mascara={m.GetTexture("_Mascara")?.name} caixa={m.GetVector("_MascaraCaixa")} terraM={m.GetFloat("_TerraM")} keywords=[{string.Join(",", m.shaderKeywords)}]");
    File.WriteAllText(P + "aplicar_log.txt", log.ToString());
    return log.ToString().Replace("\n", " | ");
  }
}
