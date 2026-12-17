// T19 só leitura: shader e propriedades de cor dos materiais do carretel segurado e do Carretel_Vazio
using UnityEngine;
public static class Script { public static string Run() { var s = "";
  foreach (var n in new[] { "Lojas/segurar_carretel_na_mao", "Lojas/Carretel_Vazio" }) { var p = Resources.Load<GameObject>(n);
    foreach (var r in p.GetComponentsInChildren<Renderer>(true)) foreach (var m in r.sharedMaterials) { if (!m) continue; s += $"{n}/{r.name}: {m.name} shader={m.shader.name} props=";
      for (int i = 0; i < m.shader.GetPropertyCount(); i++) { var t = m.shader.GetPropertyType(i); if (t == UnityEngine.Rendering.ShaderPropertyType.Color || t == UnityEngine.Rendering.ShaderPropertyType.Float || t == UnityEngine.Rendering.ShaderPropertyType.Range) s += m.shader.GetPropertyName(i) + ","; } s += "\n"; } }
  return s; } }
