// Pedido 11/12 item 9: caminho no projeto das malhas da guia velha (MalhaViaria/Calcadas) e das Calcada_quadra_20/21/25.
using UnityEngine; using UnityEditor;
public static class Script { public static string Run() { string r = ""; foreach (var n in new[]{ "MalhaViaria/Calcadas", "ReeloCityBairros/Bairro_Centro/Calcada_quadra_20", "ReeloCityBairros/Bairro_Centro/Calcada_quadra_21", "ReeloCityBairros/Bairro_Centro/Calcada_quadra_25" }) { var g = GameObject.Find(n); r += n + " = " + (g ? AssetDatabase.GetAssetPath(g.GetComponent<MeshFilter>().sharedMesh) : "?") + "; "; } return r; } }
