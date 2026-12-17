using System.Reflection; using UnityEngine; using UnityEngine.AI;
public static class Script { public static string Run() { var s = "";
  var c = GameObject.Find("Cachorro_Mandado"); var dst = GameObject.Find("Cachorro_Destino"); var pm = GameObject.Find("Mandado");
  if (c) { var ag = c.GetComponent<NavMeshAgent>(); s += $"cao {c.transform.position.ToString("F1")} navmesh {ag.isOnNavMesh} dest {ag.destination.ToString("F1")} restante {ag.remainingDistance:F1} status {ag.pathStatus} "; }
  if (dst) s += $"isca {dst.transform.position.ToString("F1")} "; if (pm) s += $"mandado {pm.transform.position.ToString("F1")} pai {(pm.transform.parent ? pm.transform.parent.name : "-")}";
  return s; } }
