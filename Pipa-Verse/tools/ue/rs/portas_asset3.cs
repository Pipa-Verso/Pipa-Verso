using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  return string.Join(" | ", GameObject.Find("ReeloCityBairros/Bairro_Centro").GetComponentsInChildren<Transform>(true).Where(t => t.name == "Porta_asset").Select(t => t.parent.parent.parent.name + "/" + t.parent.parent.name + " " + t.position + " col=" + (t.GetComponent<Collider>() != null)));
} }
