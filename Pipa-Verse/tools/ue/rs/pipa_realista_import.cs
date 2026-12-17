// 17/10/2026: importa a pipa realista aprovada (Resources/PipaRealista): normais como Normal Map, e cria os materiais
// (cópias do MatBase/LitOpaco, URP Lit dois lados) com as texturas, para o jogo clonar e tingir.
using UnityEditor; using UnityEngine; using System.Text;
public static class Script {
  const string R = "Assets/PipaVerse/Resources/PipaRealista";
  public static string Run() {
    if (EditorApplication.isPlaying) return "em Play: não mexo";
    var sb = new StringBuilder();
    AssetDatabase.ImportAsset(R, ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceSynchronousImport);
    foreach (var n in new[] { "papel_normal", "vareta_normal", "linha_normal" }) {
      var ti = (TextureImporter)AssetImporter.GetAtPath($"{R}/tex/{n}.png");
      ti.textureType = TextureImporterType.NormalMap; ti.sRGBTexture = false; ti.streamingMipmaps = false; ti.SaveAndReimport(); }
    foreach (var n in new[] { "papel_neutro_cor", "papel_PipaC_rasgada_cor", "vareta_cor", "linha_cor", "sacola_neutra_cor" }) {
      var ti = (TextureImporter)AssetImporter.GetAtPath($"{R}/tex/{n}.png");
      ti.sRGBTexture = true; ti.streamingMipmaps = false; ti.anisoLevel = 4; ti.SaveAndReimport(); }
    var ru = (TextureImporter)AssetImporter.GetAtPath($"{R}/tex/papel_neutro_rug.png"); ru.sRGBTexture = false; ru.SaveAndReimport();
    if (!AssetDatabase.IsValidFolder(R + "/mat")) AssetDatabase.CreateFolder(R, "mat");
    var bas = Resources.Load<Material>("MatBase/LitOpaco");
    Material Mat(string nome, string cor, string nor, float suave, Vector2 tilN, float forca, bool brilho = false) {
      var m = new Material(bas) { name = nome };
      m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{R}/tex/{cor}.png"));
      m.SetColor("_BaseColor", Color.white);
      m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{R}/tex/{nor}.png"));
      m.SetTextureScale("_BumpMap", tilN); m.SetFloat("_BumpScale", forca); m.EnableKeyword("_NORMALMAP");
      m.SetFloat("_Smoothness", suave); m.SetFloat("_Metallic", 0f);
      // seda e sacola são translúcidas: contra o sol brilham na cor (emissão com a própria textura; o jogo põe a cor × força)
      if (brilho) { m.EnableKeyword("_EMISSION"); m.SetTexture("_EmissionMap", m.GetTexture("_BaseMap")); m.SetColor("_EmissionColor", Color.black); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; }
      var c = $"{R}/mat/{nome}.mat"; AssetDatabase.DeleteAsset(c); AssetDatabase.CreateAsset(m, c);
      sb.AppendLine($"{nome}: shader={m.shader.name} base={(m.GetTexture("_BaseMap") ? "ok" : "FALTA")} normal={(m.GetTexture("_BumpMap") ? "ok" : "FALTA")}");
      return m; }
    Mat("Pipa_seda", "papel_neutro_cor", "papel_normal", 0.32f, Vector2.one, 0.35f, true);
    Mat("Pipa_seda_rasgada", "papel_PipaC_rasgada_cor", "papel_normal", 0.32f, Vector2.one, 0.45f);
    Mat("Pipa_vareta", "vareta_cor", "vareta_normal", 0.35f, Vector2.one, 1f);
    Mat("Pipa_linha", "linha_cor", "linha_normal", 0.12f, Vector2.one, 1f);
    Mat("Pipa_sacola", "sacola_neutra_cor", "papel_normal", 0.62f, new Vector2(3, 3), 0.5f, true);
    AssetDatabase.SaveAssets();
    foreach (var g in new[] { "Pipa_LOD0", "Pipa_LOD1", "Pipa_LOD2", "Pipa_Tira", "Pipa_Rasgada" }) {
      var go = Resources.Load<GameObject>("PipaRealista/" + g);
      if (!go) { sb.AppendLine(g + ": NÃO CARREGOU"); continue; }
      foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true)) {
        var m = mf.sharedMesh; var mr = mf.GetComponent<MeshRenderer>(); var b = m.bounds;
        var ms = mr ? string.Join(",", System.Array.ConvertAll(mr.sharedMaterials, x => x ? x.name : "-")) : "";
        sb.AppendLine($"{g}/{mf.name}: v={m.vertexCount} sub={m.subMeshCount} [{ms}] min=({b.min.x:0.000},{b.min.y:0.000},{b.min.z:0.000}) max=({b.max.x:0.000},{b.max.y:0.000},{b.max.z:0.000}) rot={mf.transform.localEulerAngles} esc={mf.transform.lossyScale}"); } }
    return sb.ToString(); } }
