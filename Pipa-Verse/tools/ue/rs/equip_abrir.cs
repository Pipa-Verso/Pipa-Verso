// 16/10/2026: abre a bag ("bag"), a loja de pipas ("pipas") ou o baú da casa ("bau") para o teste visual
using System.Reflection; using UnityEngine;
public static class Script { public static string Run() {
  var j = Object.FindFirstObjectByType<PipaVerse.Jogo>(); if (j == null) return "sem jogo";
  var inv = (PipaVerse.Demo.Inventario)typeof(PipaVerse.Jogo).GetField("inventario", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).GetValue(j);
  string a = "@ARG@"; if (inv.Aberto) inv.Fechar(); inv.modoCena = false; inv.Abrir(a == "bag" ? null : a); return "aberto " + a; } }
