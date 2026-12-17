using System;
using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.AvatarProprio
{
    /// <summary>
    /// Catálogo próprio de avatares (13/10/2026): substitui o catálogo online do Genies. Fica em
    /// Resources/AvatarProprio/Catalogo e o jogo lê tudo do disco.
    /// </summary>
    [CreateAssetMenu(menuName = "PipaVerse/Catálogo de avatares")]
    public class CatalogoAvatar : ScriptableObject
    {
        /// <summary>Esqueleto padrão (só Transforms + Animator humanoide), igual ao do Genies.</summary>
        public GameObject esqueleto;
        /// <summary>Índice das peças. A peça em si (malha, material, texturas) só é carregada quando alguém a veste.</summary>
        public List<EntradaCatalogo> entradas = new List<EntradaCatalogo>();
        /// <summary>Tipos de corpo (masculino/feminino/andrógino x magro/médio/pesado): escala dos ossos "*Bind".</summary>
        public List<PresetCorpo> corpos = new List<PresetCorpo>();
        /// <summary>Traços do rosto e do corpo (nariz, olhos, altura...): deslocamento dos ossos por atributo, de -1 a 1.</summary>
        public List<AtributoCorpo> atributos = new List<AtributoCorpo>();
        public List<PaletaCores> paletas = new List<PaletaCores>();
        /// <summary>
        /// 03/11/2026: regra do cabelo debaixo do chapéu para TODAS as peças das categorias dela (ver <see cref="CabeloSobChapeu"/>).
        /// Ajustável no Inspector do Catalogo.asset; sem valor gravado no asset vale o padrão da classe.
        /// </summary>
        public RegraCabeloChapeu cabeloChapeu = new RegraCabeloChapeu();

        Dictionary<string, EntradaCatalogo> porId;
        int contagemIndice = -1;
        readonly Dictionary<string, PecaAvatar> carregadas = new Dictionary<string, PecaAvatar>();

        /// <summary>Entrada pelo id das fichas ("WardrobeGear/xxxx"); aceita também o id sem o prefixo.</summary>
        public EntradaCatalogo Entrada(string id)
        {
            if (porId == null || contagemIndice != entradas.Count)   // refaz se a lista mudou (extração com o jogo aberto)
            {
                contagemIndice = entradas.Count;
                porId = new Dictionary<string, EntradaCatalogo>();
                foreach (var e in entradas)
                {
                    if (e == null || string.IsNullOrEmpty(e.id)) continue;
                    porId[e.id] = e;
                    var barra = e.id.IndexOf('/');
                    if (barra > 0) porId[e.id.Substring(barra + 1)] = e;
                }
            }
            return id != null && porId.TryGetValue(id, out var r) ? r : null;
        }

        /// <summary>Carrega a peça do disco (Resources/AvatarProprio/Pecas). Null se não existir no catálogo.</summary>
        public PecaAvatar Peca(string id)
        {
            var e = Entrada(id);
            if (e == null) return null;
            if (!carregadas.TryGetValue(e.id, out var p) || p == null)
                carregadas[e.id] = p = Resources.Load<PecaAvatar>(e.caminho);
            return p;
        }

        /// <summary>Entradas de um tipo/categoria (lista da criação de personagem e da loja).</summary>
        public IEnumerable<EntradaCatalogo> Lista(TipoPeca tipo, string categoria = null)
        {
            foreach (var e in entradas)
                if (e.tipo == tipo && (categoria == null || e.categoria == categoria) && e.noCatalogo) yield return e;
        }

        /// <summary>Paleta de um tipo (Skin, Hair, FacialHair, EyeBrows, EyeLash, Eyes); null se não houver.</summary>
        public PaletaCores Paleta(string tipo) => paletas.Find(p => p.tipo == tipo);

        static CatalogoAvatar instancia, baixo;
        /// <summary>Catálogo carregado de Resources (qualidade alta: o jogador).</summary>
        public static CatalogoAvatar Instancia => instancia != null ? instancia : instancia = Resources.Load<CatalogoAvatar>("AvatarProprio/Catalogo");
        /// <summary>
        /// Qualidade BAIXA (malha leve, texturas menores) das peças das fichas — o que moradores e motoristas usavam no Genies
        /// (AvatarLods.Low, memória de vídeo com ~118 avatares). Null se não existir.
        /// </summary>
        public static CatalogoAvatar Baixo => baixo != null ? baixo : baixo = Resources.Load<CatalogoAvatar>("AvatarProprio/Baixo/Catalogo");

        /// <summary>
        /// 04/11/2026 (agente F, memória): ao sair da cidade os dois catálogos soltam as peças lidas (malhas e texturas de todos os
        /// avatares que apareceram) e deixam de ser segurados aqui — o catálogo referencia direto os ícones de todas as entradas, e
        /// o estático prendia tudo isso no menu leve. Na próxima carga voltam pelo Resources.Load (como na 1ª vez).
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Registrar() => PipaVerse.CargaCidade.AoSair("CatalogoAvatar", Soltar);

        /// <summary>Solta as peças carregadas e as referências estáticas aos catálogos.</summary>
        public static void Soltar()
        {
            if (instancia != null) { instancia.carregadas.Clear(); instancia.porId = null; }
            if (baixo != null) { baixo.carregadas.Clear(); baixo.porId = null; }
            instancia = baixo = null;
        }

        /// <summary>Peças lidas e guardadas nos dois catálogos (diagnóstico).</summary>
        public static int PecasGuardadas => (instancia != null ? instancia.carregadas.Count : 0) + (baixo != null ? baixo.carregadas.Count : 0);
    }

    /// <summary>Linha do índice do catálogo.</summary>
    [Serializable]
    public class EntradaCatalogo
    {
        public string id;
        public string nome;
        public TipoPeca tipo;
        public string categoria;
        /// <summary>Caminho em Resources (sem extensão).</summary>
        public string caminho;
        public Texture2D icone;
        /// <summary>Aparece nas listas da criação/loja (peças que só os NPCs usam ficam fora).</summary>
        public bool noCatalogo = true;
        /// <summary>
        /// 30/10/2026: preço na Reelo Wear em Reelo Coins (0 = não é vendida na loja). Coleção Quebrada/Jotaz: o Eduardo escolheu
        /// peça por peça o que vai para a loja, para o guarda-roupa (criação de personagem, <see cref="noCatalogo"/>) ou para os dois.
        /// </summary>
        public int precoLoja;
        /// <summary>
        /// 31/10/2026: aba Masculino/Feminino da Reelo Wear e do guarda-roupa (Unissex aparece nas duas). Roupas das meninas =
        /// Feminino, Quebrada/Jotaz dos meninos = Masculino, peças antigas classificadas por categoria e nome
        /// (tools/roupas/unity/publico_antigas.json).
        /// </summary>
        public PublicoPeca publico;
    }

    /// <summary>Escala/deslocamento de um osso num tipo de corpo ou atributo.</summary>
    [Serializable]
    public struct AjusteOsso
    {
        public string osso;
        public Vector3 posicao;   // deslocamento local somado
        public Vector3 escala;    // escala local final (preset) ou delta por unidade (atributo)
    }

    [Serializable]
    public class PresetCorpo
    {
        public string genero;     // Male, Female, Androgynous
        public string tamanho;    // Skinny, Medium, Heavy
        public string basePeca;   // id da forma base do corpo (masculino/feminino)
        public List<AjusteOsso> ossos = new List<AjusteOsso>();
    }

    [Serializable]
    public class AtributoCorpo
    {
        public string id;         // id interno do atributo (ex.: nariz largura)
        public string nome;
        public List<AjusteOsso> menos = new List<AjusteOsso>();  // valor -1
        public List<AjusteOsso> mais = new List<AjusteOsso>();   // valor +1
    }

    /// <summary>Paleta padrão de um tipo de cor (Skin, Hair, FacialHair, EyeBrows, EyeLash, Eyes), igual à do Genies.</summary>
    [Serializable]
    public class PaletaCores
    {
        public string tipo;
        public List<OpcaoCor> opcoes = new List<OpcaoCor>();
    }

    /// <summary>Uma opção da paleta: a cor da amostra e as chaves da ficha que ela muda (cabelo = base + R + G + B...).</summary>
    [Serializable]
    public class OpcaoCor
    {
        public Color amostra;
        public List<string> chaves = new List<string>();
        public List<Color> cores = new List<Color>();
    }
}
