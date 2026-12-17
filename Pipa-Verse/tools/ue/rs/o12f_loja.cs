using UnityEngine; using System.Reflection; using System.Collections;
public static class Script { const string ARG="barbearia"; const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
 public static string Run(){ var j=Object.FindFirstObjectByType<PipaVerse.Jogo>(); var t=typeof(PipaVerse.Jogo);
  var jog=(PipaVerse.Jogador)t.GetField("jogador",F).GetValue(j);
  var lista=(IList)t.GetField("lojasAndando",F).GetValue(j); string ids="";
  foreach(var l in lista){ var lt=l.GetType(); var id=(string)lt.GetField("id").GetValue(l); ids+=id+" ";
   if(id!=ARG) continue; var porta=(Transform)lt.GetField("porta").GetValue(l); var piso=(Bounds)lt.GetField("piso").GetValue(l);
   var alvo=porta.position-porta.forward*1.6f; alvo.y=piso.max.y+0.05f; jog.Teleportar(alvo);
   return $"teleportado para dentro de {id} em {alvo} congelado={jog.congelado} tela={t.GetField("tela",F)?.GetValue(j)} intro={((PipaVerse.Demo.EstadoDemo)t.GetField("estado",F).GetValue(j)).introConcluida}"; }
  return "lojas: "+ids; } }
