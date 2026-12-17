using System.Collections.Generic;
using PipaVerse.Demo;
using PipaVerse.UI;
using UnityEngine.InputSystem;

namespace PipaVerse
{
    /// <summary>
    /// Botões de manobra em cima do minimapa (17/10/2026, Eduardo): de bike, de skate ou empinando aparecem as quatro vagas
    /// da coleção comprada na loja daquele esporte (Reelo Bikes, Reelo Skate, Reelo Pipas).
    /// 20/10/2026 (Eduardo): cada vaga é uma TECLA (Entrada.TECLAS_MANOBRAS) e os círculos não recebem clique. Eram J, I, K, L;
    /// 22/11/2026 (T28, Eduardo: "vai ser Q, E, R, T") são Q, E, R, T.
    /// Tecla de vaga vazia: abre o seletor para pôr uma manobra nela. Tecla de vaga com manobra: faz a manobra (na bike as de
    /// laço, como o Empinar, valem enquanto a tecla estiver segurada). Trocar ou tirar uma manobra já colocada é só pelo
    /// inventário (abas de manobras da bag, InventarioManobrasBag.cs); o aviso disso fica em cima do minimapa. O Tab saiu.
    /// No skate a tecla vai para o Skate.vaga (era o Jogo.Update com as teclas 1–4); os gestos 1–9 ficam como estavam.
    /// </summary>
    public partial class Jogo
    {
        BarraManobras barraManobras;
        readonly ManobraPipa manobraPipa = new ManobraPipa();
        bool escolhendoManobra;
        int vagaPipaAtual = -1;
        static Key[] TeclasVagas => Entrada.TECLAS_MANOBRAS;   // 22/11/2026: Q E R T (20/10: J I K L; antes Digit1..Digit4)

        /// <summary>"bike", "skate", "pipa", "ape" (02/12/2026, item 14: a roda a pé) ou null (a barra some).</summary>
        string ModoManobras()
        {
            if (estado == null || hud == null || gps == null || gps.open || DentroDeLoja || tela != TelaDemo.Jogo) return null;
            if (pedalar != null && pedalar.Ativo) return "bike";
            if (skate != null && skate.Ativo) return "skate";
            if (empinando && pipa.Active) return "pipa";
            if (RodaApeVisivel()) return "ape";
            return null;
        }

        List<string> VagasDo(string modo)
        {
            switch (modo)
            {
                case "bike": return estado.bike.equipadas;
                case "skate": SkateLoja.Normalizar(estado.skate); return estado.skate.equipadas;
                case "pipa": estado.pipaManobras ??= new EstadoPipaManobras(); PipaManobras.Normalizar(estado.pipaManobras); return estado.pipaManobras.equipadas;
                case "ape": return VagasApeVisiveis();
            }
            return null;
        }

        static Manobra DadosManobra(string modo, string id) =>
            modo == "bike" ? Bike.De(id) : modo == "skate" ? SkateLoja.De(id) : modo == "pipa" ? PipaManobras.De(id) : modo == "ape" ? DadosNaRoda(id) : null;

        static bool Executavel(string modo, string id) =>
            modo == "bike" ? Bike.Executaveis.Contains(id) || ManobraBmx.De(ManobraBmx.IdClipe(id)) != null : modo == "skate" ? SkateLoja.Executaveis.Contains(id) : modo == "ape" ? DadosNaRoda(id) != null : PipaManobras.Executavel(id);

        static bool VagaVazia(List<string> vagas, int i) => vagas == null || i >= vagas.Count || string.IsNullOrEmpty(vagas[i]);

        /// <summary>Um quadro: mostra a barra, lê Q E R T e enche o aro da manobra em andamento.</summary>
        void AtualizarManobras()
        {
            if (barraManobras == null)
            {
                barraManobras = gameObject.AddComponent<BarraManobras>();
                barraManobras.Configurar(hud.canvas);
            }
            string modo = ModoManobras();
            EsporteTeclas.Manobras = modo != null && modo != "ape";   // 02/12/2026 (item 14): a pé o "Q falar" e o J/K da luta continuam   // enquanto valer, o Q dos moradores (VidaNpc) e o J/K da luta (Arremesso/EntradaLuta) ficam de fora
            var vagas = VagasDo(modo);
            barraManobras.Mostrar(modo, vagas, id => DadosManobra(modo, id)?.nome ?? id);
            if (modo == null)
            {
                if (escolhendoManobra) FecharEscolhaManobra();
                barraManobras.Andamento(-1, 0f);
                if (pedalar != null) pedalar.manobraSegurada = null;
                return;
            }
            // bag aberta ou diálogo na tela: as letras não fazem manobra (o E da vaga 2 avança o diálogo, não faz manobra)
            bool teclasLivres = !inventario.Aberto && !dialogo.Ativo;
            bool eDaAcao = entrada.Tecla(Key.E) && EDaInteracao(modo);   // 22/11/2026: "E  ação" na tela ganha do E da vaga
            bool qDoMorador = modo == "ape" && VidaNpc.MoradorOuveQ;     // 02/12/2026 (item 08): a pé, perto de morador o Q é "falar"
            string segurada = null;
            if (teclasLivres)
                for (int i = 0; i < TeclasVagas.Length; i++)
                {
                    if (eDaAcao && TeclasVagas[i] == Key.E) continue;
                    if (qDoMorador && TeclasVagas[i] == Key.Q) continue;
                    // bike, manobra de laço (manual, track stand, empinar…): vale enquanto a tecla estiver segurada (18/10/2026)
                    if (modo == "bike" && !VagaVazia(vagas, i) && LacoBmx(vagas[i]) && !escolhendoManobra)
                    { if (entrada.Tecla(TeclasVagas[i])) segurada = ManobraBmx.IdClipe(vagas[i]); continue; }
                    if (entrada.TeclaPressionada(TeclasVagas[i])) ApertouVaga(i);
                }
            if (pedalar != null) pedalar.manobraSegurada = modo == "bike" ? segurada : null;

            if (modo == "pipa" && manobraPipa.Ativa) barraManobras.Andamento(vagaPipaAtual, manobraPipa.Progresso);
            else if (modo == "bike" && pedalar.ManobraAtual != null) barraManobras.Andamento(VagaBmx(vagas, pedalar.ManobraAtual), pedalar.ProgressoManobra);
            else if (modo == "bike" && pedalar.empinar) barraManobras.Andamento(vagas.IndexOf("wheelie"), 1f);
            else if (modo == "ape" && RodaApe.EhProvocacao(jogador.emote) && jogador.personagem != null && jogador.personagem.ClipeReal == jogador.emote)
                barraManobras.Andamento(vagas.IndexOf(jogador.emote), jogador.personagem.Progresso);   // 02/12/2026 (item 08): provocação tocando
            else barraManobras.Andamento(-1, 0f);
        }

        /// <summary>
        /// 20/10/2026: tecla da vaga apertada. Com o seletor aberto, a mesma tecla fecha; outra tecla fecha e segue a regra.
        /// Vaga vazia: abre o seletor. Vaga com manobra: faz a manobra.
        /// </summary>
        void ApertouVaga(int vaga)
        {
            if (escolhendoManobra)
            {
                int aberta = barraManobras.VagaSeletor;
                FecharEscolhaManobra();
                if (aberta == vaga) return;
            }
            string modoAgora = ModoManobras();
            if (VagaVazia(VagasDo(modoAgora), vaga)) { if (modoAgora != "ape" || ColecaoApeLivre().Count > 0) EscolherManobra(vaga); }   // 02/12/2026: a pé, vaga vazia sem nada para pôr não abre nada
            else FazerManobra(vaga);
        }

        /// <summary>
        /// 22/11/2026 (T28): o E virou a vaga 2 das manobras, mas continua sendo o "interagir" do jogo. No mesmo quadro em que o
        /// JogoDemo mostra um "E  ação" (empinando perto de um ponto de interação, ou de bike na porta do elevador das torres),
        /// o E é da ação e a vaga 2 não dispara — assim nenhuma missão, loja ou elevador fica sem o E. Fora disso o E é a manobra.
        /// Espelha as condições de JogoDemo.DemoDepoisDaEntrada (o diálogo e a bag já tiram as teclas das vagas).
        /// </summary>
        bool EDaInteracao(string modo)
        {
            if (modo == null || EsporteControla || ReuEmAndamento) return false;
            // 02/12/2026 (item 14): a pé, perto de um skate ou de uma bike o E é "subir"/"montar" (JogoDemo), não a vaga
            if (modo == "ape" && ((skate != null && !float.IsInfinity(skate.DistanciaSkate())) || (pedalar != null && !float.IsInfinity(pedalar.DistanciaBike())))) return true;
            var perto = jogador != null ? Interativos.MaisProximo(jogador.Posicao) : null;
            if (perto == null) return false;
            if (modo == "bike") return pedalar != null && !pedalar.Animando && Centro.ElevadorTorre.EhBotoeira(perto);
            return modo == "pipa" || modo == "ape";   // de skate o JogoDemo não oferece interativos; a pé o "E  ação" ganha da vaga (02/12/2026, item 14)
        }

        /// <summary>Manobra BMX de laço (vale enquanto segura a tecla).</summary>
        static bool LacoBmx(string id) { var c = ManobraBmx.De(ManobraBmx.IdClipe(id)); return c != null && c.laco; }

        /// <summary>Vaga da manobra BMX em andamento (id do clipe), -1 se não está nas vagas.</summary>
        static int VagaBmx(List<string> vagas, string clipe)
        {
            for (int i = 0; i < vagas.Count; i++) if (!string.IsNullOrEmpty(vagas[i]) && ManobraBmx.IdClipe(vagas[i]) == clipe) return i;
            return -1;
        }

        /// <summary>Puxando a linha agora: o botão do jogador ou os puxões da manobra em andamento (a pose do braço segue).</summary>
        bool PuxandoLinha() => entrada.acoes.pull || (manobraPipa.Ativa && (controles.baixar || controles.pull));

        /// <summary>Na bike, a tecla da vaga do Empinar segurada empina (igual ao C). 22/11/2026: Q/E/R/T (eram J/I/K/L).</summary>
        bool WheelieSegurado()
        {
            if (ModoManobras() != "bike" || inventario.Aberto || dialogo.Ativo) return false;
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
            if (modo == "ape") { ExecutarNaRoda(id); return; }   // 02/12/2026 (item 14): roda a pé (equipar o skate da bag)
            var m = DadosManobra(modo, id);
            if (modo == "bike" && id == "wheelie") return;   // segurar a tecla empina (WheelieSegurado)
            if (!Executavel(modo, id)) { hud.Toast($"{m?.nome}: animação em produção. Por enquanto fica na vaga.", "neutro", 2.4f); return; }
            if (modo == "bike")
            {
                var c = ManobraBmx.De(ManobraBmx.IdClipe(id));
                if (c == null) return;
                if (c.laco) { hud.Toast($"{m.nome}: segure a tecla {Entrada.LetraVaga(vaga)}.", "neutro", 1.8f); return; }
                if (pedalar.ManobraAtual == null) pedalar.PedirManobra(c.id);
                return;
            }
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

        /// <summary>
        /// Tecla de vaga VAZIA: lista a coleção daquele esporte para pôr na vaga. 20/10/2026: só as manobras que ainda não estão
        /// em nenhuma tecla (tirar de uma tecla para pôr em outra é trocar, e trocar é só no inventário).
        /// </summary>
        void EscolherManobra(int vaga)
        {
            string modo = ModoManobras();
            if (modo == null) return;
            var vagas = VagasDo(modo);
            if (!VagaVazia(vagas, vaga)) { hud.Toast($"Para trocar as manobras, abra o inventário ({Entrada.NomeTeclaInventario}).", "neutro", 2.2f); return; }
            if (!escolhendoManobra) AbrirEscolhaManobra();
            List<string> colecao = modo == "bike" ? estado.bike.colecao : modo == "skate" ? estado.skate.colecao : modo == "ape" ? ColecaoApe() : estado.pipaManobras.colecao;
            var ops = new List<BarraManobras.Opcao>();
            foreach (var id in colecao)
            {
                var m = DadosManobra(modo, id);
                if (m == null || vagas.IndexOf(id) >= 0) continue;   // já está numa tecla
                string det = modo == "ape" ? (RodaApe.EhProvocacao(id) ? "provocação · grátis" : "na bag") : "na coleção";   // 02/12/2026 (item 08)
                if (!Executavel(modo, id)) det += " · animação em produção";
                if (modo == "bike" && Bike.DePegs.Contains(id) && !Bike.TemPegs(estado.bike)) det += " · precisa de pegs";
                ops.Add(new BarraManobras.Opcao { id = id, nome = m.nome, detalhe = det, nestaVaga = false });
            }
            string loja = modo == "bike" ? "Reelo Bikes" : modo == "skate" ? "Reelo Skate" : "Reelo Pipas";
            string letra = Entrada.LetraVaga(vaga);
            string titulo = $"Tecla {letra} · " + (modo == "bike" ? "manobras da bike" : modo == "skate" ? "manobras do skate" : modo == "ape" ? "a pé" : "manobras da pipa");
            string rodape = ops.Count == 0
                ? $"Suas manobras já estão nas teclas. Compre mais na {loja}."
                : $"Para trocar depois, abra o inventário ({Entrada.NomeTeclaInventario}). Mais manobras na {loja}.";
            barraManobras.AbrirSeletor(vaga, titulo, ops, rodape, id =>
            {
                if (id == null) return;   // 20/10/2026: tirar da vaga é só no inventário
                string msg;
                bool ok = modo == "bike" ? Bike.Equipar(estado.bike, id, vaga, out msg) : modo == "skate" ? SkateLoja.Equipar(estado.skate, id, vaga, out msg)
                    : modo == "ape" ? PorNaRoda(id, vaga, out msg) : PipaManobras.Equipar(estado.pipaManobras, id, vaga, out msg);
                if (ok) msg = $"{DadosManobra(modo, id)?.nome} na tecla {letra}.";
                hud.Toast(msg, ok ? "bom" : "ruim", 2.2f);
                if (!ok) return;
                estado.Salvar();
                FecharEscolhaManobra();
            }, FecharEscolhaManobra);
        }
            // ------------------------------------------------------------ roda a pé (02/12/2026, item 14; o item 08 usa a mesma)
        // Eduardo (item 14): "depois q pega o skate quero q ele fique na bag ou ficar ali tipo na rodinha de skil quando to a pé pra eu
        // selecionar ele pra poder equipar". A roda a pé é a MESMA barra das manobras (BarraManobras, teclas Q E R T) no modo "ape";
        // as vagas ficam em estado.vagasApe. Ids: "skate" = equipar o skate guardado na bag (JogoSkate). Itens novos da roda a pé
        // entram em ColecaoApe, DadosNaRoda e ExecutarNaRoda (ícone Resources/Manobras/ape_<id>.png).

        readonly List<string> vagasApeVisiveis = new List<string> { "", "", "", "" };
        readonly List<string> colecaoApe = new List<string>(), colecaoApeLivre = new List<string>();

        /// <summary>O que pode ir para a roda a pé agora (hoje: o skate, se está na bag).</summary>
        List<string> ColecaoApe()
        {
            colecaoApe.Clear();
            if (SkateNaBag) colecaoApe.Add("skate");
            RodaApe.Disponiveis(colecaoApe);   // 02/12/2026 (item 08): provocações (só as que já têm o clipe aprovado no projeto)
            return colecaoApe;
        }

        /// <summary>Da coleção a pé, o que ainda não está em nenhuma tecla.</summary>
        List<string> ColecaoApeLivre()
        {
            colecaoApeLivre.Clear();
            var v = estado.vagasApe;
            foreach (var id in ColecaoApe()) if (v == null || v.IndexOf(id) < 0) colecaoApeLivre.Add(id);
            return colecaoApeLivre;
        }

        static Manobra DadosNaRoda(string id) => RodaApe.De(id);   // skate (item 14) ou provocação com clipe (item 08), Demo/RodaApe.cs

        /// <summary>Vagas a pé como a barra mostra: item que não está disponível agora (skate fora da bag) aparece como vaga vazia.</summary>
        List<string> VagasApeVisiveis()
        {
            var v = estado.vagasApe ??= new List<string>();
            while (v.Count < BarraManobras.VAGAS) v.Add("");
            var col = ColecaoApe();
            for (int i = 0; i < BarraManobras.VAGAS; i++) vagasApeVisiveis[i] = !string.IsNullOrEmpty(v[i]) && col.IndexOf(v[i]) >= 0 ? v[i] : "";
            return vagasApeVisiveis;
        }

        /// <summary>
        /// A roda a pé aparece a pé, no jogo, sem bike/skate/pipa no ar, sem esporte nem réu, sem nada na mão — e só quando há o que
        /// equipar por ela (ColecaoApe; hoje o skate guardado na bag).
        /// </summary>
        bool RodaApeVisivel()
        {
            if (jogador == null || EsporteControla || ReuEmAndamento || empinando || pipa.InWorld || (planador != null && planador.Ativo)) return false;
            if ((carregarSkate != null && carregarSkate.Ocupado) || (empurrarBike != null && empurrarBike.Ocupado)) return false;
            return ColecaoApe().Count > 0;
        }

        /// <summary>Tecla da roda a pé com item: faz o que o item faz (o skate: sai da bag e o jogador sobe).</summary>
        void ExecutarNaRoda(string id)
        {
            if (RodaApe.EhProvocacao(id)) { Provocar(id); return; }   // 02/12/2026 (item 08)
            if (id != "skate") return;
            bool ok = EquiparSkateDaBag(out var msg);
            hud.Toast(msg, ok ? "bom" : "neutro", 2f);
        }

        /// <summary>Põe um item da coleção a pé numa vaga vazia da roda (seletor da barra).</summary>
        bool PorNaRoda(string id, int vaga, out string msg)
        {
            var v = estado.vagasApe ??= new List<string>();
            while (v.Count < BarraManobras.VAGAS) v.Add("");
            if (vaga < 0 || vaga >= v.Count || ColecaoApe().IndexOf(id) < 0) { msg = RodaApe.EhProvocacao(id) ? "Essa provocação ainda não está pronta." : "Esse item não está na bag."; return false; }
            int ja = v.IndexOf(id); if (ja >= 0) v[ja] = "";
            v[vaga] = id;
            msg = "";
            return true;
        }

        /// <summary>
        /// 02/12/2026 (item 08): provocação a pé (Eduardo: "tinha q ter as cenas de provocaçao… como as dancinhas, mostrar lingua").
        /// Toca o clipe aprovado do jogador (AnimacoesJogadorGenies/prov_*) pelo Jogador.emote: uma vez, e para se ele andar, pular ou
        /// soltar a pipa. A mesma tecla de novo interrompe.
        /// </summary>
        void Provocar(string id)
        {
            if (jogador == null || !RodaApe.Disponivel(id)) return;
            if (jogador.emote == id) { jogador.emote = null; return; }
            if (!jogador.grounded || jogador.speed > 0.3f) { hud.Toast("Pare para provocar.", "neutro", 1.4f); return; }
            jogador.emote = id;
        }
}
}
