using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  var l = new List<string>(); var cont = new Dictionary<string,int>();
  foreach (var ab in Object.FindObjectsByType<PipaVerse.AberturasInstanciadas>(FindObjectsSortMode.None)) {
    var b = ab.Dados.bytes; int p = 0;
    for (int q = 0; q < ab.Pecas.Length && p < b.Length; q++) { int n = System.BitConverter.ToInt32(b, p); p += 4;
      for (int i = 0; i < n; i++) { var pos = new Vector3(System.BitConverter.ToSingle(b, p + 12), System.BitConverter.ToSingle(b, p + 28), System.BitConverter.ToSingle(b, p + 44)); p += 64;
        if (pos.x > 0 && pos.x < 100 && pos.z > 290 && pos.z < 320) { var k = ab.name + ":" + (ab.Pecas[q].Perto ? ab.Pecas[q].Perto.name : "-"); cont[k] = cont.TryGetValue(k, out var v) ? v+1 : 1; if (k.ToLower().Contains("arv") || k.ToLower().Contains("plant") || k.ToLower().Contains("veg")) l.Add(k + pos.ToString("F1")); } } } }
  return string.Join(" ## ", cont.OrderByDescending(x=>x.Value).Take(40).Select(x=>x.Value+"x "+x.Key)) + " ## ARV: " + string.Join(" ## ", l.Take(40)); } }
