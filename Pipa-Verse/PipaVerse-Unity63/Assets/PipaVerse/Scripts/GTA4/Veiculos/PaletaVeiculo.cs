using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.GTA4
{
    /// <summary>VEI-14: uma combinação do carcols.dat (cor 1 = pintura, cor 2 = detalhe, cor 3 = brilho/metálico).</summary>
    [System.Serializable]
    public struct CombinacaoCor
    {
        public Color pintura;
        public Color detalhe;
        [Tooltip("Cor 3 do carcols: brilho. 0 = sólida/fosca, 1 = metálica/perolizada")] [Range(0, 1)] public float metalico;
    }

    /// <summary>
    /// VEI-14: paleta realista por modelo (em vez de RGB aleatório). 06/11/2026 (agente LL, CPU do render): antes ia por
    /// MaterialPropertyBlock, e renderizador com bloco de propriedade fica FORA do GPU Resident Drawer (cada lataria era cullada e
    /// enviada pela thread principal). Agora a mesma cor/liso/metal vai num material próprio, guardado num cache por
    /// (material original, cor, liso, metal) — carros com a mesma combinação dividem o material; o visual é o mesmo. Carro velho = paleta apagada + sujeira alta (VEI-13). Pintura vai nos renderers/slots cujo
    /// material tem "pintura"/"lataria"/"carroceria"/"paint"/"body" no nome; sem nenhum, no primeiro renderer.
    /// </summary>
    public static class PaletaVeiculo
    {
        static Color C(int r, int g, int b) => new Color(r / 255f, g / 255f, b / 255f);
        static CombinacaoCor K(Color p, float met, Color? d = null) => new CombinacaoCor { pintura = p, detalhe = d ?? p, metalico = met };

        // cores brasileiras comuns (prata, branco, preto, vermelho, chumbo, azul-marinho) e as dos anos 70/80
        static readonly Color Prata = C(156, 161, 163), Branco = C(232, 232, 228), Preto = C(10, 10, 10), Vermelho = C(150, 20, 18),
            Chumbo = C(70, 74, 78), AzulMarinho = C(24, 36, 70), Bege = C(205, 190, 150), Marrom = C(95, 62, 40), VerdeMusgo = C(70, 85, 50),
            AmareloOcre = C(200, 160, 50), AzulClaro = C(120, 160, 200), BrancoGelo = C(220, 222, 215), Laranja = C(200, 90, 30);

        public static readonly Dictionary<string, CombinacaoCor[]> PorModelo = new Dictionary<string, CombinacaoCor[]>(System.StringComparer.OrdinalIgnoreCase)
        {
            ["Chevette"] = new[] { K(Bege, 0f), K(Marrom, 0f), K(VerdeMusgo, 0f), K(Vermelho, 0f), K(Branco, 0f), K(AzulMarinho, 0f), K(Prata, 0.6f), K(AmareloOcre, 0f), K(Preto, 0f), K(AzulClaro, 0f) },
            ["Fusca"]    = new[] { K(Bege, 0f), K(AzulClaro, 0f), K(Vermelho, 0f), K(VerdeMusgo, 0f), K(Branco, 0f), K(AmareloOcre, 0f), K(Marrom, 0f), K(Preto, 0f), K(Laranja, 0f) },
            ["Kia"]      = new[] { K(Prata, 0.7f), K(Branco, 0f), K(Preto, 0.5f), K(Chumbo, 0.7f), K(Vermelho, 0.4f), K(AzulMarinho, 0.6f), K(BrancoGelo, 0.8f), K(Prata, 0.9f) },
            ["Kombi"]    = new[] { K(Branco, 0f), K(Branco, 0f, AzulClaro), K(BrancoGelo, 0f), K(Bege, 0f), K(AzulClaro, 0f, Branco) },
            ["Moto"]     = new[] { K(Vermelho, 0.3f), K(Preto, 0.3f), K(Branco, 0f), K(Prata, 0.6f), K(AzulMarinho, 0.4f) },
            // Onibus: fora da paleta de propósito — como o ônibus 53,8,53 do IV, mantém a pintura fixa da empresa (a do modelo)
        };

        /// <summary>Paleta "apagada" (carro velho): mistura com cinza e tira o brilho.</summary>
        public static CombinacaoCor Apagar(CombinacaoCor c, float quanto)
        {
            var cinza = new Color(0.45f, 0.43f, 0.40f);
            c.pintura = Color.Lerp(c.pintura, cinza, quanto * 0.35f); c.detalhe = Color.Lerp(c.detalhe, cinza, quanto * 0.35f);
            c.metalico *= 1f - quanto; return c;
        }

        static readonly int idBase = Shader.PropertyToID("_BaseColor"), idColor = Shader.PropertyToID("_Color"), idGltf = Shader.PropertyToID("baseColorFactor"),
            idSmooth = Shader.PropertyToID("_Smoothness"), idMetal = Shader.PropertyToID("_Metallic"), idGltfRough = Shader.PropertyToID("roughnessFactor"), idGltfMetal = Shader.PropertyToID("metallicFactor");
        // cache (material original, cor, liso, metal) -> material pintado; vive o jogo todo (poucas centenas no máximo)
        static readonly Dictionary<(int, Color, float, float), Material> pintados = new Dictionary<(int, Color, float, float), Material>();
        static readonly HashSet<Material> nossos = new HashSet<Material>();
        static readonly HashSet<string> avisados = new HashSet<string>();

        /// <summary>Sorteia e aplica a cor do modelo. sujeira 0..1 (VEI-13) escurece e tira o brilho. Devolve a combinação usada.</summary>
        public static CombinacaoCor Aplicar(GameObject carro, string modelo, System.Random rnd, float sujeira)
        {
            if (!PorModelo.TryGetValue(modelo, out var lista) || lista.Length == 0) return default;   // modelo sem paleta: cor do modelo
            var c = lista[rnd.Next(lista.Length)];
            if (sujeira > 0.5f) c = Apagar(c, (sujeira - 0.5f) * 2f);
            Aplicar(carro, c, sujeira);
            return c;
        }

        public static void Aplicar(GameObject carro, CombinacaoCor c, float sujeira)
        {
            var pintura = Color.Lerp(c.pintura, c.pintura * 0.75f, sujeira);
            float liso = Mathf.Lerp(0.35f, 0.85f, c.metalico) * (1f - 0.6f * sujeira);
            bool achou = false;
            foreach (var r in carro.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i]; if (m == null) continue;
                    var n = m.name.ToLowerInvariant();
                    bool pint = n.Contains("pintura") || n.Contains("lataria") || n.Contains("carroceria") || n.Contains("paint") || n.Contains("body");
                    bool det = n.Contains("detalhe") || n.Contains("faixa") || n.Contains("stripe") || n.Contains("teto");
                    if (!pint && !det) continue;
                    achou = true;
                    Pintar(r, i, det ? c.detalhe : pintura, liso, c.metalico);
                }
            }
            // sem material de pintura identificável não pinta nada (não estraga o visual aprovado do modelo); avisa uma vez por modelo
            if (!achou && avisados.Add(carro.name.Split('_').Length > 1 ? carro.name.Split('_')[1] : carro.name))
                Debug.Log($"[PaletaVeiculo] {carro.name}: nenhum material com 'pintura/lataria/carroceria/paint/body' no nome — sem cor sorteada");
        }

        static void Pintar(Renderer r, int slot, Color cor, float liso, float metal)
        {
            var mats = r.sharedMaterials;
            var orig = mats[slot];
            if (orig == null) return;
            if (nossos.Contains(orig) && origem.TryGetValue(orig, out var o0)) orig = o0;   // repintado (troca de paleta): parte do original
            var chave = (orig.GetInstanceID(), cor, liso, metal);
            if (!pintados.TryGetValue(chave, out var m))
            {
                m = new Material(orig) { name = orig.name };   // mesmo nome: SuperficiesVeiculo e Aplicar procuram pelo nome
                m.SetColor(idBase, cor); m.SetColor(idColor, cor); m.SetColor(idGltf, cor);
                m.SetFloat(idSmooth, liso); m.SetFloat(idMetal, metal * 0.6f);
                m.SetFloat(idGltfRough, 1f - liso); m.SetFloat(idGltfMetal, metal * 0.6f);
                pintados[chave] = m; nossos.Add(m); origem[m] = orig;
            }
            if (mats[slot] == m) return;
            mats[slot] = m;
            r.sharedMaterials = mats;
        }
        static readonly Dictionary<Material, Material> origem = new Dictionary<Material, Material>();
    }
}
