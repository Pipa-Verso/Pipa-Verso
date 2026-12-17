// 16/10/2026: põe o jogador num ponto da casa olhando para uma direção (@ARG@ = x;z;dx;dz locais)
using System.Reflection; using UnityEngine;
public static class Script { public static string Run() {
  var a = "@ARG@".Split(';'); float F(int i) => float.Parse(a[i], System.Globalization.CultureInfo.InvariantCulture);
  var sala = GameObject.Find("Interiores").transform.Find("Interior_casa"); var j = Object.FindFirstObjectByType<PipaVerse.Jogo>();
  var T = typeof(PipaVerse.Jogo); var BF = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  T.GetMethod("PorNaCasa", BF).Invoke(j, new object[] { sala.TransformPoint(new Vector3(F(0), 0.02f, F(1))), new Vector3(F(2), 0, F(3)).normalized });
  return "ok"; } }
