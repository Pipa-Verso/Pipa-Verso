// o12f: o cachorro do mandado (Cap. 1.2) existe, onde está, e o interativo
using System.Linq; using UnityEngine;
public static class Script { public static string Run() {
  var gos = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t => t.name.ToLower().Contains("mandado") || t.name.Contains("Cachorro_Mandado")).Take(6).Select(t => $"{t.name} ativo={t.gameObject.activeInHierarchy} em {t.position}");
  var it = Object.FindObjectsByType<PipaVerse.Demo.Interativo>(FindObjectsSortMode.None).Where(i => i.name.Contains("cap1_")).Select(i => $"{i.name} ativo={i.ativo} rot={i.rotulo} aoInteragir={(i.aoInteragir != null)} em {i.transform.position}");
  return string.Join(" ; ", gos) + " || " + string.Join(" ; ", it) + " || jogador " + PipaVerse.Jogador.Atual.transform.position; } }
