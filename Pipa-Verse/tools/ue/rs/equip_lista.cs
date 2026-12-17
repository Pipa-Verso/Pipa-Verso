// 16/10/2026: lista os cartões da grade aberta (nome + etiqueta)
using System.Reflection; using UnityEngine; using System.Collections.Generic;
public static class Script { public static string Run() {
  var inv = Object.FindFirstObjectByType<PipaVerse.Demo.Inventario>(); var T = typeof(PipaVerse.Demo.Inventario); var F = BindingFlags.Instance | BindingFlags.NonPublic;
  var itens = (List<PipaVerse.Demo.Catalogo.Item>)T.GetMethod("Itens", F).Invoke(inv, null); var s = "";
  for (int i = 0; i < itens.Count; i++) s += i + ":" + itens[i].nome + "; ";
  return s; } }
