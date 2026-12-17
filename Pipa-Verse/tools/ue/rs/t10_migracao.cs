// 18/11/2026 (T10): saves antigos não são obrigados a escolher o físico de novo. Lê (só leitura) a CÓPIA do save do Eduardo
// e três saves de teste, passa pelo mesmo EstadoDemo.MigrarFisico que o Carregar usa e diz o que o guarda-roupa vai abrir.
using System.IO; using System.Text; using Newtonsoft.Json.Linq; using UnityEngine; using PipaVerse.Demo;
public static class Script
{
    static string Um(string nome, string json)
    {
        var e = JsonUtility.FromJson<EstadoDemo>(json); var j = JObject.Parse(json);
        EstadoDemo.MigrarFisico(e, j);
        return $"{nome}: campo no arquivo={(j["fisicoEscolhido"] != null ? j["fisicoEscolhido"].ToString() : "não")} | avatar {(string.IsNullOrEmpty(e.avatarGenies) ? "vazio" : e.avatarGenies.Length + " car.")} | " +
               $"prólogo concluído {(e.campanha != null && e.campanha.prologoConcluido)} => fisicoEscolhido={e.fisicoEscolhido} => guarda-roupa abre {(e.fisicoEscolhido ? "SÓ ROUPAS" : "MENU ÚNICO (1ª vez)")}";
    }
    public static string Run()
    {
        var sb = new StringBuilder();
        var eduardo = File.ReadAllText("D:/Pipa Verse/Pipa-Verse/tools/pedidos_2026-11-18b/t10_guarda_roupa/save_original/jogador.json");
        sb.AppendLine(Um("save do Eduardo (cópia)", eduardo));
        var novo = JsonUtility.ToJson(EstadoDemo.Novo());
        var jn = JObject.Parse(novo); jn.Remove("fisicoEscolhido");
        sb.AppendLine(Um("save antigo sem avatar e sem prólogo", jn.ToString()));
        var ja = JObject.Parse(eduardo); ja.Remove("fisicoEscolhido"); ja["avatarGenies"] = ""; ((JObject)ja["campanha"])["prologoConcluido"] = true;
        sb.AppendLine(Um("save antigo com prólogo concluído e sem avatar", ja.ToString()));
        sb.AppendLine(Um("save novo (campo false gravado)", novo));
        var e2 = EstadoDemo.Novo(); e2.fisicoEscolhido = true; e2.Resetar();
        sb.AppendLine($"Resetar (jogo novo) depois de escolhido: fisicoEscolhido={e2.fisicoEscolhido}");
        Directory.CreateDirectory("D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-18b/t10_guarda_roupa");
        File.WriteAllText("D:/Pipa Verse/Pipa-Verse/production/qa/evidence/pedidos_2026-11-18b/t10_guarda_roupa/migracao_save.txt", sb.ToString(), Encoding.UTF8);
        return sb.ToString();
    }
}
