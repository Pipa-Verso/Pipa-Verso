using UnityEngine; using UnityEditor; using System.Linq; public static class Script { public static string Run() {
 var ms = PipaVerse.TrafegoCidade.Instancia.Motoristas.Where(m => m != null).Take(6);
 return $"ts {Time.timeScale} t {Time.time:0.0} :: " + string.Join(" | ", ms.Select(m => $"{m.name} v{m.v:0.0} s{m.s:0.0} en{m.enabled}/{m.gameObject.activeInHierarchy} x{m.pos.x:0.0},{m.pos.z:0.0}")); } }
