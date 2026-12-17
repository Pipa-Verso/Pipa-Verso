// #7: pares de pedestres da multidão a menos de 0,4 m (atravessando um ao outro), contando só os a menos de 150 m do jogador.
using UnityEngine; using System.Reflection; using System.Collections.Generic; using Unity.Collections;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play";
  var m = PipaVerse.MultidaoCidade.Instancia; var j = Object.FindFirstObjectByType<PipaVerse.Jogador>().transform.position;
  var g = (NativeArray<PipaVerse.MultidaoCidade.Pedestre>)typeof(PipaVerse.MultidaoCidade).GetField("nGente", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(m);
  var celulas = new Dictionary<(int, int), List<int>>(); int n = 0;
  for (int k = 0; k < g.Length; k++) { var p = (Vector3)g[k].pos; if ((p - j).sqrMagnitude > 99999f * 99999f) continue; n++; var c = ((int)Mathf.Floor(p.x / 0.5f), (int)Mathf.Floor(p.z / 0.5f)); if (!celulas.TryGetValue(c, out var l)) celulas[c] = l = new List<int>(); l.Add(k); }
  int pares = 0;
  foreach (var kv in celulas) foreach (int a in kv.Value) for (int dx = -1; dx <= 1; dx++) for (int dz = -1; dz <= 1; dz++) {
    if (!celulas.TryGetValue((kv.Key.Item1 + dx, kv.Key.Item2 + dz), out var l2)) continue;
    foreach (int b in l2) if (b > a && ((Vector3)g[a].pos - (Vector3)g[b].pos).sqrMagnitude < 0.16f) pares++; }
  return $"pedestres na cidade inteira: {n}; pares colados (< 0,4 m): {pares}; cpu {m.MsCpu:F2} ms"; } }
