using UnityEditor; using System.Linq;
public static class Script { public static string Run() => string.Join(" | ", AssetDatabase.FindAssets("Meio_fio t:Material").Select(AssetDatabase.GUIDToAssetPath)); }
