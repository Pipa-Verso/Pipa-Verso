using UnityEngine;
public static class Script { public static string Run() { var s=""; var l = GameObject.Find("ReeloCityBairros").transform.Find("Bairro_Vila/Lojas_Reelo");
 foreach (Transform t in l) { var r=t.GetComponentsInChildren<Renderer>(); var b=r[0].bounds; foreach(var x in r) b.Encapsulate(x.bounds); s+=$"{t.name} ({b.center.x:F0};{b.center.z:F0}) | "; } return s; } }
