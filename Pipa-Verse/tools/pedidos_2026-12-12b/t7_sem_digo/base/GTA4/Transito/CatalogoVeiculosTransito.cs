using System;
using UnityEngine;

namespace PipaVerse.GTA4
{
    /// <summary>
    /// TRA-08 / TRA-09 / TRA-10: catálogo de veículos do trânsito com os atributos de spawn do vehicles.ide do GTA IV
    /// (Frq = peso: 100 comuns, 10 caminhões/vans/ônibus, 20–50 esportivos; Swankness = classe 0–5) e as flags de IA
    /// avoidturns (evita conversões, peso 4:1 para seguir reto) e onlyduringofficehours (só 7–18 h), mais o grupo
    /// ONLY_IN_NATIVE_ZONE do cargrp.dat e a tabela bairro × carros (o carro combina com o motorista e com a zona).
    /// Modelos sem prefab em Resources/Trafego/Veiculos/ ficam no catálogo como gancho (não nascem).
    /// </summary>
    [CreateAssetMenu(menuName = "PipaVerse/GTA4/Catálogo de veículos do trânsito", fileName = "CatalogoVeiculosTransito")]
    public class CatalogoVeiculosTransito : ScriptableObject
    {
        [Serializable]
        public class Modelo
        {
            public string nome;                       // = nome do prefab em Resources/Trafego/Veiculos/
            public float peso = 100f;                 // Frq
            [Range(0, 5)] public int classe = 2;      // Swankness
            public bool evitaCurvas;                  // avoidturns
            public bool soHorarioComercial;           // onlyduringofficehours (7–18 h)
            public bool viatura;                      // conta no % de viaturas (TRA-10)
            public BairroPop[] soNaZona;              // ONLY_IN_NATIVE_ZONE (vazio = qualquer)
            [Tooltip("Multiplicador por bairro: Vila, LajeNova, Arena, Centro, Parque, Praça (TRA-08)")]
            public float[] porBairro = { 1, 1, 1, 1, 1, 1 };
        }

        public Modelo[] modelos;
        public float horaComercialIni = 7f, horaComercialFim = 18f;
        public float pesoRetoEvitaCurvas = 4f;        // 4:1

        static CatalogoVeiculosTransito padrao;
        public static CatalogoVeiculosTransito Padrao { get { if (padrao == null) { padrao = CreateInstance<CatalogoVeiculosTransito>(); padrao.name = "Catalogo_padrao"; padrao.PreencherPadrao(); } return padrao; } }

        public void PreencherPadrao()
        {
            modelos = new[]
            {
                // Vila/morro = velhos (BlackPoor: Emperor, Willard, Manana…); Centro = novos (Business: Oracle, Turismo)
                new Modelo { nome = "Fusca",    peso = 100, classe = 1, porBairro = new float[] { 3f, 3f, 1.5f, 0.5f, 1f, 1f } },
                new Modelo { nome = "Chevette", peso = 100, classe = 1, porBairro = new float[] { 3f, 3f, 1.5f, 1f, 1f, 1f } },
                new Modelo { nome = "Kia",      peso = 100, classe = 3, porBairro = new float[] { 0.5f, 0.7f, 1f, 3f, 1.5f, 2f } },
                new Modelo { nome = "Onibus",   peso = 10,  classe = 2, evitaCurvas = true },
                // ganchos (sem prefab ainda): van de entrega e caminhão do gás/água só em horário comercial; viatura
                new Modelo { nome = "VanEntrega",  peso = 10, classe = 2, soHorarioComercial = true, porBairro = new float[] { 1f, 1f, 2f, 1.5f, 0.5f, 1f } },
                new Modelo { nome = "CaminhaoGas", peso = 10, classe = 1, soHorarioComercial = true, evitaCurvas = true, porBairro = new float[] { 2f, 2f, 1f, 0.3f, 0.3f, 0.5f } },
                new Modelo { nome = "Viatura",     peso = 0,  classe = 2, viatura = true },
            };
        }

        public Modelo De(string nome)
        {
            if (modelos != null && nome != null) foreach (var m in modelos) if (m.nome == nome) return m;
            return null;
        }

        /// <summary>Nome do modelo pelo nome do objeto do trânsito ("Trafego_Fusca_12" → Fusca).</summary>
        public static string ModeloDoObjeto(string nomeObjeto)
        {
            if (string.IsNullOrEmpty(nomeObjeto) || !nomeObjeto.StartsWith("Trafego_")) return null;
            var s = nomeObjeto.Substring(8); int u = s.LastIndexOf('_');
            return u > 0 ? s.Substring(0, u) : s;
        }

        public bool NoHorario(Modelo m, float hora) => m == null || !m.soHorarioComercial || (hora >= horaComercialIni && hora < horaComercialFim);

        /// <summary>Peso do modelo neste bairro e hora (0 = não pode).</summary>
        public float Peso(Modelo m, BairroPop b, float hora)
        {
            if (m == null) return 1f;
            if (!NoHorario(m, hora)) return 0f;
            if (m.soNaZona != null && m.soNaZona.Length > 0 && Array.IndexOf(m.soNaZona, b) < 0) return 0f;
            float k = m.porBairro != null && (int)b < m.porBairro.Length ? m.porBairro[(int)b] : 1f;
            return m.peso * k;
        }

        /// <summary>TRA-08: sorteio do modelo para o bairro/hora (só modelos com prefab). Para o Povoar do TrafegoCidade (ver relatório).</summary>
        public string Sortear(BairroPop b, float hora, System.Random rnd, bool incluirOnibus = false)
        {
            float tot = 0f;
            foreach (var m in modelos) if ((incluirOnibus || m.nome != "Onibus") && !m.viatura && TemPrefab(m.nome)) tot += Peso(m, b, hora);
            if (tot <= 0f) return "Fusca";
            float x = (float)rnd.NextDouble() * tot;
            foreach (var m in modelos)
            {
                if ((!incluirOnibus && m.nome == "Onibus") || m.viatura || !TemPrefab(m.nome)) continue;
                x -= Peso(m, b, hora); if (x < 0f) return m.nome;
            }
            return "Fusca";
        }

        static readonly System.Collections.Generic.Dictionary<string, bool> prefab = new System.Collections.Generic.Dictionary<string, bool>();
        public static bool TemPrefab(string nome)
        {
            if (!prefab.TryGetValue(nome, out var t)) prefab[nome] = t = Resources.Load<GameObject>("Trafego/Veiculos/" + nome) != null;
            return t;
        }

        /// <summary>TRA-09 avoidturns: multiplicador do peso de "reto" no sorteio do cruzamento (Motorista.Escolher — ver relatório).</summary>
        public float MultReto(string modeloNome) { var m = De(modeloNome); return m != null && m.evitaCurvas ? pesoRetoEvitaCurvas : 1f; }
    }
}
