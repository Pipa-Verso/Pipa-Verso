using UnityEngine;
public static class Script { public static string Run(){ var t=typeof(PipaVerse.CombateLinha); var m=t.GetMethod("NoMeio",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static); return "noMeio="+(m!=null); } }
