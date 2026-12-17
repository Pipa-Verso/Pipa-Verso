using UnityEditor; public static class Script { public static string Run() {
  var p = "Packages/com.genies.avatar-sdk.client/Internal/Shaders/Runtime/Resources/MegaHair_P.shadergraph";
  AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceUpdate); var sh = AssetDatabase.LoadAssetAtPath<UnityEngine.Shader>(p);
  return "reimportado: " + (sh != null ? sh.name + " erros " + ShaderUtil.GetShaderMessageCount(sh) : "null"); } }
