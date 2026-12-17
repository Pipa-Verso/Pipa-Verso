using System.Collections;
using System.Reflection;
using System.Text;
using UnityEngine;
public static class Script {
 const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
 public static string Run(){
  var j=Object.FindFirstObjectByType<PipaVerse.Jogo>(); if(j==null)return "sem Jogo";
  if(j.gameObject.scene.name!="ReeloCity")return "cena incorreta: "+j.gameObject.scene.name;
  var t=typeof(PipaVerse.Jogo); var jog=(PipaVerse.Jogador)t.GetField("jogador",F).GetValue(j);
  var mi=t.GetField("missao",F).GetValue(j); if(mi==null)return "sem missao";
  var lista=(IList)mi.GetType().GetField("praca_",F).GetValue(mi); var sb=new StringBuilder();
  sb.AppendLine($"scene=ReeloCity fase={mi.GetType().GetField("fase",F).GetValue(mi)} player={jog.Posicao} npcs={lista.Count}");
  foreach(var e in lista){var et=e.GetType(); var n=et.GetField("nome",F).GetValue(e); var k=(PipaVerse.Pipa)et.GetField("kite",F).GetValue(e); var p=k!=null?k.position:Vector3.zero; sb.AppendLine($"{n} state={k?.state} pos={p} d={(k!=null?Vector3.Distance(p,jog.Posicao):0):F1}");}
  return sb.ToString();
 }
}
