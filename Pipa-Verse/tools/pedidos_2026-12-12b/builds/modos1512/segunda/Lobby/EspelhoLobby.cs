using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using PipaVerse.AvatarProprio;
using UnityEngine;
using UnityEngine.UI;

namespace PipaVerse.Lobby
{
    /// <summary>
    /// 12/12/2026 (T3, lobby online V4): "O espelho" no lobby — o MESMO editor do jogo (<see cref="Demo.CriacaoGenies"/>, cinco abas
    /// Corpo/Pele/Cabelo/Rosto/Roupas com os controles originais, giro e zoom), aberto sobre o avatar do palco.
    /// Primeira criação: catálogo inicial inteiro, "Era eu mesmo", salva uma vez. Edição posterior: só o que é grátis e o que a conta
    /// tem na bag (filtro de posse, também no Aleatório), "Salvar alterações"; "Voltar (Esc)" descarta e devolve o avatar de antes.
    /// Nada é cobrado aqui: quem grava é o servidor (avatar_salvar), que recusa peça paga fora da bag.
    /// </summary>
    public class EspelhoLobby : MonoBehaviour
    {
        LobbyPalco palco;
        Canvas canvas;
#if GENIES_SDK
        Demo.CriacaoGenies criacao;
#endif
        string fichaAntes;
        bool aberto;

        public bool Aberto =>
#if GENIES_SDK
            aberto && criacao != null && criacao.Aberto;
#else
            false;
#endif

        public void Configurar(LobbyPalco p)
        {
            palco = p;
            var cgo = new GameObject("EspelhoLobby", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            cgo.transform.SetParent(transform, false);
            canvas = cgo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 36;   // por cima do lobby (34) e do menu (35)
            // a mesma escala dos menus da cidade, onde O espelho foi desenhado (1280 × 720, responsiva)
            var sc = cgo.GetComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1280, 720); sc.matchWidthOrHeight = 0.5f;
            cgo.AddComponent<PipaVerse.UI.EscalaResponsiva>();
#if GENIES_SDK
            criacao = gameObject.AddComponent<Demo.CriacaoGenies>();
            criacao.Configurar(canvas, palco.Principal, palco.AlvoPrincipal, Array.Empty<Demo.RoupaGeniesDef>());
#endif
        }

        /// <summary>
        /// Primeira criação (conta sem personagem): monta o corpo base do catálogo (nunca o Digo), abre todas as abas sem filtro e,
        /// no "Era eu mesmo", entrega a ficha.
        /// </summary>
        public async UniTask AbrirPrimeira(Func<EntradaCatalogo, bool> posse, Action<string> aoConfirmar)
        {
#if GENIES_SDK
            if (palco.Principal.Raiz == null) { await palco.Principal.Carregar(""); palco.Religar(); }
            if (this == null) return;
            criacao.filtroPosse = posse;   // 13/12/2026 (CQ T3): peça paga só na posse, também na primeira criação
            fichaAntes = null;
            Abrir();
            criacao.MostrarEtapa("O espelho", "Era eu mesmo", false, () =>
            {
                Fechar();
                aoConfirmar?.Invoke(palco.Principal.Definicao());
            }, null, true);
#else
            await UniTask.Yield();
            aoConfirmar?.Invoke("");
#endif
        }

        /// <summary>
        /// Edição posterior: grátis + bag (<paramref name="posse"/>). "Salvar alterações" entrega a ficha nova (quem chamou grava no
        /// servidor e chama <see cref="Desfazer"/> se a gravação falhar); "Voltar (Esc)" devolve o avatar de antes.
        /// </summary>
        public void AbrirEdicao(Func<EntradaCatalogo, bool> posse, Action<string> aoSalvar, Action aoDescartar)
        {
#if GENIES_SDK
            if (palco.Principal.Raiz == null) return;
            fichaAntes = palco.Principal.Definicao();
            criacao.filtroPosse = posse;
            Abrir();
            criacao.MostrarEtapa("Editar personagem • grátis + minha bag", "Salvar alterações", false, () =>
            {
                Fechar();
                var nova = palco.Principal.Definicao();
                if (nova == fichaAntes) { aoDescartar?.Invoke(); return; }   // nada mudou: nada a gravar
                aoSalvar?.Invoke(nova);
            }, () =>
            {
                Fechar();
                Desfazer().Forget();
                aoDescartar?.Invoke();
            }, true);
#endif
        }

        /// <summary>
        /// 13/12/2026 (CQ T3): Esc no lobby = clicar "Voltar (Esc)" do espelho (o mesmo descarte). Sem esse botão (primeira criação),
        /// nada acontece.
        /// </summary>
        public void Voltar()
        {
            if (!Aberto) return;
#if GENIES_SDK
            // Usa a mesma ação de cancelamento do botão, sem depender da busca/nome/estado do Button na árvore do Canvas.
            criacao.TesteVoltar();
#endif
        }

        /// <summary>Volta ao avatar de antes da abertura (descartar, ou o servidor recusou a gravação).</summary>
        public async UniTask Desfazer()
        {
            if (string.IsNullOrEmpty(fichaAntes) || palco.Principal.Definicao() == fichaAntes) return;
            await palco.Principal.Carregar(fichaAntes);
            if (this != null) palco.Religar();
        }

        void Abrir()
        {
            aberto = true;
            palco.MostrarAmigos(false);
            palco.Ligado(false);
        }

        void Fechar()
        {
            aberto = false;
            palco.MostrarAmigos(true);
            palco.Ligado(true);
        }
    }
}
