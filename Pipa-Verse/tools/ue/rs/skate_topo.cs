using UnityEngine; using System.Linq;
public static class Script {
  public static string Run() {
    var b = Object.FindObjectsByType<PipaVerse.Skateboard>(FindObjectsSortMode.None).FirstOrDefault(); if (b == null) return "sem skate";
    var c = b.transform.position; var up = b.transform.up; var fw = b.transform.forward.normalized; var rt = b.transform.right.normalized;
    float meio = float.MinValue, ponta = float.MinValue, nomeio = 0, chao = c.y - b.AlturaOrigem * up.y; string malhas = "";
    foreach (var mf in b.GetComponentsInChildren<MeshFilter>()) {
      if (mf.sharedMesh == null) continue; malhas += mf.name + "(" + mf.sharedMesh.vertexCount + ") ";
      if (!mf.sharedMesh.isReadable) { malhas += "[não legível] "; continue; }
      foreach (var v in mf.sharedMesh.vertices) {
        var w = mf.transform.TransformPoint(v); var d = w - c; float al = Vector3.Dot(d, fw), la = Vector3.Dot(d, rt), h = Vector3.Dot(d, up);
        if (Mathf.Abs(al) < 0.15f && Mathf.Abs(la) < 0.08f) { meio = Mathf.Max(meio, h); nomeio++; }
        ponta = Mathf.Max(ponta, h);
      }
    }
    return $"origem acima do chão {b.AlturaOrigem:0.000} | topo NO MEIO acima da origem {meio:0.000} (→ {b.AlturaOrigem + meio:0.000} do chão, {nomeio} vért.) | vértice mais alto {ponta:0.000} (→ {b.AlturaOrigem + ponta:0.000}) | AlturaShape {b.AlturaShape:0.000} | {malhas}";
  }
}
