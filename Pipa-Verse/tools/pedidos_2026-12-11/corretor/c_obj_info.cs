using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() { var g = GameObject.Find("@ARG@"); if (!g) return "não achado";
  return string.Join(" | ", g.GetComponentsInChildren<Component>(true).Select(c => c.GetType().Name + ":" + c.name + (c is MeshFilter mf && mf.sharedMesh ? " mesh=" + mf.sharedMesh.name + "@" + AssetDatabase.GetAssetPath(mf.sharedMesh) : ""))); } }
