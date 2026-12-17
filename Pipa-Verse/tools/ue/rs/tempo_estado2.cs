using UnityEngine; using UnityEditor; using System.Linq; public static class Script { public static string Run() { var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var p = j.transform.position;
 var ms = PipaVerse.TrafegoCidade.Instancia.Motoristas.Where(m => m != null).OrderBy(m => (m.pos - p).sqrMagnitude).Take(8);
 return string.Join(" | ", ms.Select(m => $"{m.name} d{(m.pos - p).magnitude:0} v{m.v:0.0} en{m.enabled}/{m.gameObject.activeInHierarchy} x{m.pos.x:0.0},{m.pos.z:0.0}")); } }
