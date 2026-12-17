using System;
using System.Collections.Generic;
using UnityEngine;
using PipaVerse.UI;

namespace PipaVerse.GTA4
{
    // MUN-13 — Layout do HUD em coordenadas normalizadas. Origem: GTA IV common\data\hud.dat (seção HD; 0–1 da tela, y de cima
    // para baixo) e hudColor.dat. Só a LÓGICA do GTA: o visual continua o Pipaverso (fontes/cores do Pv).
    public enum ElementoHud { Radar, Procurado, Dinheiro, Arma, NomeArea, Rua, Veiculo, Legenda, Ajuda, Mira }

    [Serializable]
    public class PosicaoHud
    {
        public ElementoHud elemento;
        [Tooltip("Posição 0–1 (hud.dat: x da esquerda, y DE CIMA).")] public Vector2 posicao;
        [Tooltip("Tamanho 0–1 da tela (0 = mantém o tamanho em pixels do elemento).")] public Vector2 tamanho;
        [Tooltip("Pivô do elemento (0,1 = canto sup. esq.; 1,0.5 = alinhado à direita).")] public Vector2 pivo = new Vector2(0.5f, 0.5f);
        [Tooltip("Alfa do hud.dat (0–255; 0 = não mexe).")] public int alfa;
        [Tooltip("Elemento da cena (RectTransform) a posicionar.")] public RectTransform alvo;
        public PosicaoHud() { }
        public PosicaoHud(ElementoHud e, float x, float y, float w, float h, float px, float py, int a) { elemento = e; posicao = new Vector2(x, y); tamanho = new Vector2(w, h); pivo = new Vector2(px, py); alfa = a; }
    }

    public class LayoutHud : MonoBehaviour
    {
        public List<PosicaoHud> posicoes = new List<PosicaoHud>
        {
            new PosicaoHud(ElementoHud.Radar,     0.064f, 0.745f, 0.161f, 0.211f, 0f, 1f, 150),  // radar
            new PosicaoHud(ElementoHud.Procurado, 0.929f, 0.032f, 0f, 0f, 1f, 0.5f, 0),          // estrelas de procurado
            new PosicaoHud(ElementoHud.Dinheiro,  0.929f, 0.055f, 0f, 0f, 1f, 0.5f, 0),
            new PosicaoHud(ElementoHud.Arma,      0.929f, 0.090f, 0f, 0f, 1f, 0.5f, 0),          // canto sup. direito (posição exata não lida)
            new PosicaoHud(ElementoHud.Veiculo,   0.929f, 0.832f, 0f, 0f, 1f, 0.5f, 0),
            new PosicaoHud(ElementoHud.NomeArea,  0.929f, 0.872f, 0f, 0f, 1f, 0.5f, 0),
            new PosicaoHud(ElementoHud.Rua,       0.929f, 0.912f, 0f, 0f, 1f, 0.5f, 0),
            new PosicaoHud(ElementoHud.Legenda,   0.5f,   0.952f, 0f, 0f, 0.5f, 0.5f, 0),
            new PosicaoHud(ElementoHud.Ajuda,     0.072f, 0.055f, 0f, 0f, 0f, 1f, 0),
            new PosicaoHud(ElementoHud.Mira,      0.5f,   0.5f,   0.020f, 0.027f, 0.5f, 0.5f, 200),
        };

        // hudColor.dat (paleta apagada): branco 225, vermelho 153/69/69, azul 74/148/160, amarelo 206/169/13, verde 87/124/88
        public static readonly Color BrancoGta = new Color(225 / 255f, 225 / 255f, 225 / 255f);
        public static readonly Color VermelhoGta = new Color(153 / 255f, 69 / 255f, 69 / 255f);
        public static readonly Color AzulGta = new Color(74 / 255f, 148 / 255f, 160 / 255f);
        public static readonly Color AmareloGta = new Color(206 / 255f, 169 / 255f, 13 / 255f);
        public static readonly Color VerdeGta = new Color(87 / 255f, 124 / 255f, 88 / 255f);

        void Start() => AplicarTodos();

        public void AplicarTodos() { foreach (var p in posicoes) if (p.alvo != null) Aplicar(p.alvo, p); }

        public PosicaoHud Achar(ElementoHud e) { foreach (var p in posicoes) if (p.elemento == e) return p; return null; }

        /// <summary>Ancora o RectTransform na posição normalizada (y do GTA é de cima: vira 1 − y).</summary>
        public static void Aplicar(RectTransform rt, PosicaoHud p)
        {
            var a = new Vector2(p.posicao.x, 1f - p.posicao.y);
            rt.pivot = p.pivo;
            if (p.tamanho.x > 0f && p.tamanho.y > 0f)
            {
                // âncoras abraçam a área: cresce junto com a tela, como no GTA
                var min = new Vector2(a.x - p.tamanho.x * p.pivo.x, a.y - p.tamanho.y * p.pivo.y);
                rt.anchorMin = min; rt.anchorMax = min + p.tamanho;
                rt.offsetMin = rt.offsetMax = Vector2.zero;
            }
            else
            {
                rt.anchorMin = rt.anchorMax = a;
                rt.anchoredPosition = Vector2.zero;
            }
            if (p.alfa > 0)
            {
                var g = rt.GetComponent<CanvasGroup>() ?? rt.gameObject.AddComponent<CanvasGroup>();
                g.alpha = p.alfa / 255f;
            }
        }
    }

    /// <summary>
    /// MUN-13 — Nome do bairro e da rua no canto inferior direito ao entrar numa área (como o GTA IV), no visual Pipaverso
    /// (fonte Lilita One do Pv, papel com contorno tinta). Desenhado por IMGUI: não depende de prefab nem de Canvas.
    /// Chamada: NomeAreaHud.Mostrar("Vila", "Rua do Vento") — ou automático pelas ZonaNomeArea.
    /// </summary>
    public class NomeAreaHud : MonoBehaviour
    {
        [Tooltip("Tempo de entrada / visível / saída (s).")] public float entrar = 0.4f, visivel = 3.5f, sair = 1f;
        [Tooltip("Altura do texto em fração da altura da tela (bairro / rua).")] public float alturaBairro = 0.042f, alturaRua = 0.026f;
        string bairro = "", rua = ""; float t = -1f, alfa;
        GUIStyle estilo;
        static NomeAreaHud instancia;

        public static void Mostrar(string nomeBairro, string nomeRua = "")
        {
            if (instancia == null) instancia = new GameObject("NomeAreaHud").AddComponent<NomeAreaHud>();
            instancia.bairro = nomeBairro ?? ""; instancia.rua = nomeRua ?? ""; instancia.t = 0f;
        }

        void Awake() { instancia = this; }

        void Update()
        {
            if (t < 0f) return;
            t += Time.unscaledDeltaTime;
            float a = t < entrar ? t / entrar : t < entrar + visivel ? 1f : 1f - (t - entrar - visivel) / sair;
            alfa = Mathf.Clamp01(a);
            if (t > entrar + visivel + sair) { t = -1f; alfa = 0f; }
        }

        void OnGUI()
        {
            if (t < 0f || alfa <= 0f) return;
            if (estilo == null) { estilo = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleRight, wordWrap = false, clipping = TextClipping.Overflow }; estilo.font = Pv.Titulo; }
            Linha(bairro, 0.872f, alturaBairro, Pv.Papel);   // hud.dat: nome da área (0.929, 0.872)
            if (rua.Length > 0) Linha(rua, 0.912f, alturaRua, Pv.Creme);  // hud.dat: rua (0.929, 0.912)
        }

        void Linha(string texto, float y, float altura, Color cor)
        {
            float w = Screen.width, h = Screen.height;
            estilo.fontSize = Mathf.RoundToInt(altura * h);
            var r = new Rect(0f, y * h - altura * h, 0.929f * w, altura * h * 2f);
            var tinta = Pv.Tinta; tinta.a = alfa;
            float o = Mathf.Max(1f, altura * h * 0.07f);
            estilo.normal.textColor = tinta;
            GUI.Label(new Rect(r.x + o, r.y + o, r.width, r.height), texto, estilo);
            GUI.Label(new Rect(r.x - o, r.y + o, r.width, r.height), texto, estilo);
            GUI.Label(new Rect(r.x + o, r.y - o, r.width, r.height), texto, estilo);
            GUI.Label(new Rect(r.x - o, r.y - o, r.width, r.height), texto, estilo);
            cor.a = alfa; estilo.normal.textColor = cor;
            GUI.Label(r, texto, estilo);
        }
    }

    /// <summary>MUN-13 — Caixa de área com nome: quando o jogador entra, mostra o bairro/rua (uma vez por entrada).</summary>
    public class ZonaNomeArea : MonoBehaviour
    {
        public string bairro = "Vila";
        public string rua = "";
        public Vector3 tamanho = new Vector3(50, 30, 50);
        [Tooltip("Vazio = o Jogador da cena.")] public Transform jogador;
        bool dentro;

        void Update()
        {
            if (jogador == null) { var j = FindFirstObjectByType<PipaVerse.Jogador>(); if (j == null) return; jogador = j.transform; }
            var l = transform.InverseTransformPoint(jogador.position); l = Vector3.Scale(l, transform.lossyScale);
            var h = tamanho * 0.5f;
            bool agora = Mathf.Abs(l.x) <= h.x && Mathf.Abs(l.y) <= h.y && Mathf.Abs(l.z) <= h.z;
            if (agora && !dentro) NomeAreaHud.Mostrar(bairro, rua);
            dentro = agora;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);
            Gizmos.color = new Color(1f, 0.85f, 0.3f, 0.6f); Gizmos.DrawWireCube(Vector3.zero, tamanho);
        }
    }
}
