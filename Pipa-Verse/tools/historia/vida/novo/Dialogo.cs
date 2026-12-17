using System.Collections.Generic;
using PipaVerse.UI;
using UnityEngine;
using UnityEngine.UI;

namespace PipaVerse.Demo
{
    /// <summary>
    /// Caixa de diálogo curta: nome de quem fala, texto (aparece letra a
    /// letra) e "continuar" (E, A do controle, toque ou botão). Falas ficam
    /// numa fila; ao terminar, avisa quem pediu.
    /// </summary>
    public class Dialogo : MonoBehaviour
    {
        public struct Fala
        {
            public string quem, texto;
        }

        RectTransform painel;
        Text quemEl, textoEl, dicaEl;
        RectTransform tagNome;
        readonly Queue<Fala> fila = new Queue<Fala>();
        System.Action aoTerminar;
        string textoCompleto = "";
        float letras;
        bool mostrando;
        Entrada entrada;
        Button botao;
        int quadroAberto;
        BalaoCartoon balao;                // 09/10: a fala aparece num balão de cartoon em cima da cabeça de quem fala

        public bool Ativo => mostrando;

        /// <summary>Fecha a fala sem chamar o fim (a missão foi reiniciada — vida zerada).</summary>
        public void Cancelar()
        {
            fila.Clear(); aoTerminar = null; aoPular = null; aoOpcao1 = aoOpcao2 = null; perguntando = false;
            mostrando = false;
            if (painel != null) painel.gameObject.SetActive(false);
            if (balao != null) { balao.Esconder(); balao = null; }
        }

        /// <summary>12/10/2026: opção de pular (tecla P) enquanto as falas atuais estão abertas; some quando elas terminam.</summary>
        System.Action aoPular;
        public void OfertarPular(System.Action ao) => aoPular = ao;

        // 13/10/2026 (Eduardo: "o Digo tem que perguntar no final da fala se o jogador quer fazer o tutorial ou pular"):
        // pergunta com duas respostas — botões no cartão e teclas 1 / 2
        Button opcao1, opcao2;
        System.Action aoOpcao1, aoOpcao2;
        bool perguntando;
        public bool Perguntando => perguntando;

        public void Configurar(Canvas canvas, Entrada entrada)
        {
            this.entrada = entrada;
            // visual Pipaverso (08/10): cartão de papel embaixo, nome numa etiqueta laranja, texto em tinta, botão gordinho
            painel = Pv.CartaoEm(canvas.transform, "dialogo", new Vector2(0.5f, 0f), new Vector2(0, 74), new Vector2(680, 134), null, 22f, 6f);
            tagNome = Pv.Arredondado(painel, "nome", Pv.Laranja, 14f).rectTransform;
            UIUtil.Ancorar(tagNome, new Vector2(0, 1), new Vector2(20, 14), new Vector2(150, 30));
            quemEl = Pv.Texto(tagNome, "quem", "", 17, Color.white, TextAnchor.MiddleCenter, true);
            UIUtil.Esticar(quemEl.rectTransform, 6);
            textoEl = Pv.Texto(painel, "texto", "", 18, Pv.Tinta, TextAnchor.UpperLeft);
            textoEl.fontStyle = FontStyle.Normal;
            textoEl.rectTransform.anchorMin = new Vector2(0, 0);
            textoEl.rectTransform.anchorMax = new Vector2(1, 1);
            textoEl.rectTransform.offsetMin = new Vector2(22, 60);
            textoEl.rectTransform.offsetMax = new Vector2(-22, -26);
            dicaEl = Pv.Texto(painel, "dica", "E  continuar", 12, Pv.Mudo, TextAnchor.MiddleRight);
            UIUtil.Ancorar(dicaEl.rectTransform, new Vector2(1, 0), new Vector2(-172, 22), new Vector2(160, 24));
            botao = Pv.Botao(painel, "continuar", "Continuar", Pv.Laranja, Avancar, 140, 40, 18);
            UIUtil.Ancorar((RectTransform)botao.transform, new Vector2(1, 0), new Vector2(-18, 18), new Vector2(140, 40));
            opcao1 = Pv.Botao(painel, "opcao1", "", Pv.Laranja, () => Escolher(1), 300, 40, 16);
            UIUtil.Ancorar((RectTransform)opcao1.transform, new Vector2(0, 0), new Vector2(18, 16), new Vector2(310, 40));
            opcao2 = Pv.Botao(painel, "opcao2", "", Pv.Tinta, () => Escolher(2), 300, 40, 16);
            UIUtil.Ancorar((RectTransform)opcao2.transform, new Vector2(1, 0), new Vector2(-18, 16), new Vector2(310, 40));
            opcao1.gameObject.SetActive(false);
            opcao2.gameObject.SetActive(false);
            painel.gameObject.SetActive(false);
        }

        /// <summary>
        /// Pergunta de quem fala com duas respostas (1 e 2, ou clique). O cartão de baixo mostra a pergunta e os botões; o mouse
        /// fica solto até a escolha.
        /// </summary>
        public void Perguntar(string quem, string texto, string resposta1, System.Action ao1, string resposta2, System.Action ao2)
        {
            fila.Clear();
            aoTerminar = null;
            aoPular = null;
            if (balao != null) { balao.Esconder(); balao = null; }
            quemEl.text = quem;
            tagNome.sizeDelta = new Vector2(Mathf.Max(90f, quemEl.preferredWidth + 34f), 30f);
            textoCompleto = texto;
            letras = texto.Length;
            textoEl.text = texto;
            textoEl.rectTransform.offsetMin = new Vector2(22, 64);
            opcao1.GetComponentInChildren<Text>().text = "1  " + resposta1;
            opcao2.GetComponentInChildren<Text>().text = "2  " + resposta2;
            aoOpcao1 = ao1; aoOpcao2 = ao2;
            opcao1.gameObject.SetActive(true);
            opcao2.gameObject.SetActive(true);
            botao.gameObject.SetActive(false);
            dicaEl.gameObject.SetActive(false);
            perguntando = true;
            mostrando = true;
            quadroAberto = Time.frameCount;
            painel.gameObject.SetActive(true);
            entrada?.SoltarMouse();
        }

        void Escolher(int i)
        {
            if (!perguntando) return;
            perguntando = false;
            mostrando = false;
            opcao1.gameObject.SetActive(false);
            opcao2.gameObject.SetActive(false);
            botao.gameObject.SetActive(true);
            dicaEl.gameObject.SetActive(true);
            textoEl.rectTransform.offsetMin = new Vector2(22, 60);
            painel.gameObject.SetActive(false);
            var cb = i == 1 ? aoOpcao1 : aoOpcao2;
            aoOpcao1 = aoOpcao2 = null;
            if (entrada != null && !entrada.touchMode) entrada.TravarMouse();
            cb?.Invoke();
        }

        /// <summary>Enfileira falas e mostra a primeira.</summary>
        public void Falar(System.Action aoTerminar, params Fala[] falas)
        {
            this.aoTerminar = aoTerminar;
            fila.Clear();
            foreach (var f in falas) fila.Enqueue(f);
            Proxima();
        }

        public static Fala F(string quem, string texto) => new Fala { quem = quem, texto = texto };

        /// <summary>Voz gravada do Digo da missão (null fora da missão).</summary>
        static VozDigo VozDoDigo()
        {
            var m = FindFirstObjectByType<Missao>();
            return m != null && m.digoP != null ? VozDigo.Em(m.digoP.gameObject) : null;
        }

        /// <param name="avancou">O jogador apertou para passar a fala (E): o áudio da fala anterior é cortado na hora (15/10/2026).</param>
        void Proxima(bool avancou = false)
        {
            if (fila.Count == 0)
            {
                if (avancou) VozDoDigo()?.PararFala();
                aoPular = null;
                mostrando = false;
                painel.gameObject.SetActive(false);
                if (balao != null) { balao.Esconder(); balao = null; }
                var cb = aoTerminar;
                aoTerminar = null;
                cb?.Invoke();
                return;
            }
            var f = fila.Dequeue();
            quemEl.text = f.quem;
            tagNome.sizeDelta = new Vector2(Mathf.Max(90f, quemEl.preferredWidth + 34f), 30f);
            textoCompleto = f.texto;
            letras = 0f;
            textoEl.text = "";
            mostrando = true;
            quadroAberto = Time.frameCount;
            // quem fala está na cena: balão em cima da cabeça; senão, o cartão de baixo (como antes)
            var orador = Orador(f.quem);
            if (balao != null && (orador == null || balao.transform == null)) { balao.Esconder(); balao = null; }
            if (orador != null) balao = BalaoCartoon.Dialogo(orador, f.quem, f.texto, Avancar);
            painel.gameObject.SetActive(orador == null);
            // 15/10/2026: voz gravada do Digo — cada fala toca o áudio dela; passar com E troca de um áudio para o outro
            if (f.quem == "Digo") VozDoDigo()?.FalaDoDialogo(f.texto, avancou);
            else if (avancou) VozDoDigo()?.PararFala();
        }

        void Avancar()
        {
            if (!mostrando || perguntando) return;
            if (letras < textoCompleto.Length) { letras = textoCompleto.Length; textoEl.text = textoCompleto; return; }
            Proxima(true);
        }

        void Update()
        {
            if (!mostrando || perguntando) return;
            letras = Mathf.Min(textoCompleto.Length, letras + Time.deltaTime * 45f);
            textoEl.text = textoCompleto.Substring(0, Mathf.FloorToInt(letras));
            if (balao != null) balao.Parcial(textoEl.text);
        }

        /// <summary>Quem fala, na cena (o Digo da missão; senão um objeto com o nome).</summary>
        static Transform Orador(string quem)
        {
            if (string.IsNullOrEmpty(quem)) return null;
            if (quem == "Digo")
            {
                var m = FindFirstObjectByType<Missao>();
                if (m != null && m.digo != null && m.digo.gameObject.activeInHierarchy) return m.digo.transform;
            }
            var go = GameObject.Find(quem);
            if (go == null) go = GameObject.Find("Empinador_" + quem);   // crianças com nome (Marreco etc.)
            return go != null && go.activeInHierarchy ? go.transform : null;
        }

        /// <summary>Chamado pelo Jogo logo depois de ler a entrada (evita pular a fala no mesmo quadro em que abriu).</summary>
        public void LerEntrada()
        {
            if (!mostrando || Time.frameCount == quadroAberto) return;
            if (perguntando)
            {
                if (entrada == null) return;
                if (entrada.TeclaPressionada(UnityEngine.InputSystem.Key.Digit1) || entrada.TeclaPressionada(UnityEngine.InputSystem.Key.Numpad1)) Escolher(1);
                else if (entrada.TeclaPressionada(UnityEngine.InputSystem.Key.Digit2) || entrada.TeclaPressionada(UnityEngine.InputSystem.Key.Numpad2)) Escolher(2);
                return;
            }
            if (aoPular != null && entrada != null && entrada.TeclaPressionada(UnityEngine.InputSystem.Key.P))
            {
                var p = aoPular; aoPular = null;
                VozDoDigo()?.PararFala();
                fila.Clear(); aoTerminar = null; mostrando = false;
                painel.gameObject.SetActive(false);
                if (balao != null) { balao.Esconder(); balao = null; }
                p();
                return;
            }
            if (entrada != null && (entrada.acoes.interact || entrada.acoes.jump || entrada.PadPressionado(0) || entrada.TeclaPressionada(UnityEngine.InputSystem.Key.Enter)))
                Avancar();
        }
    }
}
