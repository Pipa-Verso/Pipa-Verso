using UnityEngine; using System.Text;
public static class Script { public static string Run() {
  if (Application.isPlaying) return "em Play";
  var r = GameObject.Find("ReeloCityBairros/RedeEletrica/RE_Linha_Transmissao"); if (r == null) return "sem RE_Linha_Transmissao";
  var s = new StringBuilder($"filhos {r.transform.childCount}: ");
  int i = 0; foreach (Transform t in r.transform) { if (i++ > 12) break;
    var mf = t.GetComponentsInChildren<MeshFilter>(true); var lr = t.GetComponentsInChildren<LineRenderer>(true);
    s.Append($"[{t.name} mf={mf.Length} lr={lr.Length}");
    if (mf.Length > 0 && mf[0].sharedMesh != null) { var b = mf[0].GetComponent<Renderer>().bounds; s.Append($" v={mf[0].sharedMesh.vertexCount} sub={mf[0].sharedMesh.subMeshCount} legivel={mf[0].sharedMesh.isReadable} tam={b.size:F1} y={b.min.y:F1}-{b.max.y:F1} nome={mf[0].name}"); }
    s.Append("] "); }
  return s.ToString(); } }
