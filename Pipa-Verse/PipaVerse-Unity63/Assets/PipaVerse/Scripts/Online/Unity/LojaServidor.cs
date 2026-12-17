using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Linq;
using PipaVerse.Demo;
using PipaVerse.Historia;
using UnityEngine;

namespace PipaVerse.Online
{
    /// <summary>
    /// 01/12/2026 (Eduardo, decisão 8: "todas as lojas no Modo Online e no Modo História"; carteira autoritativa no servidor): no
    /// Modo Online toda compra, venda, serviço e troca de equipamento/manobra/visual vai para a rota do servidor (módulo Nakama,
    /// tools/online/servidor/modulo/src) e a resposta é copiada para o <see cref="EstadoDemo"/> do online (que vira só um cache).
    /// O Modo História nunca chama nada daqui. Não é MonoBehaviour.
    ///
    /// pedidoId: o pedido que leva "pedidoId" (vazio) recebe um id novo; se a resposta for falha de rede/servidor fora/conflito e o
    /// jogador repetir o MESMO pedido, vai o MESMO id (o servidor aplica cada id uma vez só: nunca cobra duas vezes).
    /// </summary>
    public static class LojaServidor
    {
        /// <summary>Um pedido no ar (a tela não manda outro até a resposta chegar).</summary>
        public static bool Ocupado { get; private set; }

        public const string Esperando = "Falando com o servidor...";

        /// <summary>pedido (sem o pedidoId) -> pedidoId ainda sem resposta definitiva.</summary>
        static readonly Dictionary<string, string> pendentes = new Dictionary<string, string>();

        static readonly JsonSerializer leitor = JsonSerializer.Create(new JsonSerializerSettings
        {
            Converters = { new StringEnumConverter() },
            ObjectCreationHandling = ObjectCreationHandling.Replace,
            MissingMemberHandling = MissingMemberHandling.Ignore,
            NullValueHandling = NullValueHandling.Ignore,
        });

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Zerar() { Ocupado = false; pendentes.Clear(); }

        /// <summary>
        /// Chama a rota (sempre do thread principal; a resposta volta no thread principal pelo contexto do Unity). Lido: só leitura
        /// (pode repetir sozinho). <paramref name="ok"/> recebe a resposta; <paramref name="falha"/> a frase em português.
        /// </summary>
        public static async void Chamar(string rota, JObject pedido, Action<JToken> ok, Action<string> falha, bool leitura = false)
        {
            pedido ??= new JObject();
            string chave = null;
            if (pedido.ContainsKey("pedidoId"))
            {
                var semId = (JObject)pedido.DeepClone(); semId.Remove("pedidoId");
                chave = rota + "|" + semId.ToString(Formatting.None);
                if (!pendentes.TryGetValue(chave, out var id)) { id = ContaOnline.NovoPedidoId(); pendentes[chave] = id; }
                pedido["pedidoId"] = id;
            }
            if (!OnlineJogo.Conta.Logado) { falha?.Invoke("Abra o Pipa Verso pelo launcher."); return; }
            Ocupado = true;
            JToken r;
            try
            {
                r = await OnlineJogo.Conta.Cliente.ChamarRpc(rota, pedido, leitura || chave != null);
            }
            catch (ErroOnline e)
            {
                Ocupado = false;
                if (chave != null && !e.Transitorio) pendentes.Remove(chave);   // recusa da regra: o próximo clique é outro pedido
                Debug.LogWarning($"[LojaServidor] {rota}: {e}");
                falha?.Invoke(e.MensagemJogador);
                return;
            }
            catch (Exception e)
            {
                Ocupado = false;
                Debug.LogWarning($"[LojaServidor] {rota}: {e.Message}");
                falha?.Invoke("Não deu para falar com o servidor. Tente de novo.");
                return;
            }
            Ocupado = false;
            if (chave != null) pendentes.Remove(chave);
            try { ok?.Invoke(r); }
            catch (Exception e) { Debug.LogException(e); }
        }

        /// <summary>Gastou ou ganhou moeda nesta resposta (para o som das moedas)?</summary>
        public static bool Pagou(JToken r) =>
            r is JObject o && ((bool?)o["comprado"] == true || (bool?)o["vendido"] == true || (bool?)o["recuperada"] == true
                               || (bool?)o["completada"] == true || (bool?)o["pago"] == true || (bool?)o["convertido"] == true);

        /// <summary>Resposta de um pedido que já tinha sido aplicado (mesmo pedidoId): nada foi cobrado de novo.</summary>
        public static bool Repetido(JToken r) => r is JObject o && (bool?)o["repetido"] == true;

        /// <summary>
        /// Copia para o estado o que veio na resposta: saldo, itens, equip, visual, estado de uma loja ("estado" + loja do pedido),
        /// lojas (as três). <paramref name="inicial"/> (conta_estado ao entrar): a roupa de cima/baixo do servidor só vale se não for
        /// vazia (a do avatar criado continua).
        /// </summary>
        public static void Aplicar(EstadoDemo e, JToken resposta, string loja = null, bool inicial = false)
        {
            if (e == null || !(resposta is JObject r)) return;
            if (!ReferenceEquals(resposta, EntradaOnline.UltimoEstado)) EntradaOnline.Atualizar(resposta);   // a criação do personagem reaplica o último
            if (r["saldo"] is JObject s)
            {
                if (s["coins"] != null) e.reeloCoins = (int)s["coins"];
                if (s["rubis"] != null) e.reeloRubis = (int)s["rubis"];
            }
            if (r["itens"] is JArray itens)
            {
                // o que só o jogo tem (itens de missão, visual da barbearia sem Genies) continua; o resto é o do servidor
                var novos = new List<string>();
                foreach (var t in itens) { var id = (string)t; if (!string.IsNullOrEmpty(id) && !novos.Contains(id)) novos.Add(id); }
                foreach (var id in e.itens) if (SoDoJogo(id) && !novos.Contains(id)) novos.Add(id);
                e.itens = novos;
            }
            if (r["equip"] is JObject eq) AplicarEquip(e, eq);
            if (r["visual"] is JObject v)
            {
                string Campo(string nome, string atual) => v[nome] != null && v[nome].Type != JTokenType.Null ? (string)v[nome] : atual;
                e.pipaModelo = Campo("pipaModelo", e.pipaModelo);
                e.linha = Campo("linha", e.linha);
                e.rabiola = Campo("rabiola", e.rabiola);
                e.bone = Campo("bone", e.bone);
                e.bag = Campo("bag", e.bag);
                var cima = Campo("roupaCima", e.roupaCima); var baixo = Campo("roupaBaixo", e.roupaBaixo);
                if (!inicial || !string.IsNullOrEmpty(cima)) e.roupaCima = cima;
                if (!inicial || !string.IsNullOrEmpty(baixo)) e.roupaBaixo = baixo;
            }
            if (r["lojas"] is JObject lojas)
                foreach (var p in lojas.Properties()) AplicarLoja(e, p.Name, p.Value as JObject);
            if (loja != null && r["estado"] is JObject est) AplicarLoja(e, loja, est);
            if (r["rodaVila"] is JObject rv) RodaVila.AplicarDoServidor(e, rv);   // 09/12/2026: missões "A roda da Vila" (missoes.ts)
        }

        /// <summary>Itens que o servidor não conhece e que ficam no save do jogo (missão da Dona Cida, visual sem Genies).</summary>
        static bool SoDoJogo(string id) => !string.IsNullOrEmpty(id) && (id.StartsWith("missao_") || id.StartsWith("visual_"));

        static void AplicarEquip(EstadoDemo e, JObject eq)
        {
            var antes = e.equip ?? new EstadoEquipamento();
            eq = (JObject)eq.DeepClone();
            // material vazio ou desconhecido (peça sem skin) não é um MaterialPipa: fica o padrão do jogo (Papel)
            if (eq["itens"] is JArray its)
                foreach (var it in its)
                    if (it is JObject o && o["material"] != null && !Enum.TryParse<MaterialPipa>((string)o["material"], out _)) o.Remove("material");
            var novo = eq.ToObject<EstadoEquipamento>(leitor) ?? new EstadoEquipamento();
            novo.migrado = true;   // veio do servidor: nada a migrar do save antigo
            novo.skins ??= new List<string>();
            novo.coresCarretel ??= new List<string>();
            novo.corCarretel ??= "";
            // campos que só o jogo tem por peça (formato/vareta do modelo) continuam quando a peça é a mesma
            foreach (var it in novo.itens)
            {
                var velho = antes.itens.Find(x => x.uid == it.uid);
                if (velho == null) continue;
                if (string.IsNullOrEmpty(it.formato)) it.formato = velho.formato;
                if (string.IsNullOrEmpty(it.vareta)) it.vareta = velho.vareta;
            }
            e.equip = novo;
        }

        static void AplicarLoja(EstadoDemo e, string loja, JObject j)
        {
            if (j == null) return;
            var s = JsonSerializer.Create(new JsonSerializerSettings { ObjectCreationHandling = ObjectCreationHandling.Replace, NullValueHandling = NullValueHandling.Ignore });
            // só os campos de compra vêm do servidor; a posição da bike/skate (onde, x, y, z, yaw) é do jogo e continua
            switch (loja)
            {
                case "bike": e.bike ??= new EstadoBike(); using (var rd = j.CreateReader()) s.Populate(rd, e.bike); Bike.Normalizar(e.bike); break;
                case "skate": e.skate ??= new EstadoSkate(); using (var rd = j.CreateReader()) s.Populate(rd, e.skate); SkateLoja.Normalizar(e.skate); break;
                case "pipa": e.pipaManobras ??= new EstadoPipaManobras(); using (var rd = j.CreateReader()) s.Populate(rd, e.pipaManobras); PipaManobras.Normalizar(e.pipaManobras); break;
            }
        }

        /// <summary>Campo do visual do servidor para um tipo do Catalogo do jogo ("" = não vai no visual: peças do avatar, visual).</summary>
        public static string CampoVisual(string tipo, string parte = null)
        {
            switch (tipo)
            {
                case "pipa": return "pipaModelo";
                case "linha": return "linha";
                case "rabiola": return "rabiola";
                case "bone": return "bone";
                case "bag": return "bag";
                case "roupa": return parte == "baixo" ? "roupaBaixo" : "roupaCima";
                default: return "";
            }
        }
    }
}
