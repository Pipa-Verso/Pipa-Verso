using UnityEngine;
public static class Script { public static string Run(){ return "trecho="+(System.Type.GetType("PipaVerse.TrechoLinha, Assembly-CSharp")!=null)+" cruzando="+(typeof(PipaVerse.CombateLinha).GetMethod("Cruzando")!=null)+" segurando="+(typeof(PipaVerse.Entrada).GetField("SegurandoLinha")!=null); } }
