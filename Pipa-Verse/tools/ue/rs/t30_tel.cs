// 29/10 T30 (Play): põe o jogador no chão em (x,z) (raio de cima, ignora jogador/NPC). @ARG@ = "x;z"
using UnityEngine;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play"; var I = System.Globalization.CultureInfo.InvariantCulture;
  var a = "@ARG@".Split(';'); float x = float.Parse(a[0], I), z = float.Parse(a[1], I); var jog = Object.FindFirstObjectByType<PipaVerse.Jogador>();
  int mask = ~((1<<8)|(1<<9)|(1<<10)|(1<<11)|(1<<12)); float y = 0.2f;
  if (Physics.Raycast(new Vector3(x, 120f, z), Vector3.down, out var h, 200f, mask, QueryTriggerInteraction.Ignore)) y = h.point.y + 0.05f;
  jog.Teleportar(new Vector3(x, y, z)); return $"jogador em ({x:F1};{y:F2};{z:F1}) sobre {(h.collider ? h.collider.name : "-")}"; } }
