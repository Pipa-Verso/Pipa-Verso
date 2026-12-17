using UnityEngine;
public static class Script { public static string Run() {
  var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); var sk = j.GetComponent<PipaVerse.Skate>(); if (sk.Ativo) sk.Desmontar();
  // Bairro_Praca/Pista_skate: posição pelo marcador de setor? usa a posição gravada na cena (abaixo, 676f, 1.5f, 80f)
  j.Teleportar(new Vector3(676f, 1.5f, 80f)); return "tp " + j.transform.position; } }
