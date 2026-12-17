using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() {
  var c = GameObject.Find("ReeloCityBairros/Bairro_Centro").transform; var p = c.Find("Predio_Q4_018");
  var rs = p.GetComponentsInChildren<Renderer>(true).Where(r => r.name.StartsWith("Corpo") || r.name.StartsWith("Terreo")).ToArray(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
  var s = $"bounds {b} filhos: {string.Join(",", p.Cast<Transform>().Select(t => t.name))}";
  // lado voltado para a rua: o lado cuja frente (2 m fora) cai em asfalto/calçada da MalhaViaria
  Physics.SyncTransforms(); Vector3 melhor = Vector3.zero; float md = 1e9f;
  foreach (var n in new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back }) {
    var face = b.center + Vector3.Scale(b.extents, n); 
    for (float d = 1; d < 30; d += 1) { var q = face + n * d; if (Physics.Raycast(q + Vector3.up * 50, Vector3.down, out var h, 100f) && h.collider.name == "Asfalto") { if (d < md) { md = d; melhor = n; } break; } }
  }
  if (md > 1e8f) return s + " sem rua perto";
  var mold = c.GetComponentsInChildren<MeshFilter>(true).First(f => f.sharedMesh && f.sharedMesh.name.StartsWith("AbGLB_porta_loja") && f.gameObject.activeInHierarchy);
  var g = Object.Instantiate(mold.gameObject, p); g.name = "Porta";
  var face2 = b.center + Vector3.Scale(b.extents, melhor) + melhor * 0.06f; face2.y = b.min.y;
  g.transform.rotation = Quaternion.LookRotation(-melhor) * Quaternion.Inverse(Quaternion.LookRotation(-Vector3.forward)) * Quaternion.identity;
  // alinha pela orientação do molde: pega a frente do molde em relação à fachada dele
  var mb = mold.GetComponent<Renderer>().bounds; g.transform.rotation = mold.transform.rotation; 
  var frenteMolde = (mold.transform.position - mold.transform.parent.GetComponentsInChildren<Renderer>().Where(r => r.name.StartsWith("Corpo")).First().bounds.center); frenteMolde.y = 0;
  var eixoMolde = Mathf.Abs(frenteMolde.x) > Mathf.Abs(frenteMolde.z) ? new Vector3(Mathf.Sign(frenteMolde.x), 0, 0) : new Vector3(0, 0, Mathf.Sign(frenteMolde.z));
  g.transform.rotation = Quaternion.FromToRotation(eixoMolde, melhor) * mold.transform.rotation;
  var gb = g.GetComponent<Renderer>().bounds; g.transform.position += face2 - new Vector3(gb.center.x, gb.min.y, gb.center.z) + melhor * gb.extents.magnitude * 0f;
  UnityEditor.SceneManagement.EditorSceneManager.SaveScene(c.gameObject.scene);
  return s + $" | porta posta no lado {melhor}, a {md} m do asfalto";
} }
