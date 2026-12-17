using UnityEngine; using UnityEditor; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  var l = new List<string>(); int tot = 0;
  foreach (var f in Object.FindObjectsByType<PipaVerse.FlorestaReelo>(FindObjectsSortMode.None)) {
    var b = f.Matrizes.bytes; int p = 0;
    for (int q = 0; q < f.Modelos.Length; q++) { int n = System.BitConverter.ToInt32(b, p); p += 4;
      for (int i = 0; i < n; i++) { var pos = new Vector3(System.BitConverter.ToSingle(b, p + 12), System.BitConverter.ToSingle(b, p + 28), System.BitConverter.ToSingle(b, p + 44)); p += 64;
        if (pos.x > -180 && pos.x < 150 && pos.z > 210 && pos.z < 440) { tot++; if (l.Count < 60) l.Add(f.Modelos[q].Perto.name + pos.ToString("F1")); } } } }
  return tot + " ## " + string.Join(" ## ", l); } }
