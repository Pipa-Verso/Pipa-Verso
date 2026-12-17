// T1: para cada criança voando, se o jogador corta ela e ela corta o jogador (CombateLinha.Corta), níveis e flags; linhaMinCorte
using UnityEngine; using System.Reflection; using System.Collections;
public static class Script { const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
 public static string Run(){ var j=Object.FindFirstObjectByType<PipaVerse.Jogo>(); var pj=(PipaVerse.Pipa)typeof(PipaVerse.Jogo).GetField("pipa",F).GetValue(j);
  var mi=typeof(PipaVerse.Jogo).GetField("missao",F).GetValue(j); var comb=mi.GetType().GetField("combate",F).GetValue(mi); var corta=comb.GetType().GetMethod("Corta",F);
  var lista=(IList)mi.GetType().GetField("praca_",F).GetValue(mi); string s=$"jog niv={pj.nivelLinha} cut={pj.canCutLines} beCut={pj.canBeCut} min={PipaVerse.AjustesCorteLinha.Atual.linhaMinCorte}\n"; int n=0, nenhum=0;
  foreach(var e in lista){ var et=e.GetType(); var k=(PipaVerse.Pipa)et.GetField("kite").GetValue(e); if(k.state!=PipaVerse.EstadoPipa.Voando) continue; n++;
   bool a=(bool)corta.Invoke(comb,new object[]{pj,k}), b=(bool)corta.Invoke(comb,new object[]{k,pj}); if(!a&&!b) nenhum++;
   if(n<=6||(!a&&!b)) s+=$"{et.GetField("nome").GetValue(e)} niv={k.nivelLinha} cut={k.canCutLines} beCut={k.canBeCut} jogCorta={a} elaCorta={b}\n"; }
  return (s+$"voando={n} sem_corte_nenhum_lado={nenhum}").Replace("\"","'"); } }
