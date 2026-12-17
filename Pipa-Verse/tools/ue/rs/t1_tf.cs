// T1 só leitura: transforms da MalhaViaria e filhos + submalhas/materiais
using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var r = GameObject.Find("ReeloCityBairros").transform; var s = "RCB " + r.position + r.eulerAngles + r.lossyScale + "\n"; var mv = r.Find("MalhaViaria"); s += "MV " + mv.localPosition + mv.localEulerAngles + mv.localScale + "\n";
  foreach (Transform t in mv) { var mf = t.GetComponent<MeshFilter>(); var mr = t.GetComponent<MeshRenderer>();
    s += t.name + " " + t.localPosition + t.localEulerAngles + t.localScale + (t.gameObject.activeSelf ? "" : " INATIVO") + (mf && mf.sharedMesh ? $" mesh={mf.sharedMesh.name} v={mf.sharedMesh.vertexCount} sub={mf.sharedMesh.subMeshCount}" : "") + (mr ? " mats=" + string.Join(",", mr.sharedMaterials.Select(m => m ? m.name : "null")) : "") + (t.GetComponent<Collider>() ? " col" : "") + "\n"; }
  return s; } }
