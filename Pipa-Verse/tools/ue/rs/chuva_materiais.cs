// 18/10/2026 (chuva, etapa 2) — FORA DO PLAY: cria Resources/Clima/GotaChuva.mat e RespingoChuva.mat (URP Particles/Unlit,
// transparente alfa) com as texturas geradas, e roda o BancoSonsGerar (chuva fraca/forte, telhado de metal, trovoada, trovões).
using UnityEngine; using UnityEditor; using UnityEngine.Rendering;
public static class Script {
  static Material Mat(string caminho, string tex) {
    var sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
    var m = AssetDatabase.LoadAssetAtPath<Material>(caminho);
    bool novo = m == null; if (novo) m = new Material(sh); else m.shader = sh;
    m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f); m.SetFloat("_ColorMode", 0f);
    m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
    m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One); m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
    m.SetFloat("_ZWrite", 0f); m.SetFloat("_Cull", 0f); m.SetFloat("_SoftParticlesEnabled", 0f);
    m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.DisableKeyword("_ALPHAPREMULTIPLY_ON"); m.DisableKeyword("_ALPHATEST_ON");
    m.SetOverrideTag("RenderType", "Transparent"); m.renderQueue = (int)RenderQueue.Transparent;
    m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(tex)); m.SetColor("_BaseColor", Color.white);
    if (novo) AssetDatabase.CreateAsset(m, caminho); else EditorUtility.SetDirty(m);
    return m; }
  public static string Run() {
    if (EditorApplication.isPlaying) return "RECUSADO: em Play";
    var g = Mat("Assets/PipaVerse/Resources/Clima/GotaChuva.mat", "Assets/PipaVerse/Resources/Clima/gota_chuva.png");
    var r = Mat("Assets/PipaVerse/Resources/Clima/RespingoChuva.mat", "Assets/PipaVerse/Resources/Clima/respingo_chuva.png");
    AssetDatabase.SaveAssets();
    var tg = System.Type.GetType("PipaVerse.EditorTools.BancoSonsGerar, Assembly-CSharp-Editor");
    var sons = tg == null ? "SEM BancoSonsGerar" : (string)tg.GetMethod("Gerar").Invoke(null, null);
    var b = PipaVerse.Audio.BancoSons.Atual;
    return $"gota={g.shader.name} tex={(g.GetTexture("_BaseMap") != null)} respingo tex={(r.GetTexture("_BaseMap") != null)} | chuva {b.chuvaFraca?.name}/{b.chuvaForte?.name}/{b.chuvaTelhadoMetal?.name}/{b.trovoada?.name} trovoes={b.trovoes?.Length} | {sons}"; }
}
