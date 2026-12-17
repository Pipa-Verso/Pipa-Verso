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
            {
                carregadas[e.id] = p = Resources.Load<PecaAvatar>(e.caminho);
                if (p != null && devolvidas.Count > 0) Religar(p);
            }
            return p;
        }

        /// <summary>Texturas que <see cref="SoltarNaoUsadas"/> já devolveu ao disco (religadas ao material quando a peça é relida).</summary>
        static readonly HashSet<Texture> devolvidas = new HashSet<Texture>();
        static readonly List<int> idsReligar = new List<int>();

        /// <summary>
        /// 11/11/2026 (agente item 11, roupas pretas e cromadas no guarda-roupa): a textura devolvida com Resources.UnloadAsset NÃO
        /// volta sozinha para o desenho — o material da peça continuava apontando para ela e o URP/Lit desenhava sem ela (sem o mapa de
        /// metal/lisura = metal 1 e lisura 1: faixas azul-claro e preto refletindo o céu; sem a cor = preto). Medido no Play: calça
        /// Calca_C3 certa na 1ª abertura, cromada ao vestir de novo depois de fechar o guarda-roupa. Ao reler a peça: lê a textura
        /// pelo script (o Unity a recarrega do disco nesse acesso) e entrega de novo ao material.
        /// </summary>
        static void Religar(PecaAvatar p)
        {
            foreach (var lista in new[] { p.partes, p.partesMasculino })
                if (lista != null)
                    foreach (var pa in lista)
                    {
                        var m = pa?.material; if (m == null) continue;
                        m.GetTexturePropertyNameIDs(idsReligar);
                        foreach (var id in idsReligar)
                        {
                            var t = m.GetTexture(id);
                            // fica no conjunto: outra peça devolvida pode usar a mesma textura (cada material é religado ao ser relido)
                            if (t == null || !devolvidas.Contains(t)) continue;
                            _ = t.width;            // acesso pelo script: o Unity relê do disco
                            m.SetTexture(id, t);    // e o material volta a desenhar com ela
                        }
                    }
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

        /// <summary>
        /// 05/11/2026 (agente T, RAM dos avatares): solta as peças lidas que NINGUÉM está vestindo — as que a criação de personagem,
        /// o guarda-roupa, a barbearia e a vitrine da Reelo Wear experimentaram. Antes cada peça vista ficava em <see cref="carregadas"/>
        /// até sair da cidade (Reelo Wear: 3 texturas de 1024 por peça, ~4 MB; da criação no menu ela entrava na cidade junto).
        /// Fica: tudo o que algum <see cref="AvatarMontado"/> vivo veste (jogador, NPCs, prévias), as bases e o cabelo buzz. As
        /// texturas das que saem (e que nenhuma peça que fica usa) voltam ao disco com <see cref="Resources.UnloadAsset"/> — o objeto
        /// continua válido e o Unity relê do disco se alguém voltar a usá-lo (mesma peça vestida de novo). Malhas e ícones ficam.
        /// Chamado ao fechar a criação/guarda-roupa/barbearia e a loja. Devolve quantas texturas saíram.
        /// </summary>
        public static int SoltarNaoUsadas()
        {
            if (instancia == null && baixo == null) return 0;
            var relogio = System.Diagnostics.Stopwatch.StartNew();
            var cats = new[] { instancia, baixo };
            var ficam = new HashSet<PecaAvatar>();
            void Ficar(string id)
            {
                foreach (var c in cats)
                {
                    if (c == null) continue;
                    var e = c.Entrada(id);
                    if (e != null && c.carregadas.TryGetValue(e.id, out var p) && p != null) ficam.Add(p);
                }
            }
            Ficar(MontadorAvatar.IdMasculino); Ficar(MontadorAvatar.IdBaseFeminina); Ficar(AvatarMontado.IdCabeloBuzz);
            foreach (var am in UnityEngine.Object.FindObjectsByType<AvatarMontado>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                foreach (var id in am.pecas) Ficar(id);
                foreach (var p in am.pecaDe.Values) if (p != null) ficam.Add(p);   // a peça que a montagem usou de fato (buzz no chapéu etc.)
            }

            var texFicam = new HashSet<Texture>();
            var ids = new List<int>();
            void Texturas(PecaAvatar p, HashSet<Texture> em)
            {
                foreach (var lista in new[] { p.partes, p.partesMasculino })
                    if (lista != null)
                        foreach (var pa in lista)
                        {
                            var m = pa?.material; if (m == null) continue;
                            m.GetTexturePropertyNameIDs(ids);
                            foreach (var id in ids) { var t = m.GetTexture(id); if (t != null) em.Add(t); }
                        }
                if (p.icone != null) texFicam.Add(p.icone);   // ícone é UI do catálogo: nunca sai
            }
            foreach (var p in ficam) Texturas(p, texFicam);

            var sair = new HashSet<Texture>();
            int pecasSoltas = 0;
            foreach (var c in cats)
            {
                if (c == null) continue;
                var tirar = new List<string>();
                foreach (var kv in c.carregadas)
                {
                    if (kv.Value == null) { tirar.Add(kv.Key); continue; }
                    if (ficam.Contains(kv.Value)) continue;
                    Texturas(kv.Value, sair);
                    tirar.Add(kv.Key);
                }
                foreach (var k in tirar) c.carregadas.Remove(k);
                pecasSoltas += tirar.Count;
            }
            int n = 0; long bytes = 0;
            foreach (var t in sair)
            {
                if (texFicam.Contains(t)) continue;
                try
                {
                    long b = PipaVerse.MemoriaRelatorio.BytesTextura(t, out _);   // no Release o Profiler devolve 0: estimativa pelo formato
                    Resources.UnloadAsset(t);
                    devolvidas.Add(t);   // 11/11/2026: ao vestir de novo, Religar a devolve ao material
                    bytes += b; n++;
                }
                catch (Exception) { /* textura criada em tempo de execução: não é do disco, fica */ }
            }
            if (pecasSoltas > 0)
                Debug.Log($"[Memoria] catálogo do avatar: {pecasSoltas} peças não vestidas soltas, {n} texturas de volta ao disco ({bytes / 1048576.0:F1} MB), {ficam.Count} peças vestidas ficam, {relogio.ElapsedMilliseconds} ms");
            return n;
        }

        /// <summary>A peça foi lida pelo catálogo de qualidade baixa (diagnóstico do relatório de memória; as duas têm o mesmo nome).</summary>
        public static bool DoBaixo(PecaAvatar p) => p != null && baixo != null && baixo.carregadas.ContainsValue(p);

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
        public string miniaturaAndroid;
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
