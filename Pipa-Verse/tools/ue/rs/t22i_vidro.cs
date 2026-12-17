// T22 integração 22/10 — CORREÇÃO: os vidros com transmissão do .glb (tubo do poste, potes âmbar) viraram material glTF OPACO
// (RenderType=Opaque) e o tubo branco tapava as listras do poste. Troca por URP Lit TRANSPARENTE (pré-multiplicado, reflexo mantido),
// mesma cor/alfa do material aprovado. SALVA a cena.
using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq; using System.Collections.Generic;
public static class Script {
  const string PASTA = "Assets/PipaVerse/Environment/Shops/BarbeariaDaQuebrada/Models/T22/Comprimido/";
  public static string Run() {
    if (EditorApplication.isPlaying || EditorApplication.isCompiling) return "ERRO: play/compilando";
    var cena = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
    var raiz = GameObject.Find("/ReeloCityBairros/Bairro_Vila/Lojas_Reelo/Barbearia_Interior_T22");
    var cad = Resources.FindObjectsOfTypeAll<Transform>().First(t => t.name == "T22_Cadeira_Modelo" && t.gameObject.scene == cena);
    var lit = Shader.Find("Universal Render Pipeline/Lit");
    Material Vidro(string nome, Color linear, float alfa) {
      var ap = PASTA + nome + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(ap); if (!m) { m = new Material(lit); AssetDatabase.CreateAsset(m, ap); }
      var c = linear.gamma; c.a = alfa; m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", 0.95f); m.SetFloat("_Metallic", 0f);
      m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 1); m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.One); m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
      m.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One); m.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
      m.SetFloat("_ZWrite", 0); m.SetFloat("_Cull", 2); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.EnableKeyword("_ALPHAPREMULTIPLY_ON");
      m.SetOverrideTag("RenderType", "Transparent"); m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent; m.SetShaderPassEnabled("DepthOnly", false); m.SetShaderPassEnabled("ShadowCaster", false);
      m.enableInstancing = true; EditorUtility.SetDirty(m); return m; }
    var troca = new Dictionary<string, Material> {
      { "T22_Vidro_Poste_compr", Vidro("T22_Vidro_Poste_URP", new Color(0.97f, 0.98f, 1f), 0.05f) },
      { "T22_Vidro_Ambar_compr", Vidro("T22_Vidro_Ambar_URP", new Color(0.4793f, 0.1413f, 0.0116f), 0.55f) } };
    int n = 0;
    foreach (var r in raiz.GetComponentsInChildren<MeshRenderer>(true).Concat(cad.GetComponentsInChildren<MeshRenderer>(true))) {
      var ms = r.sharedMaterials; bool mud = false;
      for (int k = 0; k < ms.Length; k++) if (ms[k] && troca.TryGetValue(ms[k].name, out var nv)) { ms[k] = nv; mud = true; }
      if (mud) { r.sharedMaterials = ms; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; n++; } }
    AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(cena);
    return "renderers trocados=" + n + " salvo=" + EditorSceneManager.SaveScene(cena);
  }
}
