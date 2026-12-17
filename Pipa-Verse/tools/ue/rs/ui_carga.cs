using UnityEngine; using UnityEngine.UI;
public static class Script { public static string Run() {
    var c = GameObject.Find("carregando"); if (!c || !c.activeInHierarchy) return "carregamento fechado";
    string Tx(string n) { var t = c.transform.Find("cartao/papel/" + n); return t ? t.GetComponent<Text>().text : "?"; }
    return $"{Tx("porcento")} · {Tx("etapa")} · npcs {PipaVerse.Avatares.NpcsGenies.Prontos}/{PipaVerse.Avatares.NpcsGenies.Total}";
} }
