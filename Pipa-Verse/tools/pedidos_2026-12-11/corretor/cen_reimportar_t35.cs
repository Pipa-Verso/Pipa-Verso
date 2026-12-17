// Pedido 11/12 item 6: reimporta a saia T35 depois de devolver a cópia de antes (para o gerador rodar de novo sobre a original)
using UnityEditor; using UnityEngine;
public static class Script { public static string Run() { const string A = "Assets/PipaVerse/Cenario/ReeloCity/Recortes/T35/T35_Base_Cerca.asset"; AssetDatabase.ImportAsset(A, ImportAssetOptions.ForceUpdate); var m = AssetDatabase.LoadAssetAtPath<Mesh>(A); int t = 0; for (int s = 0; s < m.subMeshCount; s++) t += m.GetTriangles(s).Length / 3; return $"tris {t}"; } }
