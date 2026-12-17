using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var arq = "D:/Pipa Verse/Pipa-Verse/tools/malha/unity/tele.txt"; var v = System.IO.File.ReadAllText(arq).Split(',').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
  var p = new Vector3(v[0], v[1], v[2]); if (Physics.Raycast(p + Vector3.up * 60, Vector3.down, out var h, 120f, PipaVerse.Tri.MascaraCenario)) p.y = h.point.y + 0.05f;
  var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); j.Teleportar(p); return "jogador em " + p; } }
