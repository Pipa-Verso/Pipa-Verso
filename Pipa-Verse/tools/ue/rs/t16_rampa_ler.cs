// [20/10 T16] só leitura: SM_Rampa_ReeloMecanica — submalhas, materiais, vértices
using UnityEngine;
public static class Script { public static string Run() {
  var go = GameObject.Find("ReeloCityBairros/Bairro_Vila/Lojas_Reelo/PF_Shop_ReeloMecanica/SM_Shop_ReeloMecanica/SM_Rampa_ReeloMecanica");
  var mf = go.GetComponent<MeshFilter>(); var mr = go.GetComponent<MeshRenderer>(); var m = mf.sharedMesh; var s = $"mesh={m.name} v={m.vertexCount} sub={m.subMeshCount} bounds={m.bounds} pos={go.transform.position} rot={go.transform.eulerAngles} esc={go.transform.lossyScale}\n";
  #if UNITY_EDITOR
  s += "asset=" + UnityEditor.AssetDatabase.GetAssetPath(m) + "\n";
  #endif
  for (int i = 0; i < m.subMeshCount; i++) { var d = m.GetSubMesh(i); s += $"sub{i} idx={d.indexCount} b={d.bounds}\n"; }
  foreach (var mat in mr.sharedMaterials) { s += $"mat {mat.name} shader={mat.shader.name} base={(mat.HasProperty("_BaseColor")?mat.GetColor("_BaseColor").ToString():"")} tex={(mat.HasProperty("_BaseMap")&&mat.GetTexture("_BaseMap")?mat.GetTexture("_BaseMap").name:"-")} smooth={(mat.HasProperty("_Smoothness")?mat.GetFloat("_Smoothness"):-1)} surf={(mat.HasProperty("_Surface")?mat.GetFloat("_Surface"):-1)} rq={mat.renderQueue} kw={string.Join(",",mat.shaderKeywords)}\n"; }
  foreach (Transform c in go.transform.parent) s += "irmão " + c.name + " act=" + c.gameObject.activeSelf + "\n";
  return s; } }
