using UnityEngine; using System.Reflection; using PipaVerse;
public static class Script { const BindingFlags F = BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
 static object G(object o,string n){for(var t=o.GetType();t!=null;t=t.BaseType){var f=t.GetField(n,F);if(f!=null)return f.GetValue(o);}return null;}
 public static string Run(){ var j=Object.FindFirstObjectByType<Jogo>(); var pj=(Pipa)G(j,"pipa"); var jog=(Jogador)G(j,"jogador");
  return $"state={pj.state} inWorld={pj.InWorld} active={pj.Active} grounded={jog.grounded} pos={jog.Posicao} empinando={G(j,"empinando")} pipaCaida={G(j,"pipaCaida")}"; } }
