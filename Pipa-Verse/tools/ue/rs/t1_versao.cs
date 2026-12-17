using UnityEngine;
public static class Script { public static string Run(){ var f=typeof(PipaVerse.CombateLinha).GetField("distEmpurrar"); return "novo="+(f!=null)+" seg="+new PipaVerse.AjustesCorteLinha().tempoMaxSeguranca; } }
