using UnityEngine; using System.Reflection;
public static class Script { public static string Run() { const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
  var c = Object.FindFirstObjectByType<PipaVerse.Historia.CampoTextoUI>(); if (!c || !c.Ativo) return "campo fechado";
  var campo = (UnityEngine.UI.InputField)typeof(PipaVerse.Historia.CampoTextoUI).GetField("campo", F).GetValue(c);
  campo.text = "Relâmpago"; typeof(PipaVerse.Historia.CampoTextoUI).GetMethod("Confirmar", F).Invoke(c, null); return "nome: Relâmpago"; } }
