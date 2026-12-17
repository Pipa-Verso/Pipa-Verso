using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement; using System.Linq;
public static class Script { public static string Run() {
  var o = new System.Text.StringBuilder();
  var cena = EditorSceneManager.GetActiveScene(); o.AppendLine("cena=" + cena.path + " dirty=" + cena.isDirty);
  var g = GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Patamares_pedra/inst24_1_tri_pedra_fff4e0_1_1_n");
  var lod = g.GetComponent<LODGroup>(); if (lod) { int i = 0; foreach (var l in lod.GetLODs()) o.AppendLine("LOD" + (i++) + " h=" + l.screenRelativeTransitionHeight + " rs=" + string.Join(",", l.renderers.Select(r => r ? r.name + ":" + r.GetComponent<MeshFilter>()?.sharedMesh?.name : "null"))); o.AppendLine("lod size=" + lod.size + " local=" + lod.localReferencePoint); }
  foreach (Transform t in g.transform.parent) o.AppendLine("irmão " + t.name);
  o.AppendLine("v=" + g.GetComponent<MeshFilter>().sharedMesh.vertexCount + " f5=" + (GameObject.Find("ReeloCityBairros/MalhaViaria/Preenchimento_frestas_obj5") != null));
  return o.ToString(); }}
