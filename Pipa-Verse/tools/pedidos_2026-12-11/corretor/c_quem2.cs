// Pedido 11/12 item 9: onde estão as malhas Calcada_q*_preenche (caminho e asset).
using UnityEngine; using UnityEditor; using System.Linq;
public static class Script { public static string Run() { string r = ""; foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None).Where(m => m.name.Contains("preenche"))) { string c = mf.name; var p = mf.transform.parent; while (p) { c = p.name + "/" + c; p = p.parent; } r += c + " = " + AssetDatabase.GetAssetPath(mf.sharedMesh) + "; "; } return r; } }
