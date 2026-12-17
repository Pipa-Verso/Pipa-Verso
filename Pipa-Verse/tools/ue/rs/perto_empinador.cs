// 20/10/2026: põe o jogador a 4 m de um empinador (olhando para ele) para foto do lote 8
using UnityEngine;
public static class Script { public static string Run() {
  var e = GameObject.Find("Empinador_Gui"); if (e == null) return "sem Empinador_Gui";
  var jog = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var p = e.transform.position + e.transform.forward * 4f;
  jog.Teleportar(p); jog.transform.rotation = Quaternion.LookRotation(e.transform.position - p); return "perto de " + e.transform.position;
} }
