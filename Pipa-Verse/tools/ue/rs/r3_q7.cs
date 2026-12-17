using UnityEngine; using System.Linq;
public static class Script { public static string Run(){ var r=GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Guarnicoes").transform;
  var z=r.Cast<Transform>().Select(t=>t.localScale.z*2.5f).ToList(); var g=z.GroupBy(v=>Mathf.Round(v)).OrderBy(k=>k.Key).Select(k=>k.Key+"cm:"+k.Count());
  var big=r.Cast<Transform>().Where(t=>t.localScale.z*2.5f>9).Take(8).Select(t=>t.name+"@"+t.position.ToString("F1")+"="+(t.localScale.z*2.5f).ToString("F1"));
  return string.Join(" ",g)+"\n"+string.Join("\n",big); } }
