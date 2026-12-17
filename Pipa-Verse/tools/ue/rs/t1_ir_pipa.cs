// T1 (teste): põe o jogador ao lado da pipa dele (caída) para pegar com F
using UnityEngine; using System.Reflection;
public static class Script { const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
 public static string Run(){ var j=Object.FindFirstObjectByType<PipaVerse.Jogo>(); var t=typeof(PipaVerse.Jogo); var pj=(PipaVerse.Pipa)t.GetField("pipa",F).GetValue(j); var jog=(PipaVerse.Jogador)t.GetField("jogador",F).GetValue(j);
  var p=pj.position+Vector3.right*1.2f; if(Physics.Raycast(p+Vector3.up*5f,Vector3.down,out var h,20f,PipaVerse.Tri.MascaraCenario,QueryTriggerInteraction.Ignore)) p=h.point+Vector3.up*0.1f; jog.Teleportar(p); return $"pipa {pj.state} em {pj.position}, jogador em {p}"; } }
