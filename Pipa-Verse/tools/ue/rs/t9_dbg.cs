using UnityEngine; using UnityEditor; using System.Text; using System.Linq;
public static class Script { public static string Run(){
  var pt = GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Rua/Objeto_4_Pedras"); var mf = pt.GetComponent<MeshFilter>(); var r = pt.GetComponent<MeshRenderer>(); var m = mf.sharedMesh;
  var sb = new StringBuilder($"mesh {m.name} v{m.vertexCount} sub{m.subMeshCount} readable={m.isReadable} attrs={string.Join(",", m.GetVertexAttributes().Select(a => a.attribute + ":" + a.format + "x" + a.dimension))} ");
  for (int s = 0; s < m.subMeshCount; s++) { var d = m.GetSubMesh(s); sb.Append($" sub{s}: idx{d.indexStart}+{d.indexCount} base{d.baseVertex} first{d.firstVertex} vc{d.vertexCount} b{d.bounds}"); }
  sb.Append($" | renderer en={r.enabled} vis={r.isVisible} static={pt.isStatic} flags={GameObjectUtility.GetStaticEditorFlags(pt)} batched={r.isPartOfStaticBatch} lightmapIndex={r.lightmapIndex} mats={string.Join(",", r.sharedMaterials.Select(q => q ? q.name : "null"))} layer={pt.layer} sh={r.shadowCastingMode}");
  var po = AssetDatabase.LoadAllAssetsAtPath("Assets/PipaVerse/Cenario/ReeloCity/Malhas/Vila_Rua.asset").OfType<Mesh>().First(x => x.name == "Objeto_4_Pedras");
  sb.Append($" | ORIGINAL attrs={string.Join(",", po.GetVertexAttributes().Select(a => a.attribute + ":" + a.format + "x" + a.dimension))}");
  return sb.ToString(); } }
