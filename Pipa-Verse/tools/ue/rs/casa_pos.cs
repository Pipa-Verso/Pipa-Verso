// 16/10/2026: põe o jogador num ponto da sala da casa (@ARG@ = x,z locais) para testar os interativos
using UnityEngine;
public static class Script { public static string Run() {
  var sala = GameObject.Find("Interiores").transform.Find("Interior_casa"); var a = "@ARG@".Split(';');
  var j = Object.FindFirstObjectByType<PipaVerse.Jogador>(); j.Teleportar(sala.TransformPoint(new Vector3(float.Parse(a[0], System.Globalization.CultureInfo.InvariantCulture), 0.02f, float.Parse(a[1], System.Globalization.CultureInfo.InvariantCulture))));
  return "jogador " + sala.InverseTransformPoint(j.transform.position); } }
