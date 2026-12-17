using PipaVerse.Demo;
using PipaVerse.Historia;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// O QUARTO DO JOGADOR (02/12/2026, lote 01/12, item 4 + item 5, opção (a) do coordenador). Eduardo: "Sempre que o jogador sair do
    /// jogo e abrir ele de novo em vez do save dele começar onde ele tava quero que ele comece no quarto dele ... o quarto deve sempre
    /// estar acessível no jogo e com a marcação no mapa e no gps. No quarto dele precisa ter um baú também que vai ser o inventário
    /// completo".
    /// <list type="bullet">
    /// <item>O quarto é UM só: a sala <c>Interiores/Interior_prologo_crianca</c> da cena <c>Quarto</c> (o "Quarto depois" do item 5).
    ///   O quarto antigo que existia dentro de <c>Interior_casa</c> (cidade) foi APAGADO; a garagem da G131 ficou.</item>
    /// <item>Continuar (Prólogo feito) abre a cena <c>Quarto</c> (TelaAbertura.CenaDaEscolha) e o jogador começa aqui
    ///   (<see cref="ComecarNoQuarto"/>). Só o quarto está na memória (LEI "carregar por partes", 06/11).</item>
    /// <item>A porta do quarto leva à calçada da G131 (a cidade carrega com a tela de carregamento, escolha
    ///   <see cref="TelaAbertura.Escolha.SaiuDoQuarto"/>) e lá o Continuar segue como antes: missão em andamento, pergunta do Digo
    ///   ou mundo livre (JogoDemo.ContinuarExplorando).</item>
    /// <item>Na cidade, o quarto continua acessível: marcador "Meu quarto" no mapa/GPS (portão da G131) e, dentro da garagem,
    ///   "entrar no quarto" troca para a cena do quarto (<see cref="IrParaOQuarto"/>).</item>
    /// <item>O baú é o aprovado da loja (Resources/Lojas/Bau_Loja, 19/10), posto por código junto da parede da frente, e abre o
    ///   inventário completo (Inventario modo "bau").</item>
    /// </list>
    /// </summary>
    public partial class Jogo
    {
        /// <summary>Sala do quarto do jogador na cena Quarto (a mesma do Prólogo, item 5).</summary>
        const string SALA_QUARTO = "prologo_crianca";
        /// <summary>
        /// Baú no referencial da sala (x, y, z locais; piso em y = 0). Conta (02/12/2026, caixas lidas do Quarto_Crianca.glb por
        /// tools/pedidos_2026-12-01/04_save_quarto_bau/glb_caixas.py e do Bau_Loja.prefab): o baú tem 0,80 m de largura (argolas em
        /// x ±0,366 + raio), 0,46 m de fundo (z ±0,23) e 0,64 m de altura, com a frente em +z. Virado 180° (frente para dentro do
        /// quarto), centro em z −0,27: fundo em z −0,04 (24 mm do rodapé da parede da frente, z −0,016) e frente em z −0,50 — a cama
        /// começa em z −0,538 (38 mm). Centro em x −0,95: de x −1,35 a −0,55; a cama vai até x −1,512 (162 mm) e a porta fica na
        /// parede x = 0 (550 mm de passagem). Na frente dele (z −0,5…−1,2) o chão está livre para o jogador abrir.
        /// </summary>
        static readonly Vector3 BauNoQuarto = new Vector3(-0.95f, 0f, -0.27f);
        const float BAU_NO_QUARTO_GIRO = 180f;
        /// <summary>Caixa sólida do baú (o jogador não atravessa: LEI dos objetos sólidos), no referencial do baú.</summary>
        static readonly Vector3 BauCaixaCentro = new Vector3(0f, 0.32f, 0f), BauCaixaTamanho = new Vector3(0.8f, 0.64f, 0.46f);
        /// <summary>Ponto do E do baú: 0,55 m na frente dele, no chão livre (referencial da sala).</summary>
        static readonly Vector3 BauNoQuartoE = new Vector3(-0.95f, 0.3f, -0.85f);

        GameObject bauDoQuarto;

        /// <summary>
        /// Continuar com o Prólogo feito, já na cena do quarto: o jogador aparece de pé na entrada do quarto, em 3ª pessoa, com o baú,
        /// o guarda-roupa (trocar de roupa) e a porta (sair para a rua). Nada da história roda aqui; ela continua ao sair pela porta.
        /// </summary>
        void ComecarNoQuarto()
        {
            menu.Mostrar(false);
            emPrologo = false;
            MotorHistoria.EmCena = false;
            EntrarNoJogo();
            pipa.Guardar();
            gps.MostrarMini(false);
            hud.Objetivo("");
            StartCoroutine(Transicao(() =>
            {
                EntrarSalaPrologo(SALA_QUARTO);
                rig.primeiraPessoa = false;
                PrepararQuartoDoJogador(salaPrologo);
            }));
            Debug.Log("[Save] continuar: no quarto (cena Quarto, sala Interior_" + SALA_QUARTO + ")");
        }

        /// <summary>Baú, guarda-roupa e porta do quarto do jogador (fora do Prólogo).</summary>
        void PrepararQuartoDoJogador(Transform sala)
        {
            if (sala == null) return;
            LimparInterativos();
            if (bauDoQuarto == null)
            {
                var molde = Resources.Load<GameObject>("Lojas/Bau_Loja");
                if (molde != null)
                {
                    bauDoQuarto = Instantiate(molde, sala, false);
                    bauDoQuarto.name = "Bau_Quarto";
                    bauDoQuarto.transform.localPosition = BauNoQuarto;
                    bauDoQuarto.transform.localRotation = Quaternion.Euler(0f, BAU_NO_QUARTO_GIRO, 0f);
                    var caixa = bauDoQuarto.AddComponent<BoxCollider>();
                    caixa.center = BauCaixaCentro; caixa.size = BauCaixaTamanho;
                }
                else Debug.LogError("[Quarto] Resources/Lojas/Bau_Loja não encontrado: o quarto ficou sem o baú");
            }
            var bau = Interativos.Criar("quarto_bau", sala.TransformPoint(BauNoQuartoE), "abrir o baú", 1.1f, () =>
            {
                if (tela != TelaDemo.Jogo || inventario.Aberto) return;
                entrada.SoltarMouse();
                inventario.Abrir("bau");
            });
            interativosPrologo.Add(bau);
            var gr = CentroNoChao(sala, "GuardaRoupa_Divisao") ?? CentroNoChao(sala, "GuardaRoupa");
            if (gr.HasValue) { CriarGuardaRoupaCasa(gr.Value); interativosPrologo.Add(casaGuardaRoupa); }
            InterativoEm("Porta", "sair para a rua", 1.8f, () => { if (tela == TelaDemo.Jogo && !emTransicao) { LimparInterativos(); StartCoroutine(IrParaCidadeDoQuarto(TelaAbertura.Escolha.SaiuDoQuarto)); } });
        }

        /// <summary>
        /// Garagem da G131 → quarto: grava, leva o estado (sem depender do disco) e troca para a cena do quarto com a tela de
        /// carregamento. Devolve false se a cena do quarto não está na build.
        /// </summary>
        bool IrParaOQuarto()
        {
            if (!TelaAbertura.QuartoNoBuild) return false;
            estado.Salvar();
            estadoDoQuarto = estado;
            Debug.Log("[Save] indo para o quarto (cena Quarto)");
            // no Modo Online o quarto continua no online (Jogo.EntrarOnline → ComecarNoQuarto)
            if (TelaAbertura.Passar(TelaAbertura.QUARTO, ModoJogo.Online ? TelaAbertura.Escolha.Online : TelaAbertura.Escolha.Continuar)) return true;
            estadoDoQuarto = null;
            return false;
        }
    }
}
