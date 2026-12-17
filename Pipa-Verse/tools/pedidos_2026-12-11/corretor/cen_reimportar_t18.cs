// Pedido 11/12 item 9: reimporta MalhaViaria/Calcadas (Calcadas_t18_parque_2026-12-11) devolvida de antes do cen_item9_sobra (que serrilhou a guia)
using UnityEditor; using UnityEngine;
public static class Script { public static string Run() { var A = "Assets/PipaVerse/Cenario/ReeloCity/Recortes/Calcadas_t18_parque_2026-12-11.asset"; AssetDatabase.ImportAsset(A, ImportAssetOptions.ForceUpdate); var m = AssetDatabase.LoadAssetAtPath<Mesh>(A); int t = 0; for (int s = 0; s < m.subMeshCount; s++) t += m.GetTriangles(s).Length / 3; return $"tris={t}"; } }
