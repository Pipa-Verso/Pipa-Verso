using UnityEngine; using System.Reflection;
public static class Script { public static string Run(){ var F=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public; var j=Object.FindFirstObjectByType<PipaVerse.Jogo>(); var t=typeof(PipaVerse.Jogo);
 var e=((PipaVerse.Demo.EstadoDemo)t.GetField("estado",F).GetValue(j)).equip; var p=PipaVerse.Demo.Equip.PipaEquipada(e); string antes=p==null?"null":p.local; if(p!=null){ p.local="bag"; p.rasgada=false; }
 var pipa=(PipaVerse.Pipa)t.GetField("pipa",F).GetValue(j); pipa.Pegar(); t.GetField("empinando",F).SetValue(j,false);
 bool ok=PipaVerse.Demo.Equip.PodeEmpinar(e,out var m); return $"antes={antes} podeEmpinar={ok} {m} SemGravar={PipaVerse.Demo.EstadoDemo.SemGravar}"; } }
