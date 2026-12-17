using UnityEngine; using System.Reflection;
public static class Script { const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Static;
 public static string Run(){ var j=Object.FindFirstObjectByType<PipaVerse.Jogo>(); var t=typeof(PipaVerse.Jogo); var pipa=(PipaVerse.Pipa)t.GetField("pipa",F).GetValue(j);
  var en=t.GetField("entrada",F).GetValue(j); var ac=en.GetType().GetField("acoes").GetValue(en); System.Func<string,object> A=n=>ac.GetType().GetField(n).GetValue(ac);
  var e=(PipaVerse.Demo.EstadoDemo)t.GetField("estado",F).GetValue(j); string apr=string.Join(",",e.itens.FindAll(x=>x.StartsWith("dica_aprendida_")));
  return $"empinando={t.GetField("empinando",F).GetValue(j)} estado={pipa.state} inWorld={pipa.InWorld} alt={(pipa.InWorld?pipa.position.y:0):F1} pull={A("pull")} rel={A("release")} reel={A("reel")} kt={A("kiteToggle")} dica={t.GetProperty("DicaAtual",F)?.GetValue(j)} ang={t.GetProperty("AnguloCameraCeu",F)?.GetValue(j)} aprendidas=[{apr}] toques={PipaVerse.Audio.SomLinhaCortando.Toques}"; } }
