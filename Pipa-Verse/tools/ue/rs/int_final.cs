using UnityEngine; using System.Linq; using System.Text;
public static class Script { public static string Run() {
    var sb = new StringBuilder(); var raizes = Resources.FindObjectsOfTypeAll<Transform>().Where(t => t.gameObject.scene.IsValid() && t.parent == null).ToList();
    var lr = raizes.Select(r => r.Find("Bairro_Vila/Lojas_Reelo")).FirstOrDefault(t => t);
    sb.AppendLine("Lojas_Reelo: " + (lr ? string.Join(", ", lr.Cast<Transform>().Select(t => t.name + (t.GetComponent<LODGroup>() ? "(LOD)" : ""))) : "NÃO ACHEI"));
    var it = raizes.First(t => t.name == "Interiores");
    foreach (Transform s in it) sb.AppendLine($"Interiores/{s.name}: no_mapa={(s.Find("no_mapa") != null)} filhos={s.childCount} pontos={string.Join(",", new[] { "entrada", "porta", "balcao", "vendedor", "cena", "assento" }.Where(n => s.Find(n)))} cortina={(s.GetComponentsInChildren<MonoBehaviour>(true).Any(m => m && m.GetType().Name == "Cortina"))}");
    var an = raizes.FirstOrDefault(t => t.name == "Interiores_Antigos"); sb.AppendLine("Interiores_Antigos: " + (an ? $"{an.childCount} salas, ativo={an.gameObject.activeSelf}" : "-"));
    return sb.ToString();
} }
