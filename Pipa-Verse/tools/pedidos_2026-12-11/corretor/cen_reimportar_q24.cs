// Pedido 11/12 item 8: reimporta as malhas LN_R1_Q2_4_LOD0/1/2 devolvidas ao estado de antes da tampa (git HEAD), para o gerador da tampa rodar de novo
using UnityEditor; using UnityEngine;
public static class Script { public static string Run() { string r = ""; for (int L = 0; L < 3; L++) { var A = $"Assets/PipaVerse/Cenario/ReeloCity/MalhaViaria/LN_R1/LN_R1_Q2_4_LOD{L}_2026-12-11.asset"; AssetDatabase.ImportAsset(A, ImportAssetOptions.ForceUpdate); var m = AssetDatabase.LoadAssetAtPath<Mesh>(A); r += $"LOD{L} v={m.vertexCount}; "; } return r; } }
