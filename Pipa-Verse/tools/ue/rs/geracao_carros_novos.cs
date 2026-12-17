// [16/10/2026] Cria Resources/GTA4/GeracaoTrafego.asset = tabela padrão (GeracaoTrafego.Padrao) + carros sem marca novos.
// Sem mexer em código: o GeracaoTrafego.Tabela já lê este asset se ele existir. Viatura fica FORA (polícia só no final).
using UnityEngine; using UnityEditor; using System.Collections; using System.Reflection;
public static class Script {
    static object Linha(System.Type tl, string modelo, float peso, int maximo, bool comercial, string[] bairros, float sMin, float sMax, bool evita, int luxo) {
        var l = System.Activator.CreateInstance(tl);
        void S(string c, object v) => tl.GetField(c).SetValue(l, v);
        S("modelo", modelo); S("peso", peso); S("maximo", maximo); S("soHorarioComercial", comercial); S("bairros", bairros ?? new string[0]);
        S("sujeiraMin", sMin); S("sujeiraMax", sMax); S("evitaConversoes", evita); S("luxo", luxo);
        return l;
    }
    public static string Run() {
        if (EditorApplication.isPlaying) return "ERRO: em Play";
        var tg = System.Type.GetType("PipaVerse.GTA4.GeracaoTrafego, Assembly-CSharp");
        var tl = System.Type.GetType("PipaVerse.GTA4.LinhaGeracao, Assembly-CSharp");
        if (tg == null || tl == null) return "ERRO: tipos não encontrados";
        var so = ScriptableObject.CreateInstance(tg);
        var lista = (IList)tg.GetField("linhas").GetValue(so);
        string[] pobre = { "Vila", "Morro", "LajeNova", "Arena", "Praca" };
        lista.Add(Linha(tl, "Sedan86", 100, 999, false, pobre, 0.4f, 0.8f, false, 1));
        lista.Add(Linha(tl, "Compacto67", 60, 999, false, new[] { "Vila", "Morro", "LajeNova", "Parque" }, 0.5f, 0.9f, false, 1));
        lista.Add(Linha(tl, "Perua68", 60, 999, false, new[] { "Vila", "Morro", "LajeNova", "Praca" }, 0.5f, 0.9f, false, 1));
        lista.Add(Linha(tl, "Sedan94", 100, 999, false, null, 0.2f, 0.5f, false, 2));
        lista.Add(Linha(tl, "Hatch95", 100, 999, false, null, 0.2f, 0.5f, false, 2));
        lista.Add(Linha(tl, "Picape89", 40, 999, false, null, 0.5f, 0.9f, false, 2));
        lista.Add(Linha(tl, "Furgao92", 10, 8, true, null, 0.5f, 0.8f, true, 1));
        lista.Add(Linha(tl, "CaminhaoGas", 10, 4, true, new[] { "Vila", "Morro", "LajeNova" }, 0.6f, 0.9f, true, 1));
        lista.Add(Linha(tl, "CaminhaoBau", 10, 6, true, null, 0.4f, 0.8f, true, 2));
        System.IO.Directory.CreateDirectory("Assets/PipaVerse/Resources/GTA4");
        const string cam = "Assets/PipaVerse/Resources/GTA4/GeracaoTrafego.asset";
        if (AssetDatabase.LoadAssetAtPath<ScriptableObject>(cam) != null) return "ERRO: já existe " + cam + " (não sobrescrevo)";
        AssetDatabase.CreateAsset(so, cam); AssetDatabase.SaveAssets();
        var nomes = new System.Text.StringBuilder();
        foreach (var l in lista) nomes.Append(tl.GetField("modelo").GetValue(l)).Append(' ');
        return $"{cam}: {lista.Count} linhas: {nomes}";
    }
}
