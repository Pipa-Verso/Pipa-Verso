using System.Linq; using System.Reflection; using UnityEngine;
// 21/10/2026: mede o mandado (pipa), o cão e o feixe do GPS no Play
public static class Script { public static string Run() {
  const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public; var T = typeof(PipaVerse.Jogo);
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j == null) return "sem jogo";
  var est = (PipaVerse.Demo.EstadoDemo)T.GetField("estado", F).GetValue(j); var c = est.campanha;
  var jog = (PipaVerse.Jogador)T.GetField("jogador", F).GetValue(j);
  string Ch(Vector3 p) => PipaVerse.ChaoAlcancavel.ChaoMaisBaixo(p.x, p.z, p.y + 3f, out var g) ? (p.y - g.y).ToString("F2") : "?";
  var s = $"{c.missao}/{c.passo} jog={jog.Posicao:F1}";
  var pipa = GameObject.Find("Mandado"); if (pipa) { var r = pipa.GetComponentInChildren<Renderer>(); s += $" | pipa={pipa.transform.position:F1} acimaChao={Ch(pipa.transform.position)} vis={(r ? r.enabled && pipa.activeInHierarchy : false)} pai={(pipa.transform.parent ? pipa.transform.parent.name : "-")} boca={(pipa.GetComponent<PipaVerse.Demo.PipaNaBoca>() != null)}"; }
  var cao = GameObject.Find("Cachorro_Mandado"); if (cao) s += $" | cao={cao.transform.position:F1} acimaChao={Ch(cao.transform.position)} ativo={cao.activeInHierarchy} chao={(Physics.Raycast(cao.transform.position + Vector3.up, Vector3.down, out var hc, 3f, PipaVerse.Tri.MascaraCenario, QueryTriggerInteraction.Ignore) ? hc.collider.name : "nada")}";
  var b = GameObject.FindObjectsByType<Transform>(FindObjectsSortMode.None).FirstOrDefault(t => t.name.Contains("Beacon") && t.gameObject.activeInHierarchy);
  if (b) s += $" | feixe={b.position:F1}";
  return s; } }
