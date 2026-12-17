using UnityEngine; using System.Linq;
public static class Script { public static string Run() { var ms = Resources.FindObjectsOfTypeAll<Material>().Where(m => m.name.StartsWith("Meio_fio") || m.name == "Rua_Calcada" || m.name.StartsWith("Concreto_claro") || m.name.StartsWith("Passeio_concreto")).GroupBy(m => m.name).Select(g => g.First());
  return string.Join(" | ", ms.Select(m => m.name + " cor=" + (m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor").ToString("F2") : "-") + " tex=" + (m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") ? m.GetTexture("_BaseMap").name : "-"))); } }
