// T1 (teste, SEM gravar): diz por que nÃ£o empina; com ARG "consertar", tira o "rasgada" da pipa equipada sÃ³ na memÃ³ria do teste
using UnityEngine; using System.Reflection;
public static class Script { const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
 public static string Run(){ PipaVerse.Demo.EstadoDemo.SemGravar=true; var j=Object.FindFirstObjectByType<PipaVerse.Jogo>(); object est=null;
  for(var t=typeof(PipaVerse.Jogo);t!=null&&est==null;t=t.BaseType){ var f=t.GetField("estado",F); if(f!=null) est=f.GetValue(j); }
  var eq=(PipaVerse.Demo.EstadoEquipamento)est.GetType().GetField("equip",F).GetValue(est);
  if("consertar"=="consertar"){ var p=PipaVerse.Demo.Equip.PipaEquipada(eq); if(p!=null) p.rasgada=false; }
  bool ok=PipaVerse.Demo.Equip.PodeEmpinar(eq,out var m); return $"podeEmpinar={ok} motivo={m}"; } }

