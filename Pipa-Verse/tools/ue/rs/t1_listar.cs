// T1: lista as crianças da Missao (nome, grupo, estado da pipa, posto) e onde está o jogador — só leitura
using UnityEngine; using System.Reflection; using System.Collections;
public static class Script { const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
 public static string Run(){ var j=Object.FindFirstObjectByType<PipaVerse.Jogo>(); var t=typeof(PipaVerse.Jogo); var jog=(PipaVerse.Jogador)t.GetField("jogador",F).GetValue(j);
  var mi=t.GetField("missao",F).GetValue(j); var lista=(IList)mi.GetType().GetField("praca_",F).GetValue(mi); string s=$"jogador {jog.Posicao} n={lista.Count}\n"; int voando=0;
  var cont=new System.Collections.Generic.Dictionary<string,int>();
  foreach(var e in lista){ var et=e.GetType(); var k=(PipaVerse.Pipa)et.GetField("kite").GetValue(e); int g=(int)et.GetField("grupo").GetValue(e); var po=(Vector3)et.GetField("posto").GetValue(e);
   string key=$"g{g} {k.state}"; cont[key]=cont.TryGetValue(key,out var c)?c+1:1; if(k.state==PipaVerse.EstadoPipa.Voando){ voando++; if(voando<=8) s+=$"{et.GetField("nome").GetValue(e)} g={g} posto={po} pipa={k.position} linha={k.lineLength:F0}\n"; } }
  foreach(var kv in cont) s+=kv.Key+"="+kv.Value+" "; return s.Replace("\"","'"); } }
