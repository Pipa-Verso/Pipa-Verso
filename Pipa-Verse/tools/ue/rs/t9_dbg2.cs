using UnityEngine; using System.Linq;
public static class Script { public static string Run(){
  var pt = GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Rua/Objeto_4_Pedras"); var r = pt.GetComponent<MeshRenderer>();
  return $"forceOff={r.forceRenderingOff} rlm={r.renderingLayerMask} allowOcc={r.allowOcclusionWhenDynamic} comps={string.Join(",", pt.GetComponents<Component>().Select(c => c.GetType().Name))} hide={pt.hideFlags} mesh={pt.GetComponent<MeshFilter>().sharedMesh.name} uploaded? {pt.GetComponent<MeshFilter>().sharedMesh.vertexBufferCount}";
} }
