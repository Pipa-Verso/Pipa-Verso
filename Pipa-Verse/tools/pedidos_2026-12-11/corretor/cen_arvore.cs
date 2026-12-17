using UnityEngine; using System.Linq;
public static class Script { public static string Run() { var g=GameObject.Find("@ARG@"); var sb=new System.Text.StringBuilder();
  foreach(var t in g.GetComponentsInChildren<Transform>(true)){ var mf=t.GetComponent<MeshFilter>(); var mc=t.GetComponent<MeshCollider>(); var lg=t.GetComponent<LODGroup>(); sb.Append($"{t.name} on={t.gameObject.activeInHierarchy} mf={(mf&&mf.sharedMesh?mf.sharedMesh.name+"@"+UnityEditor.AssetDatabase.GetAssetPath(mf.sharedMesh):"-")} mc={(mc&&mc.sharedMesh?mc.sharedMesh.name:"-")} lod={(lg?lg.lodCount.ToString():"-")} pos={t.position:F2} | "); }
  return sb.ToString(); } }
