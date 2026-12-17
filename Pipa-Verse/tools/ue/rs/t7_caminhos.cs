using UnityEngine; using UnityEditor;
public static class Script { public static string Run() { var ln = GameObject.Find("ReeloCityBairros").transform.Find("Bairro_LajeNova"); var s = "";
  foreach (var n in new[] { "Patamar_Medio", "Chao_Nivel_Baixo" }) { var m = ln.Find(n).GetComponent<MeshFilter>().sharedMesh; s += n + "=" + AssetDatabase.GetAssetPath(m) + " v" + m.vertexCount + " | "; } return s; } }
