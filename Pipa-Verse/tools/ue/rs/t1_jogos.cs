using UnityEngine; using System.Reflection; using System.Collections;
public static class Script { const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
 public static string Run(){ string s=""; foreach(var j in Object.FindObjectsByType<PipaVerse.Jogo>(FindObjectsSortMode.None)){ var t=typeof(PipaVerse.Jogo); var jog=(PipaVerse.Jogador)t.GetField("jogador",F).GetValue(j); var mi=t.GetField("missao",F).GetValue(j);
  int n=mi==null?-1:((IList)mi.GetType().GetField("praca_",F).GetValue(mi)).Count; s+=$"[{j.gameObject.scene.name} ativo={j.isActiveAndEnabled} jog={(jog!=null?jog.Posicao.ToString():"null")} n={n}] "; } return s; } }
