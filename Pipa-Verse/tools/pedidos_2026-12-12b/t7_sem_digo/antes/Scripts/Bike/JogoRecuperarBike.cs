using Newtonsoft.Json.Linq;
using PipaVerse.Demo;
using PipaVerse.Historia;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// 03/11/2026 (vídeo Bike_recuperar, Eduardo: "eu morri lá, fui pra minha casa, minha bicicleta foi pra onde? Ficou lá.
    /// Tinha que ter a opção de recuperar a bike: pago uma tachinha e retira a bike"). Recuperação PAGA da bike perdida:
    /// a bike que o jogador usou por último (a dele ou uma BMX pública do mapa — no vídeo ele andava numa pública e a dele
    /// estava na garagem, por isso a aba Serviços dizia "Nada por aqui ainda") ou, sem ela, a bike dele largada na rua.
    /// Conta como perdida quando está longe do jogador (ParametrosBikeQueda.distanciaMinRecuperar) e ninguém está em cima.
    /// Pagando a taxa (ParametrosBikeQueda.taxaRecuperar, Reelo Coins) ela volta em pé, do jeito que estava, para a frente da
    /// bicicletaria onde o jogador está ou para casa (a dele vai para a garagem; a pública fica na frente do portão).
    /// Ganchos: <see cref="ConfigurarRecuperarBike"/> (uma vez, no ConfigurarEquipamento) cria a opção na frente de casa e o
    /// vigia que guarda a última bike usada; a loja chama <see cref="PodeRecuperarBike"/> / <see cref="RecuperarBikePaga"/>.
    /// </summary>
    public partial class Jogo
    {
        Bicicleta ultimaBikeUsada;
        Interativo casaRecuperarBike;
        /// <summary>01/12/2026 (Modo Online): o servidor já cobrou a taxa (bike_recuperar); agora só traz a bike.</summary>
        bool recuperandoNoServidor;

        /// <summary>Taxa da recuperação (Reelo Coins), do ParametrosBikeQueda.</summary>
        public int TaxaRecuperarBike => Mathf.Max(0, ParametrosBikeQueda.Padrao.taxaRecuperar);

        /// <summary>A bike que a recuperação traria agora (null = nenhuma perdida).</summary>
        public Bicicleta BikeParaRecuperar()
        {
            if (jogador == null) return null;
            var b = ultimaBikeUsada != null ? ultimaBikeUsada : minhaBike;
            if (b == null || b.Montada) return null;
            if (b == minhaBike && estado.bike.onde == "garagem") return null;   // guardada em casa não está perdida
            var d = b.transform.position - jogador.transform.position; d.y = 0f;
            return d.magnitude >= ParametrosBikeQueda.Padrao.distanciaMinRecuperar ? b : null;
        }

        /// <summary>Dá para recuperar agora? <paramref name="motivo"/> diz por que não (ou o preço, quando dá).</summary>
        public bool PodeRecuperarBike(out string motivo)
        {
            var b = BikeParaRecuperar();
            if (b == null) { motivo = "Nenhuma bike perdida longe de você."; return false; }
            if (estado.reeloCoins < TaxaRecuperarBike) { motivo = $"Faltam {TaxaRecuperarBike - estado.reeloCoins} Reelo Coins."; return false; }
            motivo = $"Recuperar bike ({TaxaRecuperarBike} Reelo Coins)";
            return true;
        }

        /// <summary>
        /// Cobra a taxa e traz a bike perdida, em pé. <paramref name="paraCasa"/> = true: garagem (a do jogador) ou frente do
        /// portão; false: frente da bicicletaria mais perto do jogador. Devolve false (sem cobrar) se não deu.
        /// </summary>
        public bool RecuperarBikePaga(bool paraCasa, out string msg)
        {
            if (!PodeRecuperarBike(out msg)) return false;
            if (ModoJogo.Online && !recuperandoNoServidor) return RecuperarBikeNoServidor(paraCasa, out msg);
            var b = BikeParaRecuperar();
            var prm = ParametrosBikeQueda.Padrao;
            BikeTombada.Levantar(b);                    // deitada/caindo: volta em pé antes de mudar de lugar
            bool minha = b == minhaBike;
            if (paraCasa && minha && SalaCasa() != null)
            {
                GuardarBikeNaGaragem(b);
                estado.bike.onde = "garagem";
                msg = "Sua bike está na garagem de casa, do jeito que estava.";
            }
            else
            {
                var aqui = paraCasa ? PORTAO_CASA_FORA + prm.casaBikeDesloc : PontoLoja("loja_bikes_", jogador.transform.position, bicicletariaFora);
                float yaw = Tri.YawDe(Vector3.forward);
                b.Estacionar(aqui, yaw);
                if (minha)
                {
                    var p = b.transform.position;
                    estado.bike.onde = paraCasa ? "rua" : "bicicletaria"; estado.bike.yaw = yaw; estado.bike.x = p.x; estado.bike.y = p.y; estado.bike.z = p.z;
                }
                msg = paraCasa ? "A bike está na frente da sua casa." : "A bike está na frente da bicicletaria, do jeito que estava.";
            }
            if (minha) ultimaPosSalva = b.transform.position;
            estado.reeloCoins -= TaxaRecuperarBike;
            PipaVerse.Audio.SonsCidade.Moedas();
            estado.Salvar();
            Debug.Log($"[RecuperarBike] {b.name} → {(paraCasa ? "casa" : "bicicletaria")} por {TaxaRecuperarBike} RC");
            return true;
        }

        /// <summary>
        /// 01/12/2026 (Modo Online, carteira no servidor): a taxa é cobrada pela rota bike_recuperar; com "pago", a bike vem (o mesmo
        /// caminho de <see cref="RecuperarBikePaga"/>) e o saldo passa a ser o do servidor. Devolve false na hora ("Falando com o
        /// servidor..."): o resultado chega num aviso.
        /// </summary>
        bool RecuperarBikeNoServidor(bool paraCasa, out string msg)
        {
            msg = Online.LojaServidor.Esperando;
            if (Online.LojaServidor.Ocupado) return false;
            Online.LojaServidor.Chamar("bike_recuperar", new JObject { ["pedidoId"] = "" }, r =>
            {
                if (this == null) return;
                if ((bool?)r["pago"] != true && !Online.LojaServidor.Repetido(r)) { hud?.Toast("A bike não foi recuperada. Tente de novo.", "ruim"); return; }
                recuperandoNoServidor = true;
                bool ok;
                string m;
                try { ok = RecuperarBikePaga(paraCasa, out m); }
                finally { recuperandoNoServidor = false; }
                Online.LojaServidor.Aplicar(estado, r);
                estado.Salvar();
                hud?.Moedas(estado.reeloCoins, estado.reeloRubis);
                hud?.Toast(m, ok ? "bom" : "ruim");
            }, erro => { if (this != null) hud?.Toast(erro, "ruim"); });
            return false;
        }

        /// <summary>Uma vez (ConfigurarEquipamento, depois do CriarMinhaBike): opção na frente de casa + vigia da última bike usada.</summary>
        public void ConfigurarRecuperarBike()
        {
            var prm = ParametrosBikeQueda.Padrao;
            if (casaRecuperarBike == null)
            {
                casaRecuperarBike = Interativos.Criar("casa_recuperar_bike", PORTAO_CASA_FORA + prm.casaOpcaoDesloc, "recuperar a bike", prm.casaOpcaoAlcance, () =>
                {
                    if (tela != TelaDemo.Jogo || MotorHistoria.EmCena) return;
                    bool ok = RecuperarBikePaga(true, out var m);
                    hud?.Toast(m, ok ? "bom" : "ruim");
                });
                casaRecuperarBike.ativo = false;
            }
            var v = GetComponent<RecuperarBikeVigia>(); if (v == null) v = gameObject.AddComponent<RecuperarBikeVigia>();
            v.jogo = this;
        }

        /// <summary>A cada quadro (RecuperarBikeVigia): guarda a última bike montada e liga/desliga a opção da casa.</summary>
        internal void AtualizarRecuperarBike()
        {
            if (jogador == null) return;
            var pd = jogador.GetComponent<Pedalar>();
            if (pd != null && pd.Ativo && pd.Bike != null) ultimaBikeUsada = pd.Bike;
            if (casaRecuperarBike != null)
            {
                bool tem = BikeParaRecuperar() != null;
                casaRecuperarBike.ativo = tem;
                if (tem) casaRecuperarBike.rotulo = $"recuperar a bike ({TaxaRecuperarBike} Reelo Coins)";
            }
        }
    }

    /// <summary>03/11/2026: chama o Jogo.AtualizarRecuperarBike a cada quadro (criado pelo Jogo.ConfigurarRecuperarBike).</summary>
    public class RecuperarBikeVigia : MonoBehaviour
    {
        [System.NonSerialized] public Jogo jogo;
        void Update() { if (jogo != null) jogo.AtualizarRecuperarBike(); }
    }
}
