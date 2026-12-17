// 20/10/2026: confere os prefabs novos de Resources (mesmo caminho/tipo GameObject; mochilas com ossos e rootBone)
using UnityEngine; using System.Linq;
public static class Script { public static string Run() {
  var ns = new[] { "MochilasGenies/mochila_bat", "MochilasGenies/mochila_converse", "MochilasGenies/mochila_kawaii", "MochilasGenies/mochila_liderpapel", "MochilasGenies/mochila_montblank",
    "PipaRealista/Pipa_Rasgada", "PipaRealista/Pipa_Tira", "Chuva/GuardaChuva", "Lojas/Carretel_Vazio", "CarretelManivela/carretel_manivela",
    "Lojas/segurar_amarracao_na_mao", "Lojas/segurar_carretel_na_mao", "Lojas/segurar_rabiola_na_mao" };
  return string.Join(" | ", ns.Select(n => { var g = Resources.Load<GameObject>(n); if (!g) return n + " NULO";
    var sk = g.GetComponentsInChildren<SkinnedMeshRenderer>(true);
    return $"{n}: {UnityEditor.AssetDatabase.GetAssetPath(g).Split('.').Last()} r={g.GetComponentsInChildren<Renderer>(true).Length}" + (sk.Length > 0 ? $" skin={sk.Length} ossos={sk.Sum(s => s.bones.Count(b => b))}/{sk.Sum(s => s.bones.Length)} root={sk.All(s => s.rootBone)} bind={sk.All(s => s.sharedMesh.bindposes.Length == s.bones.Length)}" : ""); }));
} }
