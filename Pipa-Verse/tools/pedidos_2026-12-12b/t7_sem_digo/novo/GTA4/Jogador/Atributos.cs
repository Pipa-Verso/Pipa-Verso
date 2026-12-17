using System;
using UnityEngine;

namespace PipaVerse.GTA4
{
    // JOG-08 — Atributos que sobem com o uso. Origem: GTA IV common\data\ar_stats.dat (herança do SA, ainda carregado) e
    // statdisp.dat (mensagens nos limiares). Escala 0–999. "Taxa de exercício 10 = 1 s conta 1 s".
    public enum Atributo { FolegoBike, FolegoNatacao, FolegoCorrida, Correr, HabilidadeBike, FolegoSubaquatico, Musculo, VidaMaxima }

    [Serializable]
    public class RegraAtributo
    {
        public Atributo atributo;
        [Tooltip("Incremento ao completar o intervalo.")] public int incremento;
        [Tooltip("Taxa de exercício (10 = 1 s conta 1 s).")] public float taxa = 10f;
        [Tooltip("Taxa no sprint.")] public float taxaSprint = 10f;
        [Tooltip("Intervalo (s de exercício contados) para ganhar o incremento.")] public float intervalo = 300f;
        [Tooltip("Limiares do statdisp.dat para avisar no HUD.")] public int[] limiares = new int[0];
        public string nomeTela;
        public RegraAtributo() { }
        public RegraAtributo(Atributo a, int inc, float tx, float txs, float iv, string nome, params int[] lim) { atributo = a; incremento = inc; taxa = tx; taxaSprint = txs; intervalo = iv; nomeTela = nome; limiares = lim; }
    }

    public class Atributos : MonoBehaviour
    {
        public RegraAtributo[] regras =
        {
            new RegraAtributo(Atributo.FolegoBike,        50,  5f, 15f, 300f, "Fôlego na bike",   100,200,300,400,500,600,700,800,900,999),
            new RegraAtributo(Atributo.FolegoNatacao,     50, 10f, 15f, 180f, "Fôlego no nado",   100,200,300,400,500,600,700,800,900,999),
            new RegraAtributo(Atributo.FolegoCorrida,     10, 10f, 10f, 300f, "Fôlego na corrida",100,200,300,400,500,600,700,800,900,999),
            new RegraAtributo(Atributo.Correr,             5,  5f,  5f, 300f, "Corrida"),
            new RegraAtributo(Atributo.HabilidadeBike,    50, 10f, 10f, 120f, "Manha na bike",    20,200,400,800,999),
            new RegraAtributo(Atributo.FolegoSubaquatico, 50, 10f, 10f,  60f, "Fôlego embaixo d'água", 50,250,500,750,999),
            new RegraAtributo(Atributo.Musculo,           10,  5f,  5f, 300f, "Músculo"),
            new RegraAtributo(Atributo.VidaMaxima,        20, 10f, 10f, 600f, "Vida"),
        };
        [Header("Mergulho (Mergulho.FOLEGO = 30 s)")]
        public float folegoMinimo = 30f, folegoMaximo = 60f;
        [Tooltip("Salvar em PlayerPrefs.")] public bool salvar = true;

        readonly int[] valor = new int[8];
        readonly float[] acumulado = new float[8];
        public static Atributos Instancia { get; private set; }
        public event Action<Atributo, int, string> AoAtingirLimiar;

        PipaVerse.Jogador j; Component mergulho, pedalar, skate;
        System.Reflection.PropertyInfo pSub, pPed, pSk;

        public int Valor(Atributo a) => valor[(int)a];
        /// <summary>Segundos de fôlego embaixo d'água: 30 s (0) → 60 s (999). Mergulho.cs deve ler isto no lugar de FOLEGO.</summary>
        public static float SegundosFolego => Instancia == null ? 30f : Mathf.Lerp(Instancia.folegoMinimo, Instancia.folegoMaximo, Instancia.valor[(int)Atributo.FolegoSubaquatico] / 999f);

        void Awake()
        {
            Instancia = this;
            j = GetComponent<PipaVerse.Jogador>();
            if (salvar) for (int i = 0; i < valor.Length; i++) valor[i] = PlayerPrefs.GetInt("gta4_atrib_" + i, 0);
            mergulho = Comp("PipaVerse.Mergulho", "Submerso", out pSub);
            pedalar = Comp("PipaVerse.Pedalar", "Ativo", out pPed);
            skate = Comp("PipaVerse.Skate", "Ativo", out pSk);
        }

        Component Comp(string tipo, string prop, out System.Reflection.PropertyInfo p)
        {
            p = null; var t = Type.GetType(tipo + ", Assembly-CSharp"); if (t == null) return null;
            p = t.GetProperty(prop); return GetComponent(t);
        }

        static bool Ler(Component c, System.Reflection.PropertyInfo p) => c != null && p != null && (bool)p.GetValue(c);

        /// <summary>Conta 'segundos' de exercício (com a taxa da regra).</summary>
        public void Exercitar(Atributo a, float segundos, bool sprint = false)
        {
            var r = regras[(int)a];
            acumulado[(int)a] += segundos * (sprint ? r.taxaSprint : r.taxa) / 10f;
            while (acumulado[(int)a] >= r.intervalo) { acumulado[(int)a] -= r.intervalo; Somar(a, r.incremento); }
        }

        /// <summary>Soma direto (luta: músculo +10; parado muito tempo: −15).</summary>
        public void Somar(Atributo a, int quanto)
        {
            int antes = valor[(int)a];
            int depois = Mathf.Clamp(antes + quanto, 0, 999);
            valor[(int)a] = depois;
            if (salvar) PlayerPrefs.SetInt("gta4_atrib_" + (int)a, depois);
            var r = regras[(int)a];
            foreach (var l in r.limiares)
                if (antes < l && depois >= l)
                {
                    string msg = $"{r.nomeTela} subiu! ({depois}/999)";
                    AoAtingirLimiar?.Invoke(a, l, msg);
                    AvisarHud(msg);
                }
        }

        static System.Reflection.MethodInfo toast; static Component hud;
        static void AvisarHud(string msg)
        {
            if (hud == null)
            {
                var t = Type.GetType("PipaVerse.UI.HudUI, Assembly-CSharp") ?? Type.GetType("PipaVerse.HudUI, Assembly-CSharp");
                if (t == null) return;
                hud = (Component)FindFirstObjectByType(t);
                toast = t.GetMethod("Toast");
            }
            if (hud != null && toast != null) toast.Invoke(hud, new object[] { msg, "neutro", 2.6f });
        }

        void Update()
        {
            if (j == null) return;
            float dt = Time.deltaTime;
            bool sprint = IntencaoJogador.Correr(j);
            if (Ler(mergulho, pSub)) Exercitar(Atributo.FolegoSubaquatico, dt);
            else if (j.Nadando) Exercitar(Atributo.FolegoNatacao, dt, sprint);
            else if (Ler(pedalar, pPed) || Ler(skate, pSk)) { Exercitar(Atributo.FolegoBike, dt, sprint); Exercitar(Atributo.HabilidadeBike, dt); }
            else if (j.grounded && j.speed > 3f) { Exercitar(Atributo.Correr, dt); if (sprint && j.speed > 5f) Exercitar(Atributo.FolegoCorrida, dt); }
        }

        void OnApplicationQuit() { if (salvar) PlayerPrefs.Save(); }
    }
}
