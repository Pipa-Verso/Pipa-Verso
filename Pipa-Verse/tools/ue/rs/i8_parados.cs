// 11/11/2026 (item 8): por que o pedestre está parado — estado do agente (caminho, isStopped, pathPending), agenda, montado
using System.Collections.Generic; using System.Linq; using UnityEngine; using UnityEngine.AI;
public static class Script { public static string Run() { if (!Application.isPlaying) return "fora do Play";
  var h = new Dictionary<string, int>(); var ex = new List<string>();
  foreach (var nav in Object.FindObjectsByType<PipaVerse.NavegacaoNpc>(FindObjectsSortMode.None)) { var ag = nav.GetComponent<NavMeshAgent>(); if (ag == null || !ag.enabled || ag.velocity.magnitude > 0.2f) continue;
    if (nav.GetComponent<PipaVerse.GTA4.ControleMorador.Recolhido>() != null) continue;
    var agd = nav.GetComponent<PipaVerse.AgendaNpc>(); var av = nav.GetComponent<PipaVerse.Avatares.AvatarJogador>();
    string k = $"{(agd != null && agd.enabled ? agd.Descricao.Split(' ')[0] + agd.Descricao.Split(' ')[1] : "semAgenda")} stop={ag.isStopped} path={ag.pathStatus} pend={ag.pathPending} temCaminho={ag.hasPath} trav={nav.NaTravessia} mont={(av != null && av.Raiz != null)}";
    h[k] = h.TryGetValue(k, out var x) ? x + 1 : 1;
    if (ex.Count < 8 && !ag.isStopped) ex.Add($"{nav.name}@{nav.transform.position:F1} dest={ag.destination:F1} rest={ag.remainingDistance:F1} {k}"); }
  return string.Join(" ;; ", h.OrderByDescending(x => x.Value).Select(x => x.Value + "x " + x.Key)) + " ;; EX " + string.Join(" ;; ", ex); } }
