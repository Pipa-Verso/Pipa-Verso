// t10 (12/11/2026, Eduardo: "Esse campo a grama tá estranha, não parece grama, e a terra não parece terra."): importa as texturas
// do chão natural (ambientCG CC0 + ruído), confere a compilação dos shaders PipaVerse/ChaoNatural e PipaVerse/GramaLamina e liga
// os materiais: Campao_grama_terra (grama de campo), Piso_intertravado (terra batida em volta do campão) e GramaLamina_Campao
// (grama 3D com a mesma cor do chão). Só assets (nenhuma cena muda). ARG: "aplicar" ou "conferir".
using UnityEngine; using UnityEditor; using System.Linq; using System.Text;
public static class Script {
  const string TX = "Assets/PipaVerse/Cenario/ReeloCity/Texturas/ChaoNatural/", G = "Assets/PipaVerse/Cenario/ReeloCity/Texturas/GramaCampao/", M = "Assets/PipaVerse/Cenario/ReeloCity/Materiais/";
  static Texture2D Imp(string p, bool normal, bool srgb, int max, TextureImporterCompression c) {
    var ti = (TextureImporter)AssetImporter.GetAtPath(p); bool mudou = false;
    void S<T>(T atual, T novo, System.Action<T> set) { if (!atual.Equals(novo)) { set(novo); mudou = true; } }
    S(ti.textureType, normal ? TextureImporterType.NormalMap : TextureImporterType.Default, v => ti.textureType = v);
    if (!normal) S(ti.sRGBTexture, srgb, v => ti.sRGBTexture = v);
    S(ti.maxTextureSize, max, v => ti.maxTextureSize = v); S(ti.textureCompression, c, v => ti.textureCompression = v);
    S(ti.streamingMipmaps, true, v => ti.streamingMipmaps = v); S(ti.mipmapEnabled, true, v => ti.mipmapEnabled = v);
    S(ti.anisoLevel, 8, v => ti.anisoLevel = v); S(ti.filterMode, FilterMode.Trilinear, v => ti.filterMode = v); S(ti.wrapMode, TextureWrapMode.Repeat, v => ti.wrapMode = v);
    if (mudou) ti.SaveAndReimport();
    return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
  }
  static string Erros(Shader s) { if (!s) return "SHADER NÃO ACHADO";
    var m = ShaderUtil.GetShaderMessages(s); return ShaderUtil.ShaderHasError(s) ? "ERRO: " + string.Join(" | ", m.Select(x => x.message + " l" + x.line)) : "ok (" + m.Length + " avisos)"; }
  public static string Run() {
    if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "recusado: em Play/compilando";
    bool aplicar = "@ARG@" == "aplicar"; var sb = new StringBuilder();
    AssetDatabase.ImportAsset("Assets/PipaVerse/Shaders/ChaoNatural.shader", ImportAssetOptions.ForceUpdate);
    AssetDatabase.ImportAsset("Assets/PipaVerse/Shaders/GramaLamina.shader", ImportAssetOptions.ForceUpdate);
    var sh = AssetDatabase.LoadAssetAtPath<Shader>("Assets/PipaVerse/Shaders/ChaoNatural.shader"); var shL = AssetDatabase.LoadAssetAtPath<Shader>("Assets/PipaVerse/Shaders/GramaLamina.shader");
    sb.AppendLine("ChaoNatural: " + Erros(sh) + " | GramaLamina: " + Erros(shL));
    if (!sh || ShaderUtil.ShaderHasError(sh) || !shL || ShaderUtil.ShaderHasError(shL)) return sb.ToString();
    var CN = TextureImporterCompression.Compressed; var HQ = TextureImporterCompression.CompressedHQ;
    var gA = Imp(G + "Grass005_Cor.jpg", false, true, 2048, CN); var gAN = Imp(G + "Grass005_Normal.jpg", true, false, 2048, CN);
    var gB = Imp(TX + "ChaoN_GramaB_Cor.jpg", false, true, 1024, CN);
    var tr = Imp(TX + "ChaoN_Transicao_Cor.jpg", false, true, 1024, CN); var trN = Imp(TX + "ChaoN_Transicao_Normal.jpg", true, false, 1024, CN);
    var te = Imp(TX + "ChaoN_Terra_Cor.jpg", false, true, 2048, CN); var teN = Imp(TX + "ChaoN_Terra_Normal.jpg", true, false, 2048, CN);
    var ru = Imp(TX + "ChaoN_Ruido.png", false, false, 1024, HQ);
    foreach (var t in new[] { gA, gAN, gB, tr, trN, te, teN, ru }) sb.Append($"{t.name} {t.width} {t.format} | "); sb.AppendLine();
    if (!aplicar) return sb.ToString();
    void Comum(Material m) {
      m.SetTexture("_GramaA", gA); m.SetTexture("_GramaA_N", gAN); m.SetTexture("_GramaB", gB); m.SetTexture("_Trans", tr); m.SetTexture("_Trans_N", trN);
      m.SetTexture("_Terra", te); m.SetTexture("_Terra_N", teN); m.SetTexture("_Ruido", ru);
      m.SetFloat("_MacroM", 230f); m.SetFloat("_MesoM", 41f); m.SetFloat("_TransM", 2.8f); m.SetFloat("_NormalForca", 1f); m.SetFloat("_SuavGrama", 0.06f); m.SetFloat("_SuavTerra", 0.14f);
      m.SetFloat("_GramaM", 2.4f); m.SetFloat("_TerraM", 2.2f);
    }
    // grama do campão (tinta 1,42 = o mesmo brilho médio de antes, que vinha do macro ×2 do Lit)
    var mc = AssetDatabase.LoadAssetAtPath<Material>(M + "Campao_grama_terra.mat");
    var baseC = mc.GetTexture("_BaseMap"); var escC = mc.GetTextureScale("_BaseMap");
    mc.shader = sh; mc.shaderKeywords = new string[0]; Comum(mc);
    mc.SetTexture("_BaseMap", baseC ? baseC : gA); mc.SetTextureScale("_BaseMap", escC); mc.SetColor("_BaseColor", Color.white); mc.SetFloat("_Smoothness", 0f);
    mc.SetFloat("_ModoTerra", 0f); mc.DisableKeyword("_CHAO_TERRA");
    mc.SetColor("_TintaA", new Color(1.42f, 1.42f, 1.42f)); mc.SetColor("_TintaB", new Color(1.85f, 1.73f, 1.56f)); mc.SetColor("_TintaTrans", new Color(1.31f, 1.19f, 1.0f));
    mc.SetFloat("_MisturaB", 0.45f); mc.SetFloat("_SecoForca", 0.65f); mc.SetFloat("_SecoLimiar", 0.5f); mc.SetFloat("_VarBrilho", 0.12f); mc.SetFloat("_GastoLimiar", 0.86f); mc.SetFloat("_GastoForca", 1f);
    EditorUtility.SetDirty(mc);
    // terra batida em volta (mesmo material de antes: a chuva continua molhando pelo nome; _BaseMap = foto da terra para a cidade distante)
    var mp = AssetDatabase.LoadAssetAtPath<Material>(M + "Piso_intertravado.mat");
    mp.shader = sh; mp.shaderKeywords = new string[0]; Comum(mp);
    mp.SetTexture("_BaseMap", te); mp.SetTextureScale("_BaseMap", Vector2.one); mp.SetColor("_BaseColor", Color.white); mp.SetFloat("_Smoothness", 0f);
    mp.SetFloat("_ModoTerra", 1f); mp.EnableKeyword("_CHAO_TERRA");
    mp.SetColor("_TerraClara", new Color(1.89f, 1.62f, 1.32f)); mp.SetColor("_TerraEscura", new Color(1.46f, 1.19f, 0.95f)); mp.SetColor("_TintaTrans", new Color(1.1f, 1.3f, 0.9f));
    mp.SetFloat("_InvasaoLimiar", 0.88f);
    EditorUtility.SetDirty(mp);
    // grama 3D: mesma cor do chão; a tinta dela era calibrada contra o chão de antes (×1,42 do macro) -> mesma razão
    var ml = AssetDatabase.LoadAssetAtPath<Material>("Assets/PipaVerse/Cenario/ReeloCity/GramaCurta/GramaLamina_Campao.mat");
    var tintaL = ml.GetColor("_Tinta"); sb.AppendLine("lâmina tinta antes " + tintaL);
    foreach (var n in new[] { "_GramaA", "_GramaB", "_Trans", "_Ruido" }) ml.SetTexture(n, mc.GetTexture(n));
    foreach (var n in new[] { "_TintaA", "_TintaB", "_TintaTrans" }) ml.SetColor(n, mc.GetColor(n));
    foreach (var n in new[] { "_GramaM", "_MisturaB", "_SecoForca", "_SecoLimiar", "_VarBrilho", "_GastoLimiar", "_GastoForca", "_TransM", "_MacroM", "_MesoM" }) ml.SetFloat(n, mc.GetFloat(n));
    if (tintaL.r > 1.8f) ml.SetColor("_Tinta", new Color(tintaL.r / 1.42f, tintaL.g / 1.42f, tintaL.b / 1.42f, 1));
    EditorUtility.SetDirty(ml);
    AssetDatabase.SaveAssets();
    sb.AppendLine($"campão={mc.shader.name} terra={mp.shader.name} kw={string.Join(",", mp.shaderKeywords)} lâmina tinta agora {ml.GetColor("_Tinta")}");
    return sb.ToString();
  }
}
