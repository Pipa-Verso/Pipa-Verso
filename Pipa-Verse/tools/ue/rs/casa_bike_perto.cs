// 16/10/2026: leva uma bike da cidade (a mais perto do jogador nascido) para a frente do portão da casa — teste da garagem
using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var b = Object.FindObjectsByType<PipaVerse.Bicicleta>(FindObjectsSortMode.None).OrderBy(x => x.name).FirstOrDefault(); if (b == null) return "sem bike";
  b.Estacionar(new Vector3(-38.6f, 0.16f, 56.6f), PipaVerse.Tri.YawDe(Vector3.left));
  var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); j.Teleportar(new Vector3(-39.7f, 0.16f, 56.4f));
  return "bike " + b.name + " em " + b.transform.position; } }
