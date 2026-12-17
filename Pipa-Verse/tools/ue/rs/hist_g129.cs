using UnityEngine;
public static class Script { public static string Run() { var s=""; var c = GameObject.Find("ReeloCityBairros").transform.Find("Bairro_Vila/Vila_Casas");
 foreach (Transform t in c) if (t.name.Contains("G129")) { var r = t.GetComponentInChildren<Renderer>(); s += $"{t.name} {(r? r.bounds.center.ToString("F1") + " tam " + r.bounds.size.ToString("F1") : "-")} | "; }
 return s; } }
