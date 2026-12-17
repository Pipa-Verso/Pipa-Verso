using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.GTA4
{
    /// <summary>VEI-09: uma linha do materials.dat do GTA IV (TYRE_GRIP, WET_GRIP, ROUGHNESS, RAGE_FRICTION).</summary>
    [System.Serializable]
    public struct MaterialSuperficie
    {
        public string nome;
        [Tooltip("Palavras (no nome do PhysicsMaterial, da tag, do objeto ou do material) que identificam a superfície")] public string[] chaves;
        [Tooltip("TYRE_GRIP: substitui o atrito para pneus")] public float aderencia;
        [Tooltip("WET_GRIP: somado × chuva (0..1)")] public float aderenciaChuva;
        [Tooltip("ROUGHNESS 0–3: tremor de câmera/guidão e ruído de rolagem")] public int aspereza;
        [Tooltip("RAGE_FRICTION: atrito de corpo rígido")] public float atritoCorpo;

        public float Grip(float chuva) => Mathf.Max(0.05f, aderencia + aderenciaChuva * Mathf.Clamp01(chuva));
    }

    /// <summary>
    /// VEI-09: tabela de aderência por superfície e chuva. Fórmula (inferida): grip = TYRE_GRIP + WET_GRIP × umidade.
    /// Usada pelas rodas do CarroDirigivel e disponível para BMX/skate (Superficies.Em(ponto)).
    /// </summary>
    [CreateAssetMenu(menuName = "Pipa Verse/GTA4/Superfícies", fileName = "SuperficiesVeiculo")]
    public class SuperficiesVeiculo : ScriptableObject
    {
        public MaterialSuperficie[] tabela = Padrao();

        public static MaterialSuperficie[] Padrao() => new[]
        {
            // nome, chaves, grip, chuva, aspereza, atrito corpo — números do materials.dat (VEI-09)
            S("Asfalto",        new[] { "asfalto", "tarmac", "rua", "estrada", "pista", "road" },     1.00f, -0.10f, 0, 1.0f),
            S("Concreto",       new[] { "concreto", "laje", "calcada", "calçada", "concrete" },        1.00f, -0.10f, 0, 1.0f),
            S("FaixaPintada",   new[] { "faixa", "pintura", "zebra" },                                 0.90f, -0.10f, 0, 1.0f),
            S("Sonorizador",    new[] { "sonorizador", "rumble" },                                     0.92f, -0.12f, 0, 1.0f),
            S("Paralelepipedo", new[] { "paralelepipedo", "paralelepípedo", "cobble", "pedra_rua" },   1.00f, -0.13f, 2, 1.0f),
            S("Pedra",          new[] { "pedra", "rocha", "rock" },                                    1.00f, -0.15f, 2, 1.0f),
            S("PedraMusgo",     new[] { "musgo", "moss" },                                             0.80f, -0.20f, 2, 1.0f),
            S("Ceramica",       new[] { "ceramica", "cerâmica", "marmore", "mármore", "piso", "azulejo" }, 0.90f, -0.10f, 2, 1.0f),
            S("Telha",          new[] { "telha", "telhado", "roof" },                                  0.90f, -0.15f, 2, 1.0f),
            S("Cascalho",       new[] { "cascalho", "brita", "gravel" },                               0.75f,  0.00f, 3, 0.7f),
            S("Buraco",         new[] { "buraco", "pothole" },                                         0.90f, -0.10f, 3, 0.7f),
            S("Terra",          new[] { "terra", "chao_morro", "dirt", "morro" },                      0.80f,  0.00f, 1, 0.7f),
            S("Areia",          new[] { "areia", "sand", "praia" },                                    0.75f, +0.25f, 0, 0.7f),   // areia molhada firma
            S("Lama",           new[] { "lama", "barro", "mud" },                                      0.70f,  0.00f, 1, 0.7f),
            S("Grama",          new[] { "grama", "gramado", "grass", "campo" },                        0.70f, -0.15f, 1, 0.7f),
            S("Madeira",        new[] { "madeira", "tabua", "tábua", "wood", "deck" },                 0.80f, -0.15f, 0, 0.7f),
            S("Metal",          new[] { "metal", "chapa", "bueiro", "grade", "ferro" },                1.00f, -0.15f, 0, 0.7f),
            S("Trilho",         new[] { "trilho", "rail" },                                            1.00f,  0.00f, 0, 0.7f),
            S("Agua",           new[] { "agua", "água", "poca", "poça", "water" },                     0.90f, -0.10f, 2, 0.5f),
        };

        static MaterialSuperficie S(string n, string[] c, float g, float w, int a, float r)
            => new MaterialSuperficie { nome = n, chaves = c, aderencia = g, aderenciaChuva = w, aspereza = a, atritoCorpo = r };

        // ------------------------------------------------------------------ acesso global
        static SuperficiesVeiculo ativa; static bool procurou;
        static MaterialSuperficie[] padrao;
        static readonly Dictionary<int, int> porColisor = new Dictionary<int, int>();   // id do colisor → índice (cache)

        /// <summary>Tabela em uso: Resources/GTA4/SuperficiesVeiculo.asset, ou os números padrão do GTA IV.</summary>
        public static MaterialSuperficie[] Tabela
        {
            get
            {
                if (!procurou) { ativa = Resources.Load<SuperficiesVeiculo>("GTA4/SuperficiesVeiculo"); procurou = true; }
                if (ativa != null && ativa.tabela != null && ativa.tabela.Length > 0) return ativa.tabela;
                return padrao ??= Padrao();
            }
        }

        /// <summary>Superfície do colisor (PhysicsMaterial → tag → nome do objeto → material do renderer). Sem pista: asfalto.</summary>
        public static MaterialSuperficie De(Collider c)
        {
            var t = Tabela;
            if (c == null) return t[0];
            int id = c.GetInstanceID();
            if (porColisor.TryGetValue(id, out int i) && i < t.Length) return t[i];
            i = Procurar(t, c.sharedMaterial != null ? c.sharedMaterial.name : null);
            if (i < 0 && !c.CompareTag("Untagged")) i = Procurar(t, c.tag);
            if (i < 0) i = Procurar(t, c.gameObject.name);
            if (i < 0) { var mat = PipaVerse.Mundo.ColisorSetor.NomeMaterial(c); if (mat != null) i = Procurar(t, mat); }   // 06/11 (SS): também do colisor separado do visual
            if (i < 0) i = 0;
            porColisor[id] = i;
            return t[i];
        }

        /// <summary>Superfície embaixo de um ponto (raio de 2 m para baixo).</summary>
        public static MaterialSuperficie Em(Vector3 p, int mascara = ~0)
        {
            return Physics.Raycast(p + Vector3.up * 0.5f, Vector3.down, out var h, 2.5f, mascara, QueryTriggerInteraction.Ignore) ? De(h.collider) : Tabela[0];
        }

        static int Procurar(MaterialSuperficie[] t, string texto)
        {
            if (string.IsNullOrEmpty(texto)) return -1;
            texto = texto.ToLowerInvariant();
            // a chave mais longa vence ("pedra_rua" antes de "pedra"; "musgo" antes de "pedra")
            int melhor = -1, tam = 0;
            for (int i = 0; i < t.Length; i++)
                if (t[i].chaves != null)
                    foreach (var k in t[i].chaves) if (!string.IsNullOrEmpty(k) && k.Length > tam && texto.Contains(k)) { melhor = i; tam = k.Length; }
            return melhor;
        }

        public static void LimparCache() => porColisor.Clear();
    }

    /// <summary>
    /// VEI-09: umidade do mundo (0 seco … 1 chuva forte). O jogo ainda não tem chuva: quem fizer o clima escreve aqui
    /// (ex.: CicloDiaNoite). Seca sozinha em <see cref="tempoSecar"/> s depois que a chuva para.
    /// </summary>
    public static class ClimaVeiculos
    {
        public static float Chuva;           // 0..1, intensidade atual
        static float umidade; static int quadro = -1;
        public const float tempoSecar = 300f;

        /// <summary>Umidade do chão (sobe junto com a chuva, cai devagar).</summary>
        public static float Umidade
        {
            get
            {
                if (Time.frameCount == quadro) return umidade;
                quadro = Time.frameCount;
                float dt = Time.deltaTime;
                umidade = Chuva >= umidade ? Mathf.MoveTowards(umidade, Chuva, dt / 20f) : Mathf.MoveTowards(umidade, Chuva, dt / tempoSecar);
                return umidade;
            }
        }
    }
}
