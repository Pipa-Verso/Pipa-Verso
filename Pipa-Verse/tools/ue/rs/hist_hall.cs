using UnityEngine;
public static class Script { public static string Run() { var s=""; var h = GameObject.Find("Hall_da_Fama"); if (h==null) return "sem hall";
 s += $"Hall pos {h.transform.position} rot {h.transform.eulerAngles} | ";
 foreach (Transform t in h.GetComponentsInChildren<Transform>(true)) { if (t.parent != h.transform && t.parent?.parent != h.transform) continue; var r=t.GetComponent<Renderer>(); var rs=t.GetComponentsInChildren<Renderer>(); if (rs.Length==0) { s += t.name + " (vazio) | "; continue; } var b=rs[0].bounds; foreach(var x in rs) b.Encapsulate(x.bounds); s += $"{t.name} c{b.center.ToString("F1")} tam{b.size.ToString("F1")} col{t.GetComponentsInChildren<Collider>().Length} | "; }
 return s; } }
