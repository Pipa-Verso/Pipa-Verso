// T09 (21/10) só leitura: câmera do jogo, volume global, sol, ambiente, material dos canteiros
using UnityEngine; using UnityEditor; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal; using System.Text; using System.Linq;
public static class Script { public static string Run() {
  var sb = new StringBuilder();
  foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
    var d = c.GetComponent<UniversalAdditionalCameraData>();
    sb.AppendLine($"cam {AnimationUtility.CalculateTransformPath(c.transform,null)} ativo={c.gameObject.activeInHierarchy} fov={c.fieldOfView} post={(d?d.renderPostProcessing:false)} aa={(d?d.antialiasing.ToString():"-")} hdr={c.allowHDR}");
  }
  foreach (var v in Object.FindObjectsByType<Volume>(FindObjectsInactive.Include, FindObjectsSortMode.None)) {
    sb.AppendLine($"volume {v.name} global={v.isGlobal} prof={(v.sharedProfile?AssetDatabase.GetAssetPath(v.sharedProfile):"-")}");
    if (v.sharedProfile) foreach (var c in v.sharedProfile.components) {
      sb.Append($"   {c.GetType().Name} on={c.active}:");
      foreach (var p in c.parameters) if (p.overrideState) sb.Append($" {p.GetType().Name.Replace("Parameter","")}={p.GetType().GetProperty("value")?.GetValue(p)}");
      sb.AppendLine(); }
  }
  var sol = RenderSettings.sun; sb.AppendLine($"sol {(sol?sol.name:"-")} cor={(sol?sol.color.ToString():"")} int={(sol?sol.intensity:0)} rot={(sol?sol.transform.eulerAngles.ToString():"")} sombra={(sol?sol.shadows.ToString():"")}");
  sb.AppendLine($"amb mode={RenderSettings.ambientMode} sky={RenderSettings.ambientSkyColor} eq={RenderSettings.ambientEquatorColor} gr={RenderSettings.ambientGroundColor} int={RenderSettings.ambientIntensity} fog={RenderSettings.fog} {RenderSettings.fogMode} {RenderSettings.fogColor} {RenderSettings.fogStartDistance}-{RenderSettings.fogEndDistance} skybox={(RenderSettings.skybox?RenderSettings.skybox.name:"-")}");
  foreach (var m in AssetDatabase.FindAssets("Grama_canteiro t:Material").Select(AssetDatabase.GUIDToAssetPath)) {
    var mat = AssetDatabase.LoadAssetAtPath<Material>(m); sb.AppendLine($"mat {m} shader={mat.shader.name}");
    foreach (var p in mat.GetTexturePropertyNames()) { var t = mat.GetTexture(p); if (t) sb.AppendLine($"   {p}={AssetDatabase.GetAssetPath(t)} st={mat.GetTextureScale(p)}"); }
    if (mat.HasProperty("_BaseColor")) sb.AppendLine($"   cor={mat.GetColor("_BaseColor")}");
  }
  var g = GameObject.Find("ReeloCityBairros/Bairro_LajeNova/Vegetacao_Chao_G1"); sb.AppendLine("G1 obj: " + (g? "existe":"nao"));
  return sb.ToString();
}}
