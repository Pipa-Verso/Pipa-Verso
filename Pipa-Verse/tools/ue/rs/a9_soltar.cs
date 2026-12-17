using UnityEngine; using UnityEditor; using System.Reflection;
public static class Script { const string ARG="@ARG@"; static double fim; const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
 public static string Run(){ var j=Object.FindFirstObjectByType<PipaVerse.Jogo>(); var t=typeof(PipaVerse.Jogo); Cursor.lockState=CursorLockMode.Locked;
  var pipa=(PipaVerse.Pipa)t.GetField("pipa",F).GetValue(j);
  if(ARG=="soltar"){ var ent=t.GetField("entrada",F).GetValue(j); var ac=ent.GetType().GetField("acoes").GetValue(ent); var fk=ac.GetType().GetField("kiteToggle"); 
    if(fk==null) return "campo kite? "+string.Join(",",System.Array.ConvertAll(ac.GetType().GetFields(),x=>x.Name));
    var jog=(PipaVerse.Jogador)t.GetField("jogador",F).GetValue(j); pipa.Lancar(jog.PosicaoMao()); t.GetField("empinando",F).SetValue(j,true); }
  return $"empinando={t.GetField("empinando",F).GetValue(j)} inWorld={pipa.InWorld} estado={pipa.state} dica={t.GetProperty("DicaAtual",F|BindingFlags.Static)?.GetValue(j)} toques={PipaVerse.Audio.SomLinhaCortando.Toques} pedidos={PipaVerse.Audio.SomLinhaCortando.Pedidos}"; } }
