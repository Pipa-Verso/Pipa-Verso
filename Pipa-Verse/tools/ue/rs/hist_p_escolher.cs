using System.Reflection; using UnityEngine;
public static class Script { const string ARG = "@ARG@"; public static string Run() {
  var e = Object.FindFirstObjectByType<PipaVerse.Historia.EscolhaUI>(); if (e == null || !e.Ativa) return "sem escolha aberta";
  typeof(PipaVerse.Historia.EscolhaUI).GetMethod("Escolher", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(e, new object[] { int.Parse(ARG) }); return "escolheu " + ARG; } }
