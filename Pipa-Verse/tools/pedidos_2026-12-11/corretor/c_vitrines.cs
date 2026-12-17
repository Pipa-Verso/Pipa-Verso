// Pedido 11/12 item 10: onde estão as vitrines (Vitrines_vidro*) — prédio, centro, tamanho, materiais agora
using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  return string.Join(" | ", Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(r => r.name.StartsWith("Vitrines_vidro")).Select(r => $"{r.transform.parent?.name}/{r.name} c={r.bounds.center:F1} s={r.bounds.size:F1} m={string.Join(",", r.sharedMaterials.Select(m => m ? m.name : "-"))} on={r.enabled}")); } }
