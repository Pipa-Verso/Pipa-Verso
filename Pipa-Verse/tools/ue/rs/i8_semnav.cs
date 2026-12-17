// 11/11/2026 (item 8): quem é pedestre e NÃO tem NavMeshAgent ligado — montado? distância do jogador, rota, como anda; e quem está no alto
using System.Collections.Generic; using System.Linq; using UnityEngine; using UnityEngine.AI;
public static class Script { public static string Run() {
  if (!Application.isPlaying) return "fora do Play";
  var j = PipaVerse.Jogador.Atual; var pj = j != null ? j.Posicao : Vector3.zero;
  var l = new List<string>(); int n = 0, mont = 0, cc = 0, nmPerto = 0; var dist = new List<float>();
  foreach (var m in Object.FindObjectsByType<PipaVerse.Morador>(FindObjectsSortMode.None)) {
    if (m.info == null || m.info.kind != "pedestre") continue;
    var ag = m.GetComponent<NavMeshAgent>(); if (ag != null && ag.enabled) continue;
    if (m.GetComponent<PipaVerse.GTA4.ControleMorador.Recolhido>() != null) continue;
    n++; var av = m.GetComponent<PipaVerse.Avatares.AvatarJogador>(); bool mo = av != null && av.Raiz != null; if (mo) mont++;
    var c = m.GetComponent<CharacterController>(); if (c != null && c.enabled) cc++;
    var p = m.transform.position; float d = Vector3.Distance(p, pj); dist.Add(d);
    bool nmp = NavMesh.SamplePosition(p, out var h, 2f, NavMesh.AllAreas); if (nmp) nmPerto++;
    if (l.Count < 15) l.Add($"{m.name}@{p:F1} d={d:F0} montado={mo} cc={(c != null && c.enabled)} nav={(m.GetComponent<PipaVerse.NavegacaoNpc>() != null)} rota={m.info.rota?.Count} navmesh2m={nmp} visivel={(m.GetComponentInChildren<Renderer>() is Renderer r && r.enabled && r.isVisible)}");
  }
  dist.Sort();
  return $"pedestres sem agente: {n} | montados {mont} | CharacterController ligado {cc} | com NavMesh a 2 m {nmPerto} | dist do jogador min {(dist.Count > 0 ? dist[0] : 0):F0} mediana {(dist.Count > 0 ? dist[dist.Count / 2] : 0):F0}\n" + string.Join("\n", l); } }
