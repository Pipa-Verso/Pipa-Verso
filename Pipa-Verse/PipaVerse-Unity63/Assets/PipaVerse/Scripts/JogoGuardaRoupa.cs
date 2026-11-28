using PipaVerse.Demo;
using UnityEngine;
#if GENIES_SDK
using Cysharp.Threading.Tasks;
#endif

namespace PipaVerse
{
    /// <summary>
    /// GUARDA-ROUPA E ESPELHO (03/11/2026, Eduardo, vídeo do guarda-roupa: "deu confirmar sem querer… fui tentar dar um S para
    /// voltar, não volta… só deixa eu sair do quarto… para mexer de novo tenho que começar o jogo todo de novo").
    ///  · O espelho (corpo, pele, cabelo, rosto) e o guarda-roupa (roupas) abrem a criação por fragmento (CriacaoGenies.MostrarEtapa)
    ///    com "Voltar (Esc)": voltar desfaz o que mudou nesta abertura (ficha do avatar e roupas da loja de antes) e devolve o
    ///    controle; confirmar mantém. Fechando de qualquer jeito, a tela volta a ser a de jogo e o mouse volta a travar.
    ///  · 18/11/2026 (T10, Eduardo, vídeo "Guarda roupa": "tem que abrir tudo em um só menu… não faz sentido o jogador poder mudar
    ///    as características físicas toda vez… toda vez que for no guarda-roupa abre pra trocar as roupas, é só na primeira vez que
    ///    ele escolhe as características físicas"): o espelho fica na porta do guarda-roupa, então é UM ponto de E só, sem a
    ///    pergunta "1 roupa / 2 visual". Na primeira vez (EstadoDemo.fisicoEscolhido = false) ele é "olhar no espelho" e abre o
    ///    menu único (Corpo, Pele, Cabelo, Rosto e Roupas); confirmar marca o físico como escolhido. Daí em diante é "trocar de
    ///    roupa" e abre direto nas Roupas — no quarto do Prólogo e no quarto da casa (Interiores/Interior_casa).
    /// </summary>
    public partial class Jogo
    {
        [Header("Guarda-roupa e espelho (03/11/2026)")]
        [Tooltip("Alcance do E no guarda-roupa (Prólogo e casa).")]
        public float alcanceGuardaRoupa = 1.9f;
        [Tooltip("Alcance do E no espelho (Prólogo e casa).")]
        public float alcanceEspelho = 1.7f;
        /// <summary>18/11/2026 (T10): o ponto de E do guarda-roupa da casa (o rótulo muda depois da primeira vez).</summary>
        Interativo casaGuardaRoupa;
        /// <summary>18/11/2026 (T10): o físico (corpo, pele, cabelo, rosto) já foi escolhido — o guarda-roupa só troca roupa.</summary>
        public bool FisicoEscolhido => estado != null && estado.fisicoEscolhido;

        /// <summary>O espelho/guarda-roupa está aberto (evita abrir dois de uma vez).</summary>
        bool guardaRoupaAberto;
        /// <summary>Para teste por script: abrir/fechar do quarto da casa (true = guarda-roupa, false = espelho).</summary>
        public bool GuardaRoupaAberto => guardaRoupaAberto;

        /// <summary>
        /// Abre o espelho (<paramref name="roupas"/> = false) ou o guarda-roupa (true) com Voltar. <paramref name="aoConfirmar"/>
        /// roda depois de confirmar, <paramref name="aoCancelar"/> depois de voltar (já com o visual de antes pedido de volta).
        /// Devolve false se não deu para abrir (avatar ainda montando, outro aberto).
        /// </summary>
        bool AbrirGuardaRoupa(bool roupas, System.Action aoConfirmar, System.Action aoCancelar, bool completa = false)
        {
#if GENIES_SDK
            if (guardaRoupaAberto || criacaoGenies == null) return false;
            if (avatarJogador == null || !avatarJogador.Pronto)
            {
                hud.Toast("Seu avatar ainda está carregando. Tente de novo em instantes.", "neutro", 2.4f);
                return false;
            }
            // o que havia antes de abrir: voltar devolve exatamente isto (a escolha de peça do catálogo tira a roupa da loja da vaga)
            string ficha = avatarJogador.Definicao(), cima = estado.roupaCima, baixo = estado.roupaBaixo;
            guardaRoupaAberto = true;
            tela = TelaDemo.Criacao;
            entrada.SoltarMouse();
            // 18/11/2026 (T10): completa = o menu único da primeira vez (físico + roupas); senão só as roupas
            bool soRoupas = roupas && !completa;
            criacaoGenies.MostrarEtapa(soRoupas ? "O guarda-roupa" : "O espelho", soRoupas ? "Vou com essa" : "Era eu mesmo", soRoupas,
                () => { FecharGuardaRoupa(); aoConfirmar?.Invoke(); },
                () =>
                {
                    estado.roupaCima = cima; estado.roupaBaixo = baixo;
                    FecharGuardaRoupa();
                    RestaurarVisual(ficha).Forget();
                    aoCancelar?.Invoke();
                }, completa);
            return true;
#else
            aoConfirmar?.Invoke();
            return true;
#endif
        }

        /// <summary>Devolve o jogo: tela de jogo, tempo normal, mouse travado e sem a tecla do clique/Esc vazando para o jogo.</summary>
        void FecharGuardaRoupa()
        {
            guardaRoupaAberto = false;
            tela = TelaDemo.Jogo;
            Time.timeScale = 1f;
            entrada.Neutralizar();
            if (!entrada.touchMode) entrada.TravarMouse();
        }

#if GENIES_SDK
        /// <summary>Voltar: remonta a ficha de antes (se mudou) e veste de novo a roupa da loja que estava.</summary>
        async UniTaskVoid RestaurarVisual(string ficha)
        {
            if (avatarJogador.Definicao() != ficha && !await avatarJogador.Carregar(ficha))
                hud.Toast("Não foi possível desfazer a troca do visual.", "ruim", 3f);
            ColocarRoupasGenies();
            PrenderNoVisual();
        }
#endif

        // ------------------------------------------------------------ quarto da casa (Interior_casa)
        /// <summary>
        /// Guarda-roupa do quarto da casa (chamado pelo PrepararCasa, com a sala ainda desligada). 18/11/2026 (T10): um ponto de E
        /// só (o espelho fica na porta do guarda-roupa): "trocar de roupa" abre direto nas roupas; só quem ainda não escolheu o
        /// físico (save sem avatar) vê "olhar no espelho", que abre o menu único uma vez.
        /// </summary>
        void PrepararGuardaRoupaCasa(Transform sala)
        {
            var pr = CentroNoChao(sala, "GuardaRoupa_Divisao") ?? CentroNoChao(sala, "GuardaRoupa");
            if (pr.HasValue) CriarGuardaRoupaCasa(pr.Value);
            // 18/11/2026 (T14): com a cidade dividida em setores (desde 06/11) os móveis da casa — guarda-roupa com o espelho na
            // porta, baú, lâmpadas, paredes — não estão mais dentro do Interior_casa: chegam com a cena perto (Perto_-17_-15 e
            // Perto_-16_-15) e ligam junto com a sala (PecasDaSala, registrada no PrepararInteriores).
            PipaVerse.Mundo.PecasDaSala.AoLigar(sala, pecas => CasaNoSetor(sala, pecas));
            if (!pr.HasValue) Debug.Log("[GuardaRoupa] guarda-roupa fora do Interior_casa: espera a cena de setor perto da casa");
        }

        void CriarGuardaRoupaCasa(Vector3 ponto)
        {
            casaGuardaRoupa = Interativos.Criar("casa_guarda_roupa", ponto, RotuloGuardaRoupaCasa, alcanceGuardaRoupa, () => AbrirNaCasa(true));
        }

        /// <summary>Subárvores da casa já preparadas (as de uma cena que sai e volta são objetos novos e preparam de novo).</summary>
        readonly System.Collections.Generic.HashSet<int> casaPecasProntas = new System.Collections.Generic.HashSet<int>();

        /// <summary>
        /// 18/11/2026 (T14): peças da casa ligaram vindas de uma cena perto (PecasDaSala) — faz nelas o que o PrepararCasa fazia
        /// com a sala inteira: o ponto de E do guarda-roupa (uma vez), o espelho que reflete e o brilho das lâmpadas.
        /// </summary>
        void CasaNoSetor(Transform sala, System.Collections.Generic.List<Transform> pecas)
        {
            if (sala == null || pecas == null || pecas.Count == 0) return;
            var e = sala.Find("entrada");
            var dentro = e != null ? e.position : sala.position;
            int novas = 0, espelhos = 0;
            foreach (var p in pecas)
            {
                if (p == null || !casaPecasProntas.Add(p.GetInstanceID())) continue;
                novas++;
                AbaixarBrilhoLampadas(p);
                foreach (var r in p.GetComponentsInChildren<Renderer>(true))
                    if (r.name == "Espelho") { EspelhoPlanar.Ligar(r, dentro); espelhos++; }
            }
            if (novas == 0) return;
            string achou = "";
            if (casaGuardaRoupa == null)
            {
                var gr = PipaVerse.Mundo.PecasDaSala.Achar(pecas, "GuardaRoupa_Divisao") ?? PipaVerse.Mundo.PecasDaSala.Achar(pecas, "GuardaRoupa");
                if (gr != null) { CriarGuardaRoupaCasa(CentroNoChao(gr, sala.position.y)); achou = $", guarda-roupa ({gr.name}) com o E \"{casaGuardaRoupa.rotulo}\""; }
            }
            var cena = pecas[0] != null ? pecas[0].gameObject.scene.name : "?";
            Debug.Log($"[GuardaRoupa] casa: {novas} peças chegaram com {cena} ({espelhos} espelho(s){achou})");
        }

        string RotuloGuardaRoupaCasa => FisicoEscolhido ? "trocar de roupa" : "olhar no espelho";

        /// <summary>
        /// Abre do quarto da casa; confirmar grava a ficha nova (e as roupas como ficaram) no save. 18/11/2026 (T10): com o físico
        /// já escolhido abre SÓ as roupas (o espelho não muda mais o físico); sem ele, o menu único da primeira vez.
        /// </summary>
        public void AbrirNaCasa(bool roupas)
        {
            if (tela != TelaDemo.Jogo || dialogo.Ativo || inventario.Aberto) return;
            bool completa = !FisicoEscolhido;
            AbrirGuardaRoupa(true, () =>
            {
                if (completa) estado.fisicoEscolhido = true;
#if GENIES_SDK
                estado.avatarGenies = avatarJogador.Definicao();
#endif
                estado.Salvar();
                if (casaGuardaRoupa != null) casaGuardaRoupa.rotulo = RotuloGuardaRoupaCasa;
            }, null, completa);
        }

        /// <summary>
        /// Ponto do E no chão debaixo do centro da peça (como o InterativoEm do Prólogo), pela malha — funciona com a sala desligada
        /// (Renderer.bounds de objeto desligado vem vazio). Nome exato primeiro, depois o começo do nome.
        /// </summary>
        static Vector3? CentroNoChao(Transform sala, string nome)
        {
            if (sala == null) return null;
            Transform achado = null;
            foreach (var t in sala.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == nome) { achado = t; break; }
                if (achado == null && t.name.StartsWith(nome)) achado = t;
            }
            if (achado == null) return null;
            return CentroNoChao(achado, sala.position.y);
        }

        /// <summary>Ponto do E 0,3 m acima do piso <paramref name="pisoY"/>, debaixo do centro da malha da peça.</summary>
        static Vector3 CentroNoChao(Transform achado, float pisoY)
        {
            var mf = achado.GetComponentInChildren<MeshFilter>(true);
            var c = mf != null && mf.sharedMesh != null ? mf.transform.TransformPoint(mf.sharedMesh.bounds.center) : achado.position;
            return new Vector3(c.x, pisoY + 0.3f, c.z);
        }
    }
}
