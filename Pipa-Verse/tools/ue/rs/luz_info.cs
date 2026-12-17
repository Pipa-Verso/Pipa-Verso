using UnityEngine; using UnityEngine.Rendering; using System.Linq; using System.Text;
public static class Script { public static string Run() { var sb = new StringBuilder();
  foreach (var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l => l.type == LightType.Directional)) sb.Append($"SOL {l.name} int {l.intensity} cor {l.color} temp {l.colorTemperature} rot {l.transform.eulerAngles} sombras {l.shadows} | ");
  sb.Append($"luzes pontuais/spot: {Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Count(l => l.type != LightType.Directional)} | ");
  sb.Append($"sky {(RenderSettings.skybox ? RenderSettings.skybox.name + "/" + RenderSettings.skybox.shader.name : "null")} ambiente {RenderSettings.ambientMode} int {RenderSettings.ambientIntensity} skyCol {RenderSettings.ambientSkyColor} névoa {RenderSettings.fog} {RenderSettings.fogColor} refl {RenderSettings.defaultReflectionMode} | ");
  foreach (var v in Object.FindObjectsByType<Volume>(FindObjectsSortMode.None)) sb.Append($"VOL {v.name} global {v.isGlobal} perfil {(v.sharedProfile ? v.sharedProfile.name + ": " + string.Join(",", v.sharedProfile.components.Select(c => c.GetType().Name)) : "-")} | ");
  sb.Append("cena " + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
  return sb.ToString().Replace("\"", "'"); } }
