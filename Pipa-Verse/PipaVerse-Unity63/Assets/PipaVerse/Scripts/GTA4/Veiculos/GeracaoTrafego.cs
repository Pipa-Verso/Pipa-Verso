using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.GTA4
{
    /// <summary>VEI-13: uma linha da tabela de geração (vehicles.ide Frq/MaxNum/flags + cargrp.dat + DefDirtLevel).</summary>
    [System.Serializable]
    public class LinhaGeracao
    {
        public string modelo;
        [Tooltip("Frq: 100 comum, 30 táxi/esportivo/moto, 10 caminhão/van/ônibus")] public float peso = 100f;
        [Tooltip("MaxNum: quantos ao mesmo tempo (999 = livre)")] public int maximo = 999;
        [Tooltip("onlyduringofficehours: só das horaInicio às horaFim")] public bool soHorarioComercial;
        public float horaInicio = 7f, horaFim = 19f;
        [Tooltip("Bairros onde aparece (vazio = todos). Vila, LajeNova, Centro, Arena, Parque, Praca, Morro")] public string[] bairros = new string[0];
        [Tooltip("DefDirtLevel: sujeira mínima 0 novo, 0,3 comum, 0,7–0,9 caminhão")] [Range(0, 1)] public float sujeiraMin = 0.3f;
        [Range(0, 1)] public float sujeiraMax = 0.6f;
        [Tooltip("avoidturns: grande, prefere seguir reto/vias largas")] public bool evitaConversoes;
        [Tooltip("Coluna 1–5 de luxo (inferida)")] [Range(1, 5)] public int luxo = 2;
    }

    /// <summary>
    /// VEI-13: geração do trânsito com "cara do bairro". Peso no sorteio, limite simultâneo, horário comercial (vans/caminhões só
    /// de dia, pela hora do CicloDiaNoite), bairros e sujeira. O TrafegoCidade pede <see cref="Sortear"/> em vez de
    /// Carros[criados % Carros.Length] (ver importar/01_veiculos.md). Só sorteia modelos que existem em Resources/Trafego/Veiculos.
    /// </summary>
    [CreateAssetMenu(menuName = "Pipa Verse/GTA4/Geração do Trânsito", fileName = "GeracaoTrafego")]
    public class GeracaoTrafego : ScriptableObject
    {
        public List<LinhaGeracao> linhas = Padrao();

        public static List<LinhaGeracao> Padrao() => new List<LinhaGeracao>
        {
            // Vila e morro: carro velho com sujeira alta (cargrp HARLEM/BRONX/BUMS); Centro: limpos (SHOPPING_RICH)
            new LinhaGeracao { modelo = "Chevette", peso = 100, sujeiraMin = 0.5f, sujeiraMax = 0.9f, luxo = 1, bairros = new[] { "Vila", "Morro", "LajeNova", "Arena", "Praca" } },
            new LinhaGeracao { modelo = "Fusca",    peso = 100, sujeiraMin = 0.5f, sujeiraMax = 0.9f, luxo = 1, bairros = new[] { "Vila", "Morro", "LajeNova", "Parque", "Praca" } },
            new LinhaGeracao { modelo = "Kia",      peso = 100, sujeiraMin = 0.0f, sujeiraMax = 0.3f, luxo = 3 },
            new LinhaGeracao { modelo = "Kombi",    peso = 10,  maximo = 8, soHorarioComercial = true, sujeiraMin = 0.5f, sujeiraMax = 0.8f, evitaConversoes = true, luxo = 1 },
            new LinhaGeracao { modelo = "Moto",     peso = 30,  sujeiraMin = 0.3f, sujeiraMax = 0.6f, luxo = 2 },
            new LinhaGeracao { modelo = "Onibus",   peso = 10,  maximo = 25, sujeiraMin = 0.3f, sujeiraMax = 0.6f, evitaConversoes = true, luxo = 2 },
        };

        static GeracaoTrafego ativa; static bool procurou;
        static readonly Dictionary<string, bool> existe = new Dictionary<string, bool>();

        /// <summary>Tabela em uso (Resources/GTA4/GeracaoTrafego.asset ou o padrão).</summary>
        public static List<LinhaGeracao> Tabela
        {
            get
            {
                if (!procurou) { ativa = Resources.Load<GeracaoTrafego>("GTA4/GeracaoTrafego"); procurou = true; }
                return ativa != null && ativa.linhas.Count > 0 ? ativa.linhas : (padrao ??= Padrao());
            }
        }
        static List<LinhaGeracao> padrao;

        static bool Existe(string modelo)
        {
            if (!existe.TryGetValue(modelo, out bool e)) { e = Resources.Load<GameObject>("Trafego/Veiculos/" + modelo) != null; existe[modelo] = e; }
            return e;
        }

        /// <summary>
        /// Sorteia o modelo para nascer. contagem = quantos de cada modelo já existem; viaLarga = avenida/coletora
        /// (quem evita conversões só nasce nela). Devolve null se nada couber.
        /// </summary>
        public static LinhaGeracao Sortear(string bairro, float hora, bool viaLarga, IDictionary<string, int> contagem, System.Random rnd)
        {
            float tot = 0f;
            var t = Tabela;
            for (int pass = 0; pass < 2; pass++)
            {
                float x = (float)rnd.NextDouble() * tot;
                foreach (var l in t)
                {
                    if (!Pode(l, bairro, hora, viaLarga, contagem)) continue;
                    if (pass == 0) tot += l.peso;
                    else { if (x < l.peso) return l; x -= l.peso; }
                }
                if (tot <= 0f) return null;
            }
            return null;
        }

        static bool Pode(LinhaGeracao l, string bairro, float hora, bool viaLarga, IDictionary<string, int> contagem)
        {
            if (string.IsNullOrEmpty(l.modelo) || l.peso <= 0f || !Existe(l.modelo)) return false;
            if (contagem != null && contagem.TryGetValue(l.modelo, out int n) && n >= l.maximo) return false;
            if (l.soHorarioComercial && (hora < l.horaInicio || hora > l.horaFim)) return false;
            if (l.evitaConversoes && !viaLarga) return false;
            if (l.bairros != null && l.bairros.Length > 0 && !string.IsNullOrEmpty(bairro))
            {
                bool ok = false; foreach (var b in l.bairros) if (string.Equals(b, bairro, System.StringComparison.OrdinalIgnoreCase)) { ok = true; break; }
                if (!ok) return false;
            }
            return true;
        }

        /// <summary>Sujeira sorteada para o modelo (0..1), entre sujeiraMin e sujeiraMax.</summary>
        public static float Sujeira(LinhaGeracao l, System.Random rnd) => l == null ? 0.3f : Mathf.Lerp(l.sujeiraMin, l.sujeiraMax, (float)rnd.NextDouble());

        /// <summary>Bairro pelo ponto (VEI-13). 16/10: ligado ao mapa de bairros do ZonasCidade (mesmos nomes: Vila, LajeNova, Arena,
        /// Centro, Parque, Praca) — o Kia vale em todo bairro, então nenhum fica sem carro. Quem tiver outro mapa troca este delegado.</summary>
        public static System.Func<Vector3, string> BairroEm = p => ZonasCidade.BairroEm(p).ToString();
    }
}
