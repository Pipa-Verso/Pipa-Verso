// T1 (teste): conduz um cruzamento do jogador com a criança NOME. ARG "parado NOME" = a IA do Rival pilota a pipa do jogador até a
// linha (Jogo.PilotoTeste) e segue pilotando; "recolher NOME" = pilota até cruzar e então solta o piloto e segura Espaço
// (Jogo.RecolherSegurandoTeste) até o corte/guardar; "pegar" = o mesmo que o F perto da pipa caída (pipa.Pegar()).
// Resumo em t1_linha_fatear/vigia/driver_<modo>.txt
using UnityEngine; using UnityEditor; using System.Reflection; using System.Collections;
public static class Script { const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
 static string modo, nome; static double t0, tCruz=-1; static PipaVerse.Pipa alvo, pj; static object comb; static PipaVerse.Jogo j; static string log="";
 public static string Run(){ var a="@ARG@".Split(new[]{' '},2); modo=a[0]; j=Object.FindFirstObjectByType<PipaVerse.Jogo>(); pj=(PipaVerse.Pipa)typeof(PipaVerse.Jogo).GetField("pipa",F).GetValue(j);
  if(modo=="pegar"){ pj.Pegar(); return "pegou: "+pj.state; }
  nome=a[1]; var mi=typeof(PipaVerse.Jogo).GetField("missao",F).GetValue(j); comb=mi.GetType().GetField("combate",F).GetValue(mi); var lista=(IList)mi.GetType().GetField("praca_",F).GetValue(mi);
  alvo=null; foreach(var e in lista){ var et=e.GetType(); if((string)et.GetField("nome").GetValue(e)==nome) alvo=(PipaVerse.Pipa)et.GetField("kite").GetValue(e); }
  if(alvo==null) return "não achei "+nome; PipaVerse.Jogo.AlvoPilotoTeste=alvo; PipaVerse.Jogo.PilotoTeste=true; t0=EditorApplication.timeSinceStartup; tCruz=-1; log=$"{modo} contra {nome}\n";
  EditorApplication.update-=U; EditorApplication.update+=U; return "driver "+modo+" -> "+nome; }
 static bool Cruzado(){ var cr=(IDictionary)comb.GetType().GetField("cruzados",F).GetValue(comb); foreach(var c in cr.Values){ var ct=c.GetType(); var top=ct.GetField("top").GetValue(c); var b=ct.GetField("baixo").GetValue(c); if(top==pj||b==pj) return true; } return false; }
 static void U(){ double t=EditorApplication.timeSinceStartup-t0; if(!Application.isPlaying){ EditorApplication.update-=U; return; }
  bool cz=Cruzado();
  if(cz&&tCruz<0){ tCruz=t; log+=$"cruzou em t={t:F1}s alt_j={pj.position.y:F1} alt_o={alvo.position.y:F1}\n"; if(modo=="recolher"){ PipaVerse.Jogo.PilotoTeste=false; PipaVerse.Jogo.RecolherSegurandoTeste=true; } }
  bool fim = (tCruz>=0 && !cz) || t>90;
  if(fim){ PipaVerse.Jogo.PilotoTeste=false; PipaVerse.Jogo.AlvoPilotoTeste=null; PipaVerse.Jogo.RecolherSegurandoTeste=null; EditorApplication.update-=U;
   log+=$"fim t={t:F1}s cruzado_por={(tCruz>=0?t-tCruz:-1):F1}s jogador={pj.state} alt_j={pj.position.y:F1} outro={alvo.state} alt_o={alvo.position.y:F1}\n";
   System.IO.File.AppendAllText("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-12-12b/t1_linha_fatear/vigia/driver_"+modo+".txt", log+"\n"); } } }
