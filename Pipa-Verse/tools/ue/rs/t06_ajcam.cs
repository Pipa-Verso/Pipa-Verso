using UnityEngine; using UnityEditor;
public static class Script { public static string Run() { var a = PipaVerse.AjustesPipaJogador.Atual; return a == null ? "sem" : AssetDatabase.GetAssetPath(a) + " m=" + a.margemPipaTela3P; } }
