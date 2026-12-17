// 16/10/2026: em Play, leva o jogador para a calçada sul da Vila (perto da câmera da cidade) só para o teste medido — não grava save nem cena
using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play";
  var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); if (j == null) return "sem Jogador";
  var p = new Vector3(4f, 0f, 56.5f);
  var h = Physics.RaycastAll(p + Vector3.up * 5, Vector3.down, 10f, ~((1<<8)|(1<<9)|(1<<13)), QueryTriggerInteraction.Ignore).OrderBy(x => x.distance).FirstOrDefault();
  if (h.collider != null) p.y = h.point.y;
  var cc = j.GetComponent<CharacterController>(); bool on = cc != null && cc.enabled; if (cc) cc.enabled = false;
  j.transform.SetPositionAndRotation(p, Quaternion.Euler(0, 180, 0)); if (cc) cc.enabled = on;
  return $"jogador em {j.transform.position} chão={(h.collider? h.collider.name : "nenhum")} olho={PipaVerse.TrafegoCidade.Olho}";
} }
