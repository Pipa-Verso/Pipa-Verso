// 16/10/2026: em Play — leva o jogador para a frente de uma placa PARE (na rua, 9 m antes dela, olhando para ela), para o print
using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var raiz = GameObject.Find("PlacasTransito_GTA4"); if (raiz == null) return "sem placas";
  var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); if (j == null) return "sem jogador";
  Transform alvo = null; foreach (Transform t in raiz) if (t.name == "R-1" && Mathf.Abs(t.position.x - 340f) < 60f && Mathf.Abs(t.position.z - 330f) < 60f) { alvo = t; break; }
  if (alvo == null) alvo = raiz.Cast<Transform>().First(t => t.name == "R-1");
  var p = alvo.position + alvo.forward * 7f + alvo.right * 2.5f; p.y = alvo.position.y + 0.05f;
  if (Physics.Raycast(p + Vector3.up * 5f, Vector3.down, out var h, 20f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) p.y = h.point.y;
  var cc = j.GetComponent<CharacterController>(); bool on = cc && cc.enabled; if (cc) cc.enabled = false;
  var olhar = alvo.position - p; olhar.y = 0; j.transform.SetPositionAndRotation(p, Quaternion.LookRotation(olhar)); if (cc) cc.enabled = on;
  return $"jogador em {p} olhando a placa em {alvo.position} (câmera {Camera.main.transform.position})";
} }
