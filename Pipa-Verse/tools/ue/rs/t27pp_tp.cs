// T27 (23/11): leva o jogador para um ponto aberto (ARG = "x z yawGraus"), no chão medido por raio, para empinar longe da fiação
using UnityEngine;
public static class Script { const string ARG = "@ARG@"; public static string Run() {
  var a = ARG.Split(' '); var ci = System.Globalization.CultureInfo.InvariantCulture;
  float x = float.Parse(a[0], ci), z = float.Parse(a[1], ci);
  var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); float y = 0f;
  if (Physics.Raycast(new Vector3(x, 200f, z), Vector3.down, out var h, 400f, ~0, QueryTriggerInteraction.Ignore)) y = h.point.y;
  j.Teleportar(new Vector3(x, y + 0.1f, z));
  return $"tp {j.transform.position} chao={h.collider?.name}"; } }
