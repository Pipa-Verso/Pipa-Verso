// T1 (teste): ARG "on <nome da criança>" = a IA do Rival pilota a pipa do jogador até a linha dela (Jogo.PilotoTeste); "off" desliga;
// "recolher on|off" = Espaço segurado (Jogo.RecolherSegurandoTeste)
using UnityEngine; using System.Reflection; using System.Collections;
public static class Script { const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
 public static string Run(){ var a="@ARG@".Split(new[]{' '},2);
  if(a[0]=="off"){ PipaVerse.Jogo.PilotoTeste=false; PipaVerse.Jogo.AlvoPilotoTeste=null; return "piloto off"; }
  if(a[0]=="recolher"){ PipaVerse.Jogo.RecolherSegurandoTeste=a[1]=="on"?true:(bool?)null; return "recolher "+a[1]; }
  var j=Object.FindFirstObjectByType<PipaVerse.Jogo>(); var mi=typeof(PipaVerse.Jogo).GetField("missao",F).GetValue(j); var lista=(IList)mi.GetType().GetField("praca_",F).GetValue(mi);
  foreach(var e in lista){ var et=e.GetType(); if((string)et.GetField("nome").GetValue(e)!=a[1]) continue; var k=(PipaVerse.Pipa)et.GetField("kite").GetValue(e);
   PipaVerse.Jogo.AlvoPilotoTeste=k; PipaVerse.Jogo.PilotoTeste=true; return $"piloto on -> {a[1]} {k.state} linha={k.lineLength:F0}"; }
  return "não achei "+a[1]; } }
