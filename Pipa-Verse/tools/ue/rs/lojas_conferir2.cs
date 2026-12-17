using UnityEngine; using System.Linq; using System.Text;
public static class Script { public static string Run() {
    var sb = new StringBuilder(); var casas = GameObject.Find("ReeloCityBairros/Bairro_Vila/Vila_Casas").transform;
    var nomes = new[] { "Casa_G121_Placa", "Casa_G122_Placa", "Metal_3a3d40", "Liso_0b0e12", "Telhado", "Metal_8a8f94", "Metal_2a2d31", "Vidros", "Porta_0", "PortaSacada", "Liso_ff", "Toldo_Casa_G124" };
    foreach (Transform t in casas) {
        if (!(t.name.StartsWith("Casa_G121") || t.name.StartsWith("Casa_G122") || t.name.StartsWith("Casa_G124") || t.name.StartsWith("Toldo_Casa_G124"))) continue;
        if (!nomes.Any(n => t.name.Contains(n))) continue;
        sb.AppendLine($"{t.name} ativo={t.gameObject.activeSelf} id={t.GetInstanceID()}");
    }
    return sb.ToString();
} }
