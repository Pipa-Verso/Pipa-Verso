// agente EE 05/11: quanto custa o passo do percurso (PercursoMover: raio do chão + Jogador.Teleportar com o CharacterController
// desligado/ligado) — 100 vezes cada, no mesmo lugar (o jogador volta para onde estava). Só medição.
using System.Diagnostics; using System.Reflection; using UnityEngine;
public static class Script { public static string Run() {
  var j = PipaVerse.Jogador.Atual; var p = j.transform.position; var sw = new Stopwatch();
  sw.Start(); for (int i = 0; i < 100; i++) Physics.Raycast(new Vector3(p.x, 80f, p.z), Vector3.down, out var h, 200f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore); sw.Stop(); double raio = sw.Elapsed.TotalMilliseconds / 100;
  var cc = j.GetComponent<CharacterController>();
  sw.Restart(); for (int i = 0; i < 100; i++) { cc.enabled = false; j.transform.position = p; cc.enabled = true; } sw.Stop(); double cc1 = sw.Elapsed.TotalMilliseconds / 100;
  sw.Restart(); for (int i = 0; i < 100; i++) j.Teleportar(p); sw.Stop(); double tel = sw.Elapsed.TotalMilliseconds / 100;
  sw.Restart(); for (int i = 0; i < 100; i++) { j.transform.position = p; Physics.SyncTransforms(); } sw.Stop(); double sync = sw.Elapsed.TotalMilliseconds / 100;
  return $"por chamada: raio do chão {raio:F3} ms | cc off/on {cc1:F3} ms | Teleportar {tel:F3} ms | position+SyncTransforms {sync:F3} ms";
} }
