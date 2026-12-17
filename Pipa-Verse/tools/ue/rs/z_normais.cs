// 05/11/2026 agente Z — SÓ LEITURA: em todos os Z_Rodape da cena, conta vértices com normal ~zero (placa preta).
using UnityEngine; using System.Text; using System.Linq;
public static class Script { public static string Run() { var sb = new StringBuilder(); int tot = 0, ruins = 0;
  foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(m => m.name == "Z_Rodape")) { var n = mf.sharedMesh.normals; int z = n.Count(v => v.sqrMagnitude < 0.25f); tot++; if (z > 0) { ruins++; var t = mf.transform; sb.AppendLine($"{t.parent.parent?.name}/{t.parent.name} zero={z}/{n.Length}"); } }
  return $"rodapes={tot} com_normal_zero={ruins}\n" + sb; } }
