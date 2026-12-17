// T33: põe o jogador numa rua aberta (ponto usado por outros testes) para andar/correr e pular sem parede
using UnityEngine;
public static class Script { public static string Run() {
  var j = PipaVerse.Jogador.Atual; if (j == null) return "sem jogador";
  var p = new Vector3(-39.7f, 30f, 56.4f);
  if (Physics.Raycast(p, Vector3.down, out var h, 60f, ~0, QueryTriggerInteraction.Ignore)) p = h.point + Vector3.up * 0.05f; else p.y = 0.16f;
  j.Teleportar(p); PipaVerse.Jogo.DirTeste = null;
  var rig = Object.FindFirstObjectByType<PipaVerse.CameraRig>(); if (rig != null) rig.primeiraPessoa = false;
  return $"pos={p} chao={h.collider?.name} 1p={rig?.primeiraPessoa}";
} }
