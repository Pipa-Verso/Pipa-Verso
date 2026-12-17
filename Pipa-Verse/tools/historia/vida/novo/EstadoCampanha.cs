using System.Collections.Generic;
using PipaVerse.Demo;

namespace PipaVerse.Historia
{
    /// <summary>
    /// Progresso da campanha (Bíblia Mestra Parte 1, "História completa integrada"). Fica dentro do save do jogador
    /// (EstadoDemo.campanha). As escolhas não criam finais incompatíveis: são guardadas como chave=valor e lidas
    /// pelos capítulos seguintes (confiança, diálogos, foto da vitória, última resenha).
    /// </summary>
    [System.Serializable]
    public class EstadoCampanha
    {
        /// <summary>Tutorial básico concluído: libera a campanha (Bíblia P1 — "A história é liberada após esse tutorial básico").</summary>
        public bool tutorialBasico;
        public bool prologoConcluido;
        /// <summary>Capítulo e missão em andamento ("" = nenhuma); passo = último passo de topo concluído (checkpoint).</summary>
        public string capitulo = "";
        public string missao = "";
        public int passo;
        /// <summary>Onde o jogador estava ao começar a missão em andamento (vida zerada volta para cá — 16/10/2026).</summary>
        public UnityEngine.Vector3 inicioMissao;
        public float inicioYaw;
        public bool temInicioMissao;
        /// <summary>Progressão narrativa 0..11 (Bíblia P1 §11 — distinta dos níveis 1–10 de equipamento).</summary>
        public int nivelNarrativo;
        public List<string> missoesConcluidas = new List<string>();
        public List<string> capitulosConcluidos = new List<string>();
        /// <summary>"chave=valor" (JsonUtility não serializa dicionário).</summary>
        public List<string> escolhas = new List<string>();
        /// <summary>Troféus narrativos: amarela, azul, verde, cinza, branca, dourada (não são ranking online).</summary>
        public List<string> pipinhas = new List<string>();
        // identidade da equipe (Missão 3.5): permanente na campanha, ajustável antes do online
        public string equipeNome = "", equipeSimbolo = "", equipeCores = "", equipeFrase = "";
        /// <summary>Nome da primeira pipa (Missão 2.3).</summary>
        public string primeiraPipa = "";

        public string Escolha(string chave)
        {
            string p = chave + "=";
            foreach (var e in escolhas) if (e.StartsWith(p)) return e.Substring(p.Length);
            return "";
        }

        public void Gravar(string chave, string valor)
        {
            string p = chave + "=";
            escolhas.RemoveAll(e => e.StartsWith(p));
            escolhas.Add(p + valor);
        }

        public bool Concluiu(string missaoId) => missoesConcluidas.Contains(missaoId);
    }

    /// <summary>
    /// Reelo Coins (ganhos jogando) e Reelo Rubi (premium) — Bíblia P1 "Moedas, lojas…". Cada crédito/débito tem um
    /// id; o mesmo id nunca é aplicado duas vezes (cliques repetidos, reconexão, reabrir tela — exigência das
    /// Partes 1 e 2). Débito sem saldo não acontece.
    /// </summary>
    public static class Carteira
    {
        /// <summary>Aplica o movimento uma única vez. Devolve false se o id já foi usado ou se falta saldo.</summary>
        public static bool Aplicar(EstadoDemo e, string id, int coins, int rubis)
        {
            if (string.IsNullOrEmpty(id) || e.transacoes.Contains(id)) return false;
            if (e.reeloCoins + coins < 0 || e.reeloRubis + rubis < 0) return false;
            e.reeloCoins += coins;
            e.reeloRubis += rubis;
            e.transacoes.Add(id);
            e.Salvar();
            return true;
        }

        /// <summary>Compra comum na loja (cada clique confirmado é uma compra nova). Devolve false se falta saldo.</summary>
        public static bool Pagar(EstadoDemo e, int coins, int rubis = 0)
        {
            if (coins < 0 || rubis < 0 || e.reeloCoins < coins || e.reeloRubis < rubis) return false;
            e.reeloCoins -= coins;
            e.reeloRubis -= rubis;
            e.Salvar();
            return true;
        }

        public static bool JaAplicado(EstadoDemo e, string id) => e.transacoes.Contains(id);
    }
}
