using System.Collections;
using System.Reflection;
using System.Text;
using UnityEngine;
public static class Script {
 const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
 public static string Run(){
  var j=Object.FindFirstObjectByType<PipaVerse.Jogo>(); if(j==null||j.gameObject.scene.name!="ReeloCity") return "scene guard fail";
  var t=typeof(PipaVerse.Jogo); var jog=(PipaVerse.Jogador)t.GetField("jogador",F).GetValue(j);
  var mi=t.GetField("missao",F).GetValue(j); var li=(IList)mi.GetType().GetField("praca_",F).GetValue(mi); var sb=new StringBuilder(); int n=0;
  foreach(var e in li){var et=e.GetType(); int g=(int)et.GetField("grupo",F).GetValue(e); if(g!=0) continue; var k=(PipaVerse.Pipa)et.GetField("kite",F).GetValue(e); var a=(Vector3)typeof(PipaVerse.Pipa).GetField("anchor",F).GetValue(k); sb.AppendLine($"{et.GetField("nome",F).GetValue(e)} {k.state} pos={k.position} anchor={a} L={k.lineLength:F1} d={Vector3.Distance(k.position,jog.Posicao):F1}"); n++; }
  return $"scene=ReeloCity pos={jog.Posicao} grupo0={n}\n"+sb.ToString();
 }
}