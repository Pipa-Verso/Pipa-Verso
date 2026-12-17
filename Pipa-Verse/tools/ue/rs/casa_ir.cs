// 16/10/2026: leva o jogador para a calçada em frente à porta da casa (G131) e mostra onde está a porta
using UnityEngine;
public static class Script { public static string Run() {
  var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var p = GameObject.Find("interativo_casa_entrar");
  j.Teleportar(new Vector3(-38.2f, 0.16f, 58.6f)); j.transform.rotation = Quaternion.LookRotation(Vector3.back);
  return "porta em " + (p ? p.transform.position.ToString() : "?"); } }
