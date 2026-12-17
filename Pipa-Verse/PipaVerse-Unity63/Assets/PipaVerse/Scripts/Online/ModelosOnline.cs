using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;

namespace PipaVerse.Online
{
    // Formas das respostas do servidor (tools/online/servidor/modulo/src). Nomes dos campos iguais aos do servidor.

    /// <summary>Saldo da carteira: Reelo Coins e Reelo Rubis.</summary>
    [Serializable]
    public sealed class SaldoOnline
    {
        public int coins;
        public int rubis;
    }

    /// <summary>Pacote de Rubis vendido no site (só para mostrar; a compra é pelo site).</summary>
    [Serializable]
    public sealed class PacoteRubiOnline
    {
        public string id = "";
        public int rubis;
        public int precoCentavos;
    }

    /// <summary>Uma peça de pipa (mesma forma do ItemEq do servidor e do equipamento do jogo).</summary>
    [Serializable]
    public sealed class ItemEquipOnline
    {
        public string uid = "";
        /// <summary>pipa, armacao, vela, cabresto, rabiola, reforcos, linha, carretel.</summary>
        public string tipo = "";
        public int nivel;
        public int metros;
        public string origem = "";
        public bool protegido;
        /// <summary>uid da peça onde está montada ("" = solta).</summary>
        public string dentro = "";
        /// <summary>"bag" ou "bau".</summary>
        public string local = "";
        public string nome = "";
        /// <summary>Comprada com o saldo inicial: não vai para outra conta pela troca.</summary>
        public bool semTroca;
    }

    /// <summary>Equipamento de pipa da conta (mesma forma do EstadoEquipamento do jogo).</summary>
    [Serializable]
    public sealed class EquipamentoOnline
    {
        public List<ItemEquipOnline> itens = new List<ItemEquipOnline>();
        /// <summary>uid da pipa equipada.</summary>
        public string pipa = "";
        /// <summary>uid do carretel equipado.</summary>
        public string carretel = "";
        public int maiorNivel;
        public int nivelBau;
        public int proxUid;
        public List<string> skins = new List<string>();
    }

    /// <summary>O que o jogador está usando (mesmos campos do EstadoDemo).</summary>
    [Serializable]
    public sealed class VisualOnline
    {
        public string pipaModelo = "";
        public string linha = "";
        public string rabiola = "";
        public string bone = "";
        public string bag = "";
        public string roupaCima = "";
        public string roupaBaixo = "";
    }

    /// <summary>Resposta de conta_estado: tudo que o jogo precisa ao entrar.</summary>
    [Serializable]
    public sealed class EstadoConta
    {
        public SaldoOnline saldo = new SaldoOnline();
        /// <summary>Ids do catálogo que a conta tem (skins, bonés, mochilas...).</summary>
        public List<string> itens = new List<string>();
        public EquipamentoOnline equip = new EquipamentoOnline();
        public VisualOnline visual = new VisualOnline();
        /// <summary>Progresso da campanha (mesma forma do EstadoCampanha do jogo); fica em JSON até ligar no jogo.</summary>
        public JToken campanha;
        /// <summary>Faixa de idade: ate8, 9a12, 13a15, 16a17, 18mais ("" = nascimento não informado).</summary>
        public string faixa = "";
        public bool nascimentoInformado;
        /// <summary>Chat permitido: livre, filtrado, frases, desligado.</summary>
        public string chat = "";
        /// <summary>Pode gastar Rubis (18+ ou liberado pelo responsável).</summary>
        public bool gastarRubis;
        /// <summary>Motivo de não poder entrar na cidade online ("" = pode). Ex.: "informe a data de nascimento".</summary>
        public string bloqueio = "";
        public List<PacoteRubiOnline> pacotesRubi = new List<PacoteRubiOnline>();
        public int coinsPorRubi;

        /// <summary>Pode entrar na cidade online agora?</summary>
        public bool PodeEntrarNaCidade => string.IsNullOrEmpty(bloqueio);

        /// <summary>A conta tem o item do catálogo?</summary>
        public bool Tem(string item) => itens != null && itens.Contains(item);
    }

    /// <summary>Resposta de conta_nascimento.</summary>
    [Serializable]
    public sealed class RespostaNascimento
    {
        public string faixa = "";
        public string chat = "";
        public string bloqueio = "";
    }

    /// <summary>Resposta de loja_comprar.</summary>
    [Serializable]
    public sealed class RespostaCompra
    {
        /// <summary>
        /// true = cobrou agora. false = este pedidoId já tinha sido aplicado (repetição): nada foi cobrado de novo;
        /// confira <see cref="itens"/> para ver o item.
        /// </summary>
        public bool comprado;
        public SaldoOnline saldo = new SaldoOnline();
        public List<string> itens = new List<string>();
    }

    /// <summary>Resposta de rubi_para_coin.</summary>
    [Serializable]
    public sealed class RespostaConversao
    {
        /// <summary>true = converteu agora; false = pedidoId repetido (nada mudou de novo).</summary>
        public bool convertido;
        public SaldoOnline saldo = new SaldoOnline();
    }

    /// <summary>Moeda de uma compra.</summary>
    public enum MoedaOnline { Coins, Rubis }
}
