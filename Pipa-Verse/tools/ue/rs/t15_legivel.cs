using UnityEngine; using System.Linq;
public static class Script { public static string Run() { var g = Resources.Load<GameObject>("PipaRealista/Pipa_classica_fina_Montagem");
  return string.Join(" | ", g.GetComponentsInChildren<MeshFilter>(true).Select(m => m.transform.parent.name + "/" + m.name + " legivel=" + m.sharedMesh.isReadable)); } }
