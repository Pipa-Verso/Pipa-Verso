// Levantamento de objetos que viram "lugares de atividade": conta por palavra no nome (só lê).
using UnityEngine; using System.Linq; using System.Collections.Generic;
public static class Script { public static string Run() {
  string[] chaves = { "banco", "bench", "ponto", "abrigo", "parada", "mesa", "porta", "door", "vitrine", "balcao", "balcão", "lixeira", "escada", "mureta", "murinho", "quiosque", "barraca", "carrinho", "orelhao", "campinho", "gol", "amarelinha", "parquinho", "brinquedo", "balanco", "gangorra", "arquibancada", "fonte", "estatua", "caixa_agua", "poste" };
  var cont = new Dictionary<string, List<string>>();
  foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)) { var n = t.name.ToLower();
    foreach (var k in chaves) if (n.Contains(k)) { if (!cont.TryGetValue(k, out var l)) cont[k] = l = new List<string>(); if (l.Count < 400) l.Add(t.name); break; } }
  return string.Join(" | ", cont.OrderByDescending(kv => kv.Value.Count).Select(kv => $"{kv.Key}: {kv.Value.Count} ex: {string.Join(", ", kv.Value.Distinct().Take(5))}")); } }
