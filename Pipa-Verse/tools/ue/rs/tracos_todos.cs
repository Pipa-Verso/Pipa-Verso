// Põe todos os controles visíveis da criação no valor de Temp/tracos_valor.txt (ex.: 1, -1, 0).
using System.Linq; using UnityEngine; using UnityEngine.UI;
public static class Script { public static string Run() {
  float v = System.IO.File.Exists("Temp/tracos_valor.txt") ? float.Parse(System.IO.File.ReadAllText("Temp/tracos_valor.txt").Trim(), System.Globalization.CultureInfo.InvariantCulture) : 0f;
  var sls = Object.FindObjectsByType<Slider>(FindObjectsSortMode.None).Where(s => s.name == "deslizante" && s.isActiveAndEnabled).ToList();
  foreach (var s in sls) s.value = v; return $"{sls.Count} controles = {v}"; } }
