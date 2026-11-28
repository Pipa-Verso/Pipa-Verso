using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.GTA4
{
    /// <summary>
    /// Catálogo de fichas por modelo do Pipa Verse (Chevette, Kia, Fusca, Onibus, Kombi, Moto, BMX).
    /// Se existir Resources/GTA4/CatalogoVeiculos.asset, ele manda (ajustável no Inspector); senão usa os padrões abaixo,
    /// que são os números do GTA IV (VEI-02 médias por classe; VEI-03 análogos) com a massa real brasileira.
    /// </summary>
    [CreateAssetMenu(menuName = "Pipa Verse/GTA4/Catálogo de Veículos", fileName = "CatalogoVeiculos")]
    public class CatalogoVeiculos : ScriptableObject
    {
        public List<FichaVeiculo> fichas = new List<FichaVeiculo>();

        public FichaVeiculo Achar(string modelo)
        {
            foreach (var f in fichas) if (f != null && string.Equals(f.nome, modelo, System.StringComparison.OrdinalIgnoreCase)) return f;
            return null;
        }
    }

    public static class TabelaHandling
    {
        static readonly Dictionary<string, FichaVeiculo> cache = new Dictionary<string, FichaVeiculo>();
        static CatalogoVeiculos catalogo; static bool procurou;

        /// <summary>Ficha do modelo (nome do prefab em Resources/Trafego/Veiculos, sem "(Clone)"). Nunca devolve null.</summary>
        public static FichaVeiculo Ficha(string modelo)
        {
            if (string.IsNullOrEmpty(modelo)) modelo = "Popular";
            if (!procurou) { catalogo = Resources.Load<CatalogoVeiculos>("GTA4/CatalogoVeiculos"); procurou = true; }
            var f = catalogo != null ? catalogo.Achar(modelo) : null;
            if (f != null) return f;
            if (cache.TryGetValue(modelo, out f) && f != null) return f;
            f = Padrao(modelo); cache[modelo] = f; return f;
        }

        /// <summary>Modelo pelo nome do objeto do trânsito ("Trafego_Chevette_03" → "Chevette").</summary>
        public static string ModeloDoNome(string nome)
        {
            foreach (var m in Modelos) if (nome.IndexOf(m, System.StringComparison.OrdinalIgnoreCase) >= 0) return m;
            return "Popular";
        }

        public static readonly string[] Modelos = { "Chevette", "Kia", "Fusca", "Onibus", "Kombi", "Moto", "BMX" };

        /// <summary>VEI-02: média da classe no GTA IV.</summary>
        public static FichaVeiculo Classe(ClasseVeiculo c)
        {
            var f = ScriptableObject.CreateInstance<FichaVeiculo>();
            f.classe = c; f.nome = c.ToString();
            switch (c)
            {
                //            massa  arrasto cmY    tração marchas Tf     vMax  freio esterço μ+    μ-    lat°  Sf    curso Dd
                case ClasseVeiculo.Popular:        Por(f, 1770, 4.8f, -0.09f, 0.22f, 5, 0.150f, 134, 0.22f, 35, 1.19f, 0.91f, 14.3f, 1.51f, 0.30f, 0.78f); break;
                case ClasseVeiculo.Muscle:         Por(f, 1720, 6.5f, -0.14f, 0.00f, 5, 0.184f, 138, 0.22f, 35, 1.21f, 0.95f, 15.1f, 1.38f, 0.32f, 0.80f); break;
                case ClasseVeiculo.Esportivo:      Por(f, 1540, 7.3f, -0.16f, 0.08f, 5, 0.234f, 156, 0.33f, 34, 1.42f, 1.15f, 13.6f, 2.07f, 0.22f, 0.73f); f.amortCompressao = 1.4f; f.amortRetorno = 1.6f; f.compressaoSuave = true; break;
                case ClasseVeiculo.SuvPicape:      Por(f, 2860, 6.2f, -0.16f, 0.39f, 5, 0.161f, 133, 0.21f, 35, 1.10f, 0.85f, 15.6f, 1.39f, 0.37f, 0.80f); f.eixoRigido = true; f.foraDeEstrada = true; f.molaPneu = 0.18f; break;
                case ClasseVeiculo.Van:            Por(f, 2670, 5.4f, -0.09f, 0.00f, 5, 0.130f, 120, 0.19f, 32, 1.02f, 0.82f, 14.0f, 1.73f, 0.32f, 0.80f); f.percentSubmerso = 80f; f.grupoAnimacao = 13; break;
                case ClasseVeiculo.CaminhaoOnibus: Por(f, 8380, 4.4f, -0.13f, 0.04f, 6, 0.117f, 115, 0.17f, 39, 0.92f, 0.75f, 15.9f, 1.30f, 0.38f, 0.76f);
                    f.inerciaMotor = 0.3f; f.freioFrente = 0.55f; f.grande = true; f.foraDeEstrada = true; f.percentSubmerso = 80f; f.suspensaoFrente = 0.6f; f.molaPneu = 0.20f; f.grupoAnimacao = 2; break;
                case ClasseVeiculo.Moto:           Por(f, 257, 10.3f, -0.04f, 0.00f, 5, 0.207f, 125, 0.71f, 35, 1.50f, 1.23f, 13.8f, 4.14f, 0.33f, 0.80f);
                    f.freioFrente = 0.7f; f.amortCompressao = 2.4f; f.amortRetorno = 2.4f; f.danoColisao = 0.5f; f.molaPneu = 0.11f; break;
                case ClasseVeiculo.Bicicleta:      Por(f, 95, 10.3f, 0.30f, 0.00f, 1, 0.06f, 40, 0.71f, 45, 1.50f, 1.23f, 13.8f, 4.14f, 0.15f, 0.80f);
                    f.freioFrente = 0.7f; f.inclinacaoMax = 40f; f.molaPneu = 0.10f; f.abs = false; break;   // VEI-15: BMX ≈ 40°
            }
            return f;
        }

        static void Por(FichaVeiculo f, float m, float arr, float cmY, float tt, int tg, float tf, float vmax, float tb, float ts,
                        float muMax, float muMin, float lat, float sf, float curso, float dd)
        {
            f.massa = m; f.arrasto = arr; f.centroMassa = new Vector3(0f, cmY, 0f); f.tracaoDianteira = tt; f.marchas = tg; f.forcaMotor = tf;
            f.vMaxKmh = vmax; f.freio = tb; f.esterco = ts; f.muPico = muMax; f.muDerrapando = muMin; f.anguloPicoLateral = lat;
            f.molaRigidez = sf; f.cursoCima = curso * 0.4f; f.cursoBaixo = -curso * 0.6f; f.danoDeformacao = dd;
        }

        /// <summary>VEI-03: ficha-base de cada veículo brasileiro (massa real + proporções do análogo do GTA IV).</summary>
        public static FichaVeiculo Padrao(string modelo)
        {
            FichaVeiculo f;
            switch (modelo.ToLowerInvariant())
            {
                case "chevette":   // FUTO (tração traseira, Tf 0,20, μ 1,35/1,15, Dd 0,8) com a suspensão velha do MANANA (Sf 1,1, Scd 0,6, curso 0,34, Sb 0,52)
                    f = Classe(ClasseVeiculo.Popular); f.nome = "Chevette"; f.massa = 890f; f.tracaoDianteira = 0f;
                    f.marchas = 4;                                  // Chevette real: 4 marchas (casa com as animações marcha_1_2..3_4 do MotoristaVeiculo)
                    f.forcaMotor = 0.20f; f.vMaxKmh = 140f; f.muPico = 1.35f; f.muDerrapando = 1.15f;
                    f.molaRigidez = 1.1f; f.amortCompressao = 0.6f; f.amortRetorno = 0.6f; f.cursoCima = 0.14f; f.cursoBaixo = -0.20f; f.suspensaoFrente = 0.52f;
                    f.danoDeformacao = 0.8f; f.abs = false; f.valor = 9000; break;
                case "kia":        // BLISTA (tração dianteira, Tf 0,18, Vmáx 150, μ 1,5/1,2, Sf 1,8, Dd 0,5)
                    f = Classe(ClasseVeiculo.Popular); f.nome = "Kia"; f.massa = 950f; f.tracaoDianteira = 1f;
                    f.forcaMotor = 0.18f; f.vMaxKmh = 150f; f.muPico = 1.5f; f.muDerrapando = 1.2f; f.molaRigidez = 1.8f; f.danoDeformacao = 0.5f;
                    f.compressaoSuave = true; f.valor = 20000; break;
                case "fusca":      // EMPEROR2 lata-velha (Sf 1,1, amortecedor 0,5/0,5 gasto, Sr +0,02, 4 marchas); motor atrás → CM para trás
                    f = Classe(ClasseVeiculo.Popular); f.nome = "Fusca"; f.massa = 800f; f.tracaoDianteira = 0f; f.marchas = 4;
                    f.forcaMotor = 0.14f; f.vMaxKmh = 120f; f.molaRigidez = 1.1f; f.amortCompressao = 0.5f; f.amortRetorno = 0.5f;
                    f.suspensaoLevanta = 0.02f; f.centroMassa = new Vector3(0f, -0.09f, -0.30f); f.abs = false; f.valor = 7000; break;
                case "onibus":     // BUS (Tg 6, Tf 0,12, Ti 0,3, Vmáx 135, freio 0,15, bias 0,55, esterço 40°, μ 0,90/0,75, curso 0,45, IS_BIG)
                    f = Classe(ClasseVeiculo.CaminhaoOnibus); f.nome = "Onibus"; f.massa = 12000f; f.marchas = 6;
                    f.forcaMotor = 0.12f; f.inerciaMotor = 0.3f; f.vMaxKmh = 135f; f.freio = 0.15f; f.freioFrente = 0.55f; f.esterco = 40f;
                    f.muPico = 0.90f; f.muDerrapando = 0.75f; f.molaRigidez = 1.0f; f.cursoCima = 0.18f; f.cursoBaixo = -0.27f;
                    f.centroMassa = new Vector3(0f, -0.20f, 0f); f.grande = true; f.grupoAnimacao = 16; f.danoArma = 1f; f.valor = 60000; break;
                case "kombi":      // BURRITO/SPEEDO (Tf 0,13–0,16, Vmáx 125–130) + eixo rígido (VEI-12)
                    f = Classe(ClasseVeiculo.Van); f.nome = "Kombi"; f.massa = 1200f; f.forcaMotor = 0.13f; f.vMaxKmh = 125f; f.marchas = 4;
                    f.eixoRigido = true; f.centroMassa = new Vector3(0f, -0.09f, -0.25f); f.abs = false; break;
                case "moto":       // FAGGIO (200 kg, 4 marchas, Tf 0,15, Vmáx 80); entregador: inclinação 30–35°
                    f = Classe(ClasseVeiculo.Moto); f.nome = "Moto"; f.massa = 200f; f.marchas = 4; f.forcaMotor = 0.15f; f.vMaxKmh = 80f;
                    f.inclinacaoMax = 32f; f.forcaInclinarFrente = 4.5f; f.forcaInclinarTras = 5f; break;
                case "bmx":
                    f = Classe(ClasseVeiculo.Bicicleta); f.nome = "BMX"; break;
                default:
                    f = Classe(ClasseVeiculo.Popular); f.nome = modelo; break;
            }
            return f;
        }
    }
}
