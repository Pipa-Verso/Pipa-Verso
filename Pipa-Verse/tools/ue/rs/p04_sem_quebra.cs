// P04 (só no teste, no Play, sem gravar): bancos não quebram enquanto a prova empurra os moradores (sistema de quebra do P03)
using UnityEngine;
public static class Script { public static string Run() {
  int n = 0; foreach (var o in Object.FindObjectsByType<PipaVerse.GTA4.ObjetoDeRua>(FindObjectsSortMode.None)) if (o.name.ToLower().Contains("banco")) { o.limiteArrancar = 1e9f; n++; }
  return "bancos sem quebra (só neste Play): " + n; } }
