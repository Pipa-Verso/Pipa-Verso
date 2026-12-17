using UnityEngine; using System.Reflection;
public static class Script { const BindingFlags F=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Static;
 public static string Run(){ var j=Object.FindFirstObjectByType<PipaVerse.Jogo>(); var t=typeof(PipaVerse.Jogo); var dc=(PipaVerse.UI.DicaControle)t.GetField("dicaControle",F).GetValue(j);
  var jog=(PipaVerse.Jogador)t.GetField("jogador",F).GetValue(j);
  object chuva=t.GetMethod("PodeSoltarNaChuva",F)?.Invoke(j,null); bool pe=PipaVerse.Demo.Equip.PodeEmpinar(((PipaVerse.Demo.EstadoDemo)t.GetField("estado",F).GetValue(j)).equip,out var mot);
  return $"atual={dc.Atual} visivel={dc.Visivel} alfa={typeof(PipaVerse.UI.DicaControle).GetField("alfa",F).GetValue(dc)} grounded={jog.grounded} podeEmpinar={pe} motivo={mot} chuvaOk={chuva} chovendo={t.GetProperty("ChovendoParaPipa",F)?.GetValue(j)} impermeavel={t.GetProperty("PipaImpermeavel",F)?.GetValue(j)}"; } }
