using UnityEngine;
public static class Script { public static string Run() {
  var ps = new[] { new Vector3(397.6f,0.3f,338.6f), new Vector3(396.9f,0.3f,337.7f), new Vector3(358f,0.3f,342.9f), new Vector3(381.2f,0.3f,361.8f), new Vector3(357.6f,0.3f,363.4f), new Vector3(384.9f,0.2f,322f) };
  string s = ""; foreach (var p in ps) s += $"{p.x:F0},{p.z:F0}={PipaVerse.PovoarCidade.Cercado(p)}; "; return s; } }
