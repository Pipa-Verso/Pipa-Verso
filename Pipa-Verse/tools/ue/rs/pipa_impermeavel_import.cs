// 18/10/2026: importa as texturas das pipas impermeáveis APROVADAS (Resources/PipaRealista/Impermeavel/tex, geradas por
// tools/historia/cap2/pipa/impermeavel/texturas_unity.py) e cria os materiais base por formato:
//  Pipa_plastico_<formato>: URP Lit TRANSPARENTE (alfa da textura × _BaseColor.a; "preserve specular": o brilho do plástico fica
//    inteiro mesmo onde ele é transparente), liso (0,9), normal dos vincos + fita adesiva, dois lados.
//  Pipa_tecido_<formato>: URP Lit opaco, acetinado (0,55), normal da bainha/costuras + DETALHE (albedo e normal da trama 8 mm).
// O jogo clona e tinge (_BaseColor) em PipaRealista.Vela. Fora do Play.
using UnityEditor; using UnityEngine; using System.Text;
public static class Script {
  const string R = "Assets/PipaVerse/Resources/PipaRealista/Impermeavel";
  static readonly string[] F = { "classica", "comprida", "raia" };
  static readonly System.Collections.Generic.Dictionary<string, float> SPAN_U = new System.Collections.Generic.Dictionary<string, float> { { "classica", 0.54f }, { "comprida", 0.48f }, { "raia", 0.54f } };
  static readonly System.Collections.Generic.Dictionary<string, float> SPAN_V = new System.Collections.Generic.Dictionary<string, float> { { "classica", 0.64f }, { "comprida", 0.74f }, { "raia", 0.66f } };
  static Texture2D T(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{R}/tex/{n}.png");
  static void Imp(string n, bool normal, bool srgb, bool alfa = false) {
    var ti = (TextureImporter)AssetImporter.GetAtPath($"{R}/tex/{n}.png");
    ti.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
    ti.sRGBTexture = srgb; ti.streamingMipmaps = false; ti.anisoLevel = 8; ti.mipmapEnabled = true; ti.maxTextureSize = 2048;
    ti.alphaSource = alfa ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None; ti.alphaIsTransparency = false;
    ti.wrapMode = n.StartsWith("tecido_trama") ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
    ti.SaveAndReimport(); }
  static void Teclas(Material m) {
    var t = System.Type.GetType("UnityEditor.BaseShaderGUI, Unity.RenderPipelines.Universal.Editor");
    var me = t?.GetMethod("SetMaterialKeywords", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
    if (me != null) me.Invoke(null, new object[] { m, null, null }); }
  public static string Run() {
    if (EditorApplication.isPlaying) return "em Play: não mexo";
    var sb = new StringBuilder();
    AssetDatabase.ImportAsset(R, ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceSynchronousImport);
    foreach (var f in F) { Imp("plastico_cor_" + f, false, true, true); Imp("plastico_normal_" + f, true, false); Imp("tecido_cor_" + f, false, true); Imp("tecido_normal_" + f, true, false); }
    Imp("tecido_trama_detalhe", false, false); Imp("tecido_trama_normal", true, false);
    if (!AssetDatabase.IsValidFolder(R + "/mat")) AssetDatabase.CreateFolder(R, "mat");
    var bas = Resources.Load<Material>("MatBase/LitOpaco");
    foreach (var f in F) {
      // ---------------- plástico liso
      var p = new Material(bas) { name = "Pipa_plastico_" + f };
      p.SetTexture("_BaseMap", T("plastico_cor_" + f)); p.SetColor("_BaseColor", new Color(1, 1, 1, 0.9f));
      p.SetTexture("_BumpMap", T("plastico_normal_" + f)); p.SetFloat("_BumpScale", 0.6f);
      p.SetFloat("_Smoothness", 0.7f); p.SetFloat("_Metallic", 0f); p.SetFloat("_Cull", 2f);   // só a face da frente: com Cull Off as faces de trás somavam brilho e o plástico ficava esbranquiçado
      p.SetFloat("_Surface", 1f); p.SetFloat("_Blend", 0f); p.SetFloat("_BlendModePreserveSpecular", 1f); p.SetFloat("_AlphaClip", 0f);
      p.SetFloat("_ZWrite", 0f); p.SetFloat("_ReceiveShadows", 1f);
      p.EnableKeyword("_EMISSION"); p.SetTexture("_EmissionMap", null); p.SetColor("_EmissionColor", Color.black);
      p.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
      Teclas(p);
      p.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
      Salvar(p, sb);
      // ---------------- tecido de guarda-chuva
      var c = new Material(bas) { name = "Pipa_tecido_" + f };
      c.SetTexture("_BaseMap", T("tecido_cor_" + f)); c.SetColor("_BaseColor", Color.white);
      c.SetTexture("_BumpMap", T("tecido_normal_" + f)); c.SetFloat("_BumpScale", 0.7f);
      c.SetFloat("_Smoothness", 0.55f); c.SetFloat("_Metallic", 0f); c.SetFloat("_Cull", 0f);
      c.SetFloat("_Surface", 0f);
      c.SetTexture("_DetailAlbedoMap", T("tecido_trama_detalhe")); c.SetFloat("_DetailAlbedoMapScale", 1f);
      c.SetTexture("_DetailNormalMap", T("tecido_trama_normal")); c.SetFloat("_DetailNormalMapScale", 0.5f);
      var esc = new Vector2(SPAN_U[f] / 0.008f, SPAN_V[f] / 0.008f);
      c.SetTextureScale("_DetailAlbedoMap", esc);
      c.EnableKeyword("_EMISSION"); c.SetTexture("_EmissionMap", null); c.SetColor("_EmissionColor", Color.black);
      c.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
      Teclas(c); c.EnableKeyword("_DETAIL_MULX2");
      Salvar(c, sb); }
    AssetDatabase.SaveAssets();
    return sb.ToString(); }
  static void Salvar(Material m, StringBuilder sb) {
    var cam = $"{R}/mat/{m.name}.mat"; AssetDatabase.DeleteAsset(cam); AssetDatabase.CreateAsset(m, cam);
    sb.AppendLine($"{m.name}: fila={m.renderQueue} surface={m.GetFloat("_Surface")} base={(m.GetTexture("_BaseMap") ? "ok" : "FALTA")} normal={(m.GetTexture("_BumpMap") ? "ok" : "FALTA")} " +
      $"det={(m.HasProperty("_DetailAlbedoMap") && m.GetTexture("_DetailAlbedoMap") ? "ok" : "-")} teclas=[{string.Join(",", m.shaderKeywords)}]"); }
}
