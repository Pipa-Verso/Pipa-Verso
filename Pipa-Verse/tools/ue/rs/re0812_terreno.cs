// [09/12/2026] para cada poste: primeira superfície (sem a rede) vindo de 60 m de altura; se ela está acima do pé, o poste está enterrado no terreno.
using UnityEngine; using System.Text; using System.Linq;
public static class Script {
  public static string Run() {
    var gp = GameObject.Find("ReeloCityBairros/RedeEletrica/RE_Postes").transform; var sb = new StringBuilder(); int ruins = 0;
    foreach (Transform p in gp) {
      float best = float.NegativeInfinity; string nome = "-";
      foreach (var d in new[] { Vector3.zero, new Vector3(0.25f,0,0), new Vector3(-0.25f,0,0), new Vector3(0,0,0.25f), new Vector3(0,0,-0.25f) }) {
        var hs = Physics.RaycastAll(p.position + d + Vector3.up * 60f, Vector3.down, 80f).Where(h => !h.collider.name.StartsWith("RE0812")).OrderBy(h => h.distance);
        foreach (var h in hs) { if (h.point.y > best) { best = h.point.y; nome = h.collider.name; } break; }
      }
      float topo = p.position.y + p.GetComponent<MeshFilter>().sharedMesh.bounds.max.y;
      float diff = best - p.position.y;
      if (diff > 0.3f) { ruins++; sb.Append($"\n{p.name} {p.position.x:0.0};{p.position.z:0.0} pé {p.position.y:0.00} superfície {best:0.00} ({nome}) topo poste {topo:0.00}{(best > topo - 0.4f ? " TODO ENTERRADO" : "")}"); }
    }
    return $"postes com superfície acima do pé (>0,3 m): {ruins}{sb}";
  }
}
