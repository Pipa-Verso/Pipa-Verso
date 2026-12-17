using System.Collections.Generic;
using PipaVerse.Demo;
using PipaVerse.UI;
using UnityEngine.InputSystem;

namespace PipaVerse
{
    /// <summary>
    /// Botões de manobra em cima do minimapa (17/10/2026, Eduardo): de bike, de skate ou empinando aparecem as quatro vagas
    /// da coleção comprada na loja daquele esporte (Reelo Bikes, Reelo Skate, Reelo Pipas). Teclas 1–4 fazem a manobra da
    /// vaga (na bike o Empinar vai enquanto a tecla estiver segurada, como o C); Tab solta o mouse para clicar no "+" e
    /// trocar a manobra da vaga (trocar é grátis; comprar, só na loja).
    /// </summary>
    public partial class Jogo
    {
        BarraManobras barraManobras;
        readonly ManobraPipa manobraPipa = new ManobraPipa();
        bool escolhendoManobra;
        int vagaPipaAtual = -1;
        static readonly Key[] TeclasVagas = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4 };

        /// <summary>"bike", "skate", "pipa" ou null (a barra some).</summary>
        string ModoManobras()
        {
            if (estado == null || hud == null || gps == null || gps.open || DentroDeLoja || tela != TelaDemo.Jogo) return null;
            if (pedalar != null && pedalar.Ativo) return "bike";
            if (skate != null && skate.Ativo) return "skate";
            if (empinando && pipa.Active) return "pipa";
            return null;
        }

        List<string> VagasDo(string modo)
        {
            switch (modo)
            {
                case "bike": return estado.bike.equipadas;
                case "skate": SkateLoja.Normalizar(estado.skate); return estado.skate.equipadas;
                case "pipa": estado.pipaManobras ??= new EstadoPipaManobras(); PipaManobras.Normalizar(estado.pipaManobras); return estado.pipaManobras.equipadas;
            }
            return null;
        }

        static Manobra DadosManobra(string modo, string id) =>
            modo == "bike" ? Bike.De(id) : modo == "skate" ? SkateLoja.De(id) : modo == "pipa" ? PipaManobras.De(id) : null;

        static bool Executavel(string modo, string id) =>
            modo == "bike" ? Bike.Executaveis.Contains(id) : modo == "skate" ? SkateLoja.Executaveis.Contains(id) : PipaManobras.Executavel(id);

        /// <summary>Um quadro: mostra a barra, lê 1–4 e Tab e enche o aro da manobra em andamento.</summary>
        void AtualizarManobras()
        {
            if (barraManobras == null)
            {
                barraManobras = gameObject.AddComponent<BarraManobras>();
                barraManobras.Configurar(hud.canvas);
                barraManobras.aoClicarVaga = FazerManobra;
                barraManobras.aoClicarMais = EscolherManobra;
            }
            string modo = ModoManobras();
            var vagas = VagasDo(modo);
            barraManobras.Mostrar(modo, vagas, id => DadosManobra(modo, id)?.nome ?? id);
            if (modo == null)
            {
                if (escolhendoManobra) FecharEscolhaManobra();
                barraManobras.Andamento(-1, 0f);
                return;
            }
            // no skate as teclas 1–4 já vão direto para o Skate.vaga (Jogo.Update, sessão do skate): aqui só bike e pipa
            if (modo != "skate")
                for (int i = 0; i < TeclasVagas.Length; i++)
                    if (entrada.TeclaPressionada(TeclasVagas[i])) FazerManobra(i);
            if (entrada.TeclaPressionada(Key.Tab)) { if (escolhendoManobra) FecharEscolhaManobra(); else AbrirEscolhaManobra(); }

            if (modo == "pipa" && manobraPipa.Ativa) barraManobras.Andamento(vagaPipaAtual, manobraPipa.Progresso);
            else if (modo == "bike" && pedalar.empinar) barraManobras.Andamento(vagas.IndexOf("wheelie"), 1f);
            else barraManobras.Andamento(-1, 0f);
        }

        /// <summary>Puxando a linha agora: o botão do jogador ou os puxões da manobra em andamento (a pose do braço segue).</summary>
        bool PuxandoLinha() => entrada.acoes.pull || (manobraPipa.Ativa && (controles.baixar || controles.pull));

        /// <summary>Na bike, a tecla da vaga do Empinar segurada empina (igual ao C).</summary>
        bool WheelieSegurado()
        {
            if (ModoManobras() != "bike") return false;
            int v = estado.bike.equipadas.IndexOf("wheelie");
            return v >= 0 && v < TeclasVagas.Length && entrada.Tecla(TeclasVagas[v]);
        }

        void FazerManobra(int vaga)
        {
            string modo = ModoManobras();
            var vagas = VagasDo(modo);
            if (vagas == null || vaga >= vagas.Count) return;
            string id = vagas[vaga];
            if (string.IsNullOrEmpty(id)) { EscolherManobra(vaga); return; }
            if (modo == "skate") { skate.vaga = vaga; return; }   // o Skate.cs faz a manobra da vaga (clipes do Skater XL)
            var m = DadosManobra(modo, id);
            if (modo == "bike" && id == "wheelie") return;   // segurar a tecla empina (WheelieSegurado)
            if (!Executavel(modo, id)) { hud.Toast($"{m?.nome}: animação em produção. Por enquanto fica na vaga.", "neutro", 2.4f); return; }
            if (modo == "pipa")
            {
                if (pipa.state != EstadoPipa.Voando) { hud.Toast("Manobra só com a pipa voando.", "neutro", 1.8f); return; }
                if (manobraPipa.Ativa) return;
                if (manobraPipa.Iniciar(id, maoLinhaVista)) { vagaPipaAtual = vaga; hud.Toast(m.nome, "bom", 1.2f); }
            }
        }

        void AbrirEscolhaManobra()
        {
            escolhendoManobra = true;
            entrada.SoltarMouse();
            barraManobras.MostrarNomes(true);
        }

        void FecharEscolhaManobra()
        {
            escolhendoManobra = false;
            barraManobras.FecharSeletor();
            barraManobras.MostrarNomes(false);
            if (!entrada.touchMode && everLocked && ModoManobras() != null) entrada.TravarMouse();
        }

        /// <summary>"+" da vaga: lista a coleção daquele esporte para pôr na vaga (trocar é grátis).</summary>
        void EscolherManobra(int vaga)
        {
            string modo = ModoManobras();
            if (modo == null) return;
            if (!escolhendoManobra) AbrirEscolhaManobra();
            var vagas = VagasDo(modo);
            List<string> colecao = modo == "bike" ? estado.bike.colecao : modo == "skate" ? estado.skate.colecao : estado.pipaManobras.colecao;
            var ops = new List<BarraManobras.Opcao>();
            foreach (var id in colecao)
            {
                var m = DadosManobra(modo, id);
                if (m == null) continue;
                int onde = vagas.IndexOf(id);
                string det = onde == vaga ? "nesta vaga" : onde >= 0 ? $"na vaga {onde + 1}" : "na coleção";
                if (!Executavel(modo, id)) det += " · animação em produção";
                if (modo == "bike" && Bike.DePegs.Contains(id) && !Bike.TemPegs(estado.bike)) det += " · precisa de pegs";
                ops.Add(new BarraManobras.Opcao { id = id, nome = m.nome, detalhe = det, nestaVaga = onde == vaga });
            }
            string loja = modo == "bike" ? "Reelo Bikes" : modo == "skate" ? "Reelo Skate" : "Reelo Pipas";
            string titulo = $"Vaga {vaga + 1} · " + (modo == "bike" ? "manobras da bike" : modo == "skate" ? "manobras do skate" : "manobras da pipa");
            barraManobras.AbrirSeletor(vaga, titulo, ops, $"Trocar é grátis. Compre mais manobras na {loja}.", id =>
            {
                string atual = vagas[vaga];
                bool ok; string msg;
                if (id == null)
                {
                    if (string.IsNullOrEmpty(atual)) return;
                    ok = modo == "bike" ? Bike.Desequipar(estado.bike, atual, out msg) : modo == "skate" ? SkateLoja.Desequipar(estado.skate, atual, out msg)
                        : PipaManobras.Desequipar(estado.pipaManobras, atual, out msg);
                }
                else ok = modo == "bike" ? Bike.Equipar(estado.bike, id, vaga, out msg) : modo == "skate" ? SkateLoja.Equipar(estado.skate, id, vaga, out msg)
                    : PipaManobras.Equipar(estado.pipaManobras, id, vaga, out msg);
                hud.Toast(msg, ok ? "bom" : "ruim", 2.2f);
                if (!ok) return;
                estado.Salvar();
                FecharEscolhaManobra();
            }, FecharEscolhaManobra);
        }
    }
}
