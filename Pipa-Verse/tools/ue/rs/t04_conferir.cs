// Lote 01/12/2026, item 4 — conferência por código (modo de edição, sem Play, sem cena): as regras do save/baú que não podem voltar.
// Uso: bash rs.sh t04_conferir.cs 60  -> "OK ..." ou "FALHA ..." (rodar antes de toda build, junto das correções fixadas).
using System.Collections.Generic;
using System.Reflection;
using PipaVerse.Demo;
using UnityEngine;

public static class Script
{
    public static string Run()
    {
        var f = new List<string>();
        void Se(bool ok, string o) { if (!ok) f.Add(o); }

        // 1) Continuar sempre abre o quarto (cena Quarto), com o Prólogo feito ou não
        var m = typeof(TelaAbertura).GetMethod("CenaDaEscolha", BindingFlags.NonPublic | BindingFlags.Static);
        Se(m != null, "TelaAbertura.CenaDaEscolha sumiu");
        if (m != null && TelaAbertura.QuartoNoBuild)
            Se((string)m.Invoke(null, new object[] { TelaAbertura.Escolha.Continuar }) == TelaAbertura.QUARTO, "Continuar não abre a cena Quarto");
        Se(System.Enum.IsDefined(typeof(TelaAbertura.Escolha), "SaiuDoQuarto"), "falta a escolha SaiuDoQuarto (porta do quarto -> cidade)");

        // 2) bag: 1 pipa além da equipada; o que não cabe vai para o baú do quarto (sem limite)
        var e = new EstadoEquipamento(); Equip.Inicial(e);
        Se(Equip.LocalParaNovo(e, "pipa") == "bag", "a 1ª pipa extra deveria ir para a bag");
        Equip.CriarPipa(e, 1, "teste", Equip.LocalParaNovo(e, "pipa"));
        Se(Equip.LocalParaNovo(e, "pipa") == "bau", "com a bag cheia a pipa deveria ir para o baú");
        for (int i = 0; i < 60; i++) Equip.CriarPipa(e, 1, "teste", "bau");   // mais que o antigo máximo (47): o baú não recusa
        Se(Equip.ItensNoBau(e) == 60, $"baú deveria contar 60 itens (conta {Equip.ItensNoBau(e)})");
        Se(Equip.LocalParaNovo(e, "linha") == "bag", "peça/linha não tem limite na bag");
        Se(Equip.PipasExtrasNaBagMax == 1 && Equip.BauSemLimite, "constantes do espaço mudaram sem ordem do Eduardo");

        // 3) objetos (roupa/boné/mochila) entram e saem do baú; o vestido não entra
        Se(!Equip.MoverObjeto(e, "bone_ny", "bau", true, out _), "boné vestido não pode ir para o baú");
        Se(Equip.MoverObjeto(e, "bone_ny", "bau", false, out _) && Equip.ObjetoNoBau(e, "bone_ny"), "boné não foi para o baú");
        Se(Equip.ItensNoBau(e) == 61, "o objeto guardado não contou no baú");
        Se(Equip.MoverObjeto(e, "bone_ny", "bag", false, out _) && !Equip.ObjetoNoBau(e, "bone_ny"), "boné não voltou para a bag");

        // 3b) diárias: domingo com a bag cheia entrega e a pipa vai para o baú (antes recusava)
        var d = new PipaVerse.Diarias.EstadoDiarias();
        var eq2 = new EstadoEquipamento(); Equip.Inicial(eq2);
        Equip.CriarPipa(eq2, 1, "teste", "bag");   // a pipa extra: bag cheia
        // semana completa até sábado + domingo feito e aceito
        int domingo = 0; for (int dia = 1; dia < 30; dia++) if (PipaVerse.Diarias.RegrasDiarias.DiaDaSemana(dia) == 6) { domingo = dia; break; }
        d.dia = domingo; for (int k = 0; k < 6; k++) d.feitasSemana[k] = true;
        d.aceita = true; d.feita = true;
        var r = PipaVerse.Diarias.RegrasDiarias.Entregar(d, eq2);
        Se(r.pago && r.pipaSemanal && r.noBau && r.recebidos.Count == 2 && r.recebidos[1].local == "bau", $"diária com a bag cheia: pago={r.pago} pipa={r.pipaSemanal} noBau={r.noBau}");

        // 3c) online: Continuar do online com personagem também abre o quarto (CenaDaEscolha + EntrarOnline)
        var online = typeof(TelaAbertura).GetMethod("OnlineComPersonagem", BindingFlags.NonPublic | BindingFlags.Static);
        Se(online != null, "falta TelaAbertura.OnlineComPersonagem (save online -> quarto)");
        var entrarOnline = System.Type.GetType("PipaVerse.Jogo, Assembly-CSharp")?.GetMethod("EntrarOnline", BindingFlags.NonPublic | BindingFlags.Instance);
        Se(entrarOnline != null, "Jogo.EntrarOnline sumiu");

        // 4) save antigo (sem o campo novo) carrega com tudo na bag
        var velho = JsonUtility.FromJson<EstadoEquipamento>("{\"itens\":[],\"pipa\":\"\",\"carretel\":\"\",\"maiorNivel\":1,\"nivelBau\":2,\"proxUid\":1}");
        Se(velho != null && velho.objetosNoBau != null && velho.objetosNoBau.Count == 0, "save antigo não carrega o baú vazio");

        return f.Count == 0 ? "OK t04: Continuar=quarto (história e online), bag 1 pipa extra, baú sem limite, diária com bag cheia vai ao baú, objetos no baú, save antigo" : "FALHA t04: " + string.Join(" | ", f);
    }
}
