using System;
using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.AvatarProprio
{
    /// <summary>Tipo de peça do catálogo próprio de avatares (equivalente aos tipos do Genies).</summary>
    public enum TipoPeca { Base, Olhos, Cabelo, Barba, Sobrancelha, Cilios, Roupa }

    /// <summary>
    /// 31/10/2026 (Eduardo: "uma aba masculino e feminino para separar as roupas" na loja e no guarda-roupa): para quem a peça
    /// foi feita. Unissex (padrão) aparece nas duas abas. A aba só separa: uma peça feminina vestida num corpo masculino usa a
    /// versão masculina da malha (<see cref="PecaAvatar.partesMasculino"/>), então nada é bloqueado.
    /// </summary>
    public enum PublicoPeca { Unissex, Masculino, Feminino }

    /// <summary>Regras das abas Masculino/Feminino (31/10/2026).</summary>
    public static class Publico
    {
        /// <summary>A peça aparece na aba (masculina = true, feminina = false)? Unissex aparece nas duas.</summary>
        public static bool NaAba(PublicoPeca p, bool abaMasculina) =>
            p == PublicoPeca.Unissex || p == (abaMasculina ? PublicoPeca.Masculino : PublicoPeca.Feminino);
    }

    /// <summary>
    /// Uma peça do catálogo próprio (13/10/2026, engenharia reversa do Genies): malha isolada presa ao esqueleto padrão
    /// pelos NOMES dos ossos, material com as texturas originais e a lista de triângulos do corpo base que ela esconde
    /// (o Genies apaga a pele debaixo da roupa). Tudo local: nada de SDK nem internet.
    /// </summary>
    public class PecaAvatar : ScriptableObject
    {
        /// <summary>Id igual ao das fichas Genies ("WardrobeGear/xxxx", "AvatarBase/xxxx"), para as fichas antigas continuarem valendo.</summary>
        public string id;
        public string nome;
        public TipoPeca tipo;
        /// <summary>Categoria da loja/criação (Shirt, Pants, Hair...).</summary>
        public string categoria;
        public Texture2D icone;
        public List<ParteMalha> partes = new List<ParteMalha>();
        /// <summary>Ossos que a peça traz e que o esqueleto padrão não tem (saia, capuz, mechas...).</summary>
        public List<OssoExtra> ossosExtras = new List<OssoExtra>();
        /// <summary>Triângulos do corpo base escondidos por esta peça: parte * 1.000.000 + índice do triângulo.</summary>
        public int[] escondeBase = Array.Empty<int>();
        /// <summary>
        /// A mesma peça reajustada pelo Genies ao corpo masculino (13/10/2026: a camisa muda ~0,2 cm em média). Vazio = usa
        /// <see cref="partes"/>.
        /// </summary>
        public List<ParteMalha> partesMasculino = new List<ParteMalha>();
        public int[] escondeBaseMasculino = Array.Empty<int>();
        /// <summary>
        /// Chapéus: o que o Genies faz com o cabelo por baixo (ResolveHairHatConflicts): 0 = nada, 1 = achata o cabelo
        /// (blendshape "hair_geo_blendShape" das malhas de cabelo), 2 = troca o cabelo pelo buzz.
        /// </summary>
        public int modoCabeloChapeu;
        /// <summary>31/10/2026: aba Masculino/Feminino da loja e do guarda-roupa (igual ao da entrada do catálogo).</summary>
        public PublicoPeca publico;
    }

    /// <summary>Um pedaço de malha com um material (no Genies, cada material vira uma parte da malha única).</summary>
    [Serializable]
    public class ParteMalha
    {
        public Mesh malha;
        public Material material;
        /// <summary>Nome do osso de cada índice de osso da malha.</summary>
        public string[] ossos;
        /// <summary>Osso raiz do SkinnedMeshRenderer.</summary>
        public string ossoRaiz;
        /// <summary>Papel da parte no corpo base (pele, olhos, boca...), para o montador saber o que tingir.</summary>
        public string papel;
    }

    /// <summary>Osso que não existe no esqueleto padrão: criado pelo montador sob o pai, na pose de repouso.</summary>
    [Serializable]
    public class OssoExtra
    {
        public string nome;
        public string pai;
        public Vector3 posicao;
        public Quaternion rotacao;
        public Vector3 escala = Vector3.one;
    }
}
