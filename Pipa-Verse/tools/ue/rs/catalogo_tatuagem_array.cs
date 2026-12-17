// _Tattoos do MegaSkin é Texture2DArray (no Genies era uma RenderTexture de matriz): troca a textura 2D transparente por uma
// matriz transparente em todos os materiais do catálogo (alta e baixa). Sem isso o Unity reclama e deixa a propriedade vazia.
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  const string caminho = "Assets/PipaVerse/AvatarProprio/Texturas/transparente_matriz.asset";
  var arr = AssetDatabase.LoadAssetAtPath<Texture2DArray>(caminho);
  if (!arr) {
    arr = new Texture2DArray(4, 4, 1, TextureFormat.RGBA32, false, true) { name = "transparente_matriz" };
    arr.SetPixels32(Enumerable.Repeat(new Color32(0, 0, 0, 0), 16).ToArray(), 0); arr.Apply(false, false);
    AssetDatabase.CreateAsset(arr, caminho);
  }
  int n = 0, m = 0;
  foreach (var g in AssetDatabase.FindAssets("t:Material", new[] { "Assets/PipaVerse/AvatarProprio" })) {
    var mat = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g)); if (!mat || !mat.shader) continue; m++;
    var sh = mat.shader; bool mudou = false;
    for (int i = 0; i < sh.GetPropertyCount(); i++) {
      if (sh.GetPropertyType(i) != UnityEngine.Rendering.ShaderPropertyType.Texture) continue;
      if (sh.GetPropertyTextureDimension(i) != UnityEngine.Rendering.TextureDimension.Tex2DArray) continue;
      var nome = sh.GetPropertyName(i); var t = mat.GetTexture(nome);
      // propriedades unity_* (lightmaps, máscaras de sombra) são do próprio Unity: ficam vazias
      if (nome.StartsWith("unity_")) { if (t != null) { mat.SetTexture(nome, null); mudou = true; } continue; }
      if (t is Texture2DArray) continue;
      mat.SetTexture(nome, arr); mudou = true;
    }
    if (mudou) { EditorUtility.SetDirty(mat); n++; }
  }
  AssetDatabase.SaveAssets();
  return $"{n} de {m} materiais com a matriz transparente";
} }
