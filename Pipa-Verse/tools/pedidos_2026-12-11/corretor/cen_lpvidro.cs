using UnityEngine; using System.Linq; using System.Text.RegularExpressions;
public static class Script { public static string Run() {
  var t = GameObject.Find("ReeloCityBairros/Bairro_Centro/PrediosNovos"); if (!t) { var all=Resources.FindObjectsOfTypeAll<Transform>().Where(x=>x.name=="PrediosNovos"&&x.gameObject.scene.IsValid()).ToList(); return "achei "+all.Count+" "+string.Join(",",all.Select(x=>x.parent?x.parent.name:"-")); }
  var rs = t.GetComponentsInChildren<Renderer>(); var mats = rs.SelectMany(r=>r.sharedMaterials).Where(m=>m).GroupBy(m=>m.name).Select(g=>g.Key+"("+g.Count()+")");
  var nomes = t.transform.Cast<Transform>().Select(c=>c.name+"@"+c.position.ToString("F0"));
  return "filhos="+t.transform.childCount+" | "+string.Join(" ",nomes.Take(80))+" || MATS: "+string.Join(" ",mats.Where(m=>Regex.IsMatch(m,"(?i)glass|vidro|window|janela|vitri|cristal")).Take(40)); } }
