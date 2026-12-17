using UnityEngine; using System.Linq; using System.Text;
public static class Script { public static string Run() { var sb = new StringBuilder(); var g = GameObject.Find("ReeloCityBairros/RedeEletrica/RE_Postes").transform;
  sb.Append($"filhos={g.childCount} ");
  foreach (Transform c in g.Cast<Transform>().Take(4)) { sb.Append($"| {c.name} filhos={c.childCount} rends={c.GetComponentsInChildren<MeshRenderer>().Length} :: "); foreach (Transform k in c.Cast<Transform>().Take(6)) sb.Append(k.name + "(" + k.childCount + "," + (k.GetComponent<MeshRenderer>() ? "R" : "") + ") "); }
  var luz = g.GetComponentsInChildren<Light>(true).Length; sb.Append($" | luzes={luz}"); return sb.ToString(); } }
