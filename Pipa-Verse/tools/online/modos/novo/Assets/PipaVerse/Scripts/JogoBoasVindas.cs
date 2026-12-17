using Newtonsoft.Json.Linq;
using PipaVerse.Demo;
using PipaVerse.Historia;
using PipaVerse.Online;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// 01/12/2026 (Eduardo, decisão 6: "mochila conquistada numa missão"; Bíblia: "Conquista a mochila básica em uma missão"): no Modo
    /// Online a conta nasce sem mochila e a primeira conversa com a Dona Cida (sistema das diárias, JogoDiarias.cs) é a MISSÃO DE
    /// BOAS-VINDAS: ela pede para buscar uma encomenda na Reelo Wear (o mesmo caminho da tarefa "roupa": balcão da loja de roupas,
    /// marcador azul "C" e GPS) e, na entrega, a encomenda era a mochila azul e laranja de presente. Uma vez por conta, conferida pelo
    /// servidor (boas_vindas_aceitar / boas_vindas_concluir: a missão é da conta que aceitou, 60 s no mínimo entre aceitar e entregar
    /// e a mochila só sai uma vez). Depois disso as diárias seguem como sempre. No Modo História nada daqui roda.
    /// </summary>
    public partial class Jogo
    {
        const string ITEM_ENCOMENDA = "missao_encomenda_cida";
        Interativo pacoteBoasVindas;
        bool boasVindasMontada;
        const string MARCA_BV = "boas_vindas_alvo";

        /// <summary>Online, com o estado da conta baixado e a mochila ainda não conquistada.</summary>
        bool BoasVindasPendente => ModoJogo.Online && EntradaOnline.UltimoEstado != null && !EntradaOnline.TemMochila
                                   && !((bool?)EntradaOnline.BoasVindas?["concluida"] ?? false);

        bool BoasVindasAceita => (bool?)EntradaOnline.BoasVindas?["aceita"] ?? false;

        void FalarBoasVindas(System.Action fim)
        {
            if (Catalogo.De(ITEM_ENCOMENDA) == null)
                Catalogo.Itens.Add(new Catalogo.Item { id = ITEM_ENCOMENDA, nome = "Encomenda da Dona Cida", tipo = "missao", preco = 0, descricao = "Encomenda da Dona Cida — Item de missão" });
            if (BoasVindasAceita && estado.Tem(ITEM_ENCOMENDA)) { EntregarBoasVindas(fim); return; }
            if (BoasVindasAceita) { dialogo.Falar(fim, Dialogo.F("Dona Cida", "A encomenda está separada na Reelo Wear, é só pedir no balcão.")); return; }
            dialogo.Falar(() =>
            {
                escolhaDiarias.Perguntar("Dona Cida", "Missão de boas-vindas · Recompensa: surpresa", new[] { "Aceitar", "Agora não" }, k =>
                {
                    if (k != 0) { fim(); return; }
                    LojaServidor.Chamar("boas_vindas_aceitar", new JObject(), r =>
                    {
                        if (this == null) return;
                        LojaServidor.Aplicar(estado, r);
                        MontarBoasVindas();
                        hud.Toast("Missão de boas-vindas · Busque a encomenda da Dona Cida na Reelo Wear", "neutro", 4f);
                        fim();
                    }, erro => { if (this != null) hud.Toast(erro, "ruim", 3.5f); fim(); });
                });
            }, Dialogo.F("Dona Cida", "Oi! Você é novo aqui na Vila, né? Seja bem-vindo!"),
               Dialogo.F("Dona Cida", "Deixei uma encomenda separada na Reelo Wear e preciso de alguém de confiança para buscar. Você me ajuda?"));
        }

        void EntregarBoasVindas(System.Action fim)
        {
            LojaServidor.Chamar("boas_vindas_concluir", new JObject(), r =>
            {
                if (this == null) return;
                estado.itens.Remove(ITEM_ENCOMENDA);
                LojaServidor.Aplicar(estado, r);
                estado.Salvar();
                LimparBoasVindas();
                AplicarEquipamento();   // a mochila aparece nas costas (ColocarAcessorios)
                dialogo.Falar(() =>
                {
                    hud.Toast("Recebido: Mochila azul e laranja · ela guarda seus equipamentos", "bom", 5f);
                    fim();
                }, Dialogo.F("Dona Cida", "Era essa mesmo! Agora a surpresa: a encomenda era para você."),
                   Dialogo.F("Dona Cida", "Uma mochila para guardar suas coisas. Bem-vindo à Vila! Amanhã passa aqui que eu sempre tenho um pedido."));
            }, erro => { if (this != null) dialogo.Falar(fim, Dialogo.F("Dona Cida", erro)); else fim(); });
        }

        void MontarBoasVindas()
        {
            if (boasVindasMontada) return;
            boasVindasMontada = true;
            if (estado.Tem(ITEM_ENCOMENDA)) { gps.MarcarMundo(casaCida); hud.Objetivo("Leve a encomenda para a Dona Cida"); return; }
            gps.MarcarMundo(lojaRoupas);
            hud.Objetivo("Busque a encomenda da Dona Cida na Reelo Wear");
            pacoteBoasVindas = Interativos.Criar("boas_vindas_encomenda", lojaRoupas, "pegar a encomenda da Dona Cida", 1.8f, () =>
            {
                dialogo.Falar(() =>
                {
                    if (!estado.Tem(ITEM_ENCOMENDA)) estado.Adicionar(ITEM_ENCOMENDA);
                    hud.Toast("Encomenda da Dona Cida — Item de missão (na bag)", "bom", 3f);
                    hud.Objetivo("Leve a encomenda para a Dona Cida");
                    gps.MarcarMundo(casaCida);
                    if (pacoteBoasVindas != null) pacoteBoasVindas.ativo = false;
                }, Dialogo.F("Vendedora da loja de roupas", "A encomenda da Dona Cida está aqui. Pode levar, ela já pagou."));
            });
            pacoteBoasVindas.ativo = false;   // só por dentro da loja (AtualizarBoasVindas põe no balcão)
        }

        void LimparBoasVindas()
        {
            if (pacoteBoasVindas != null) Destroy(pacoteBoasVindas.gameObject);
            pacoteBoasVindas = null;
            boasVindasMontada = false;
            gps?.RemoverMarcador(MARCA_BV);
            if (!MotorHistoria.EmMissao) { hud.Objetivo("", false); gps.Limpar(); }
        }

        /// <summary>A cada meio segundo (LacoDiarias): monta a missão aceita (também depois de voltar ao jogo), põe a encomenda no balcão e o "C" no mapa.</summary>
        void AtualizarBoasVindas()
        {
            if (!BoasVindasPendente) { if (boasVindasMontada) LimparBoasVindas(); return; }
            if (!BoasVindasAceita) return;
            if (!boasVindasMontada) MontarBoasVindas();
            bool comEncomenda = estado.Tem(ITEM_ENCOMENDA);
            if (pacoteBoasVindas != null && !comEncomenda)
            {
                Transform sala = null;
                bool naLoja = DentroDeLoja && interiorAtual == "roupas" && salas.TryGetValue("roupas", out sala) && sala != null;
                pacoteBoasVindas.ativo = naLoja;
                if (naLoja) { var b = sala.Find("balcao"); if (b != null) pacoteBoasVindas.transform.position = b.position + b.right * 0.6f; }
            }
            gps.MarcadorMissao(MARCA_BV, "Missão de boas-vindas · " + (comEncomenda ? "leve a encomenda para a Dona Cida" : "busque a encomenda na Reelo Wear"),
                "secundaria", comEncomenda ? casaCida : lojaRoupas, "C");
        }

        /// <summary>Linha da lista de missões do mapa enquanto a mochila não foi conquistada.</summary>
        string LinhaBoasVindas() => !BoasVindasAceita ? "Missão de boas-vindas — fale com a Dona Cida"
            : estado.Tem(ITEM_ENCOMENDA) ? "Missão de boas-vindas — leve a encomenda para a Dona Cida" : "Missão de boas-vindas — busque a encomenda na Reelo Wear";

        /// <summary>
        /// 01/12/2026 (Termos, seção 11: aviso, silêncio no chat, suspensão, banimento): avisos da moderação ainda não lidos (conta_estado
        /// .moderacao.avisos) aparecem uma vez ao entrar no online; depois a conta marca como lidos (moderacao_avisos_lidos).
        /// </summary>
        void MostrarAvisosModeracao()
        {
            if (!ModoJogo.Online || !(EntradaOnline.UltimoEstado?["moderacao"]?["avisos"] is JArray avisos) || avisos.Count == 0) return;
            var falas = new System.Collections.Generic.List<Dialogo.Fala>();
            foreach (var a in avisos) falas.Add(Dialogo.F("Pipa Verso · aviso da moderação", (string)a["motivo"] ?? "Você recebeu um aviso por descumprir os Termos de Uso."));
            falas.Add(Dialogo.F("Pipa Verso · aviso da moderação", "Se repetir, a conta pode ser silenciada no chat, suspensa ou banida. Para recorrer, escreva para o e-mail de contato."));
            dialogo.Falar(() => LojaServidor.Chamar("moderacao_avisos_lidos", new JObject(), r => { if (EntradaOnline.UltimoEstado?["moderacao"] is JObject m) m["avisos"] = new JArray(); }, erro => { }), falas.ToArray());
        }
    }
}
