// JJ (06/11/2026): põe o jogador num ponto fixo da calçada (NavMesh mais perto de x;z) virado para yaw (rad) — fotos antes x depois
using UnityEngine; using UnityEngine.AI;
public static class Script { public static string Run() {
  var a = System.IO.File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/agentes_2026-11-06/JJ_entrada/medicoes/ir.txt").Trim().Split(';');
  var ci = System.Globalization.CultureInfo.InvariantCulture;
  float x = float.Parse(a[0], ci), z = float.Parse(a[1], ci), yaw = float.Parse(a[2], ci);
  var bf = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance;
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j == null) return "sem jogo";
  var jog = (PipaVerse.Jogador)typeof(PipaVerse.Jogo).GetField("jogador", bf).GetValue(j);
  var rig = (PipaVerse.CameraRig)typeof(PipaVerse.Jogo).GetField("rig", bf).GetValue(j);
  float y = 0f; if (Physics.Raycast(new Vector3(x, 250f, z), Vector3.down, out var h, 400f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) y = h.point.y;
  var p = new Vector3(x, y, z);
  if (NavMesh.SamplePosition(p, out var nh, 25f, NavMesh.AllAreas)) p = nh.position;
  jog.Teleportar(p + Vector3.up * 0.05f); rig.yaw = yaw; rig.pitch = 0.12f; jog.Virar(yaw);
  return "jogador em " + p.ToString("F2") + " yaw " + yaw; } }
