using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// 17/10/2026: pipa (ou tira de rabiola) de cenário com a pipa REALISTA aprovada (<see cref="PipaRealista"/>), no lugar das
    /// pipas lisas dos modelos (Hall da Fama, oficina do Digo, quarto do Prólogo, casa G129). Fica na cena só com cor e
    /// tamanho; a malha e os materiais (que nascem em tempo de jogo) são montados no Awake.
    /// Pipa: bico em +Y, frente (lado do cabresto) em +Z; o objeto fica no centro do losango.
    /// Tira: atravessada em X, ao longo da linha em Y (pendurada num varal: girar o objeto).
    /// 11/11/2026 (1D): a quadrada de 3 varetas é mais alta (ponta da vareta) e retangular (a vela ocupa a largura toda até a
    /// travessa de baixo) e toda pipa de cenário ganhou rabiola: para nada entrar em nada, (1) a rabiola parada desce só até o que
    /// está embaixo (pipa do mesmo grupo, colisor, ou o limite medido na malha do cenário em Resources/PipaRealista/cenario_ajustes)
    /// e (2) a mais baixa de duas vizinhas no mesmo plano cujas velas se cruzam vai um pouco para a frente.
    /// </summary>
    public class PipaDecorativa : MonoBehaviour
    {
        public enum Tipo { Pipa, Tira }
        public Tipo tipo = Tipo.Pipa;
        public Color cima = Color.white, baixo = Color.white;
        /// <summary>Altura do losango (m) ou, na tira, comprimento de ponta a ponta.</summary>
        public float altura = 0.62f;
        public bool comRabiola;
        public Color[] coresRabiola;
        /// <summary>Encolhe a rabiola parada (1 = 2 m na pipa de 62 cm).</summary>
        public float escalaRabiola = 1f;
        /// <summary>18/10/2026: material da vela (papel, plástico liso ou tecido de guarda-chuva — as impermeáveis da loja).</summary>
        public MaterialPipa material = MaterialPipa.Papel;

        /// <summary>Rabiola da pipa de cenário que não tinha uma (11/11: "coloca rabiola em todas"): 0,3 = 60 cm na pipa de 62 cm.</summary>
        const float ESCALA_RABIOLA_CURTA = 0.3f;
        /// <summary>Folga (m) entre a ponta da rabiola e o que está embaixo (outra pipa do painel, prateleira, chão).</summary>
        const float FOLGA_RABIOLA = 0.02f;
        /// <summary>Rabiola mais curta que isto (m) não aparece: não cabe (a de cima entraria na de baixo).</summary>
        const float RABIOLA_MINIMA = 0.06f;
        /// <summary>Em alturas, a partir do centro do objeto: topo da pipa (ponta da vareta da quadrada), meia largura da vela,
        /// borda de cima da vela e ponta de baixo (medidos no Pipa_quadrada_fina_LOD0).</summary>
        const float TOPO = 0.63f, MEIA_LARGURA = 0.42f, VELA_CIMA = 0.43f, PONTA_BAIXO = 0.5f;
        /// <summary>Quanto (m) a mais baixa de duas vizinhas que se cruzariam vai para a frente; e até que distância (m) entre os
        /// planos das duas velas elas contam como "no mesmo plano".</summary>
        const float FRENTE = 0.02f, MESMO_PLANO = 0.015f;

        /// <summary>Quanto (m) esta pipa foi para a frente (no Montar).</summary>
        float frente;

        void Awake() => Montar();

        /// <summary>
        /// Monta a pipa (ou a tira) como filha deste objeto e devolve o Corpo. Público só para a prova em modo de edição
        /// (tools/ue/rs/p3v_fotos_1d.cs), que monta as pipas de cenário numa cena de prévia sem entrar em Play.
        /// </summary>
        public GameObject Montar()
        {
            if (tipo == Tipo.Tira)
            {
                // 26/11/2026 (T05, Eduardo: "todas as rabiolas do jogo"): a tira de rabiola do varal vira um pedaço da rabiola de FITAS
                // na cor dela: o fio atravessado no varal (eixo Y do objeto, o mesmo da tira antiga) e as fitas caindo na gravidade
                var rf = RabiolaFitas.Criar(transform, cima, Mathf.Max(0.3f, altura));
                if (rf != null)
                {
                    var s0 = transform.lossyScale; float sy = Mathf.Max(1e-4f, Mathf.Abs(s0.y));
                    float meia = altura * 0.5f / sy;
                    rf.Fixar(new[] { new Vector3(0f, meia, 0f), new Vector3(0f, 0f, 0f), new Vector3(0f, -meia, 0f) });
                    return rf.gameObject;
                }
                var t = new GameObject("tira", typeof(MeshFilter), typeof(MeshRenderer));
                t.transform.SetParent(transform, false);
                t.transform.localScale = Vector3.one * (altura / 0.27f);   // a malha do laço tem 27 cm
                t.GetComponent<MeshFilter>().sharedMesh = Rabiola.MalhaLaco();
                t.GetComponent<MeshRenderer>().sharedMaterial = Rabiola.MaterialLaco(cima);
                return t;
            }
            // 11/11/2026 (Eduardo: "coloca rabiola em todas"): toda pipa de cenário tem rabiola; a que não tinha ganha uma curta.
            float esc = comRabiola ? escalaRabiola : ESCALA_RABIOLA_CURTA;
            var aj = Ajuste(name);
            frente = VelaCruzaVizinha() ? FRENTE : 0f;
            var g = PipaRealista.Construir(cima, baixo, true, coresRabiola, esc, material: material);
            g.transform.SetParent(transform, false);
            // o Corpo tem 1 m (ponta de baixo −0,45, bico +0,55): centro do losango em +0,05
            g.transform.localScale = Vector3.one * altura;
            var s = transform.lossyScale;
            g.transform.localPosition = new Vector3(0f, -0.05f * altura, frente / Mathf.Max(1e-4f, s.z));
            foreach (var x in g.GetComponentsInChildren<Transform>(true)) x.gameObject.layer = gameObject.layer;
            AjustarRabiola(g, aj != null && aj.rabiolaMax >= 0f ? aj.rabiolaMax : float.MaxValue);
            return g;
        }

        /// <summary>Ponta de baixo da pipa (onde a rabiola é amarrada), no mundo.</summary>
        Vector3 PontaDeBaixo => transform.TransformPoint(new Vector3(0f, -PONTA_BAIXO * altura, 0f));

        /// <summary>Peças da rabiola parada do Corpo (tiras e a linha que desce), nos 3 LODs.</summary>
        static List<MeshRenderer> PecasRabiola(GameObject g)
        {
            var l = new List<MeshRenderer>();
            foreach (var mf in g.GetComponentsInChildren<MeshFilter>(true))
                if (mf.sharedMesh != null && (mf.name == "Rabiola" || mf.name == "Linha" && mf.sharedMesh.bounds.min.y < -0.5f))
                {
                    var r = mf.GetComponent<MeshRenderer>();
                    if (r != null) l.Add(r);
                }
            return l;
        }

        /// <summary>
        /// Encurta a rabiola parada até o espaço livre embaixo (e até <paramref name="maximo"/>, medido na malha do cenário); se nem a
        /// mínima cabe, tira a rabiola. A rabiola cresce a partir da ponta de baixo (a escala das peças é em volta dela), então
        /// encurtar = escala proporcional.
        /// </summary>
        void AjustarRabiola(GameObject g, float maximo)
        {
            var pecas = PecasRabiola(g);
            if (pecas.Count == 0) return;
            // 26/11/2026 (T05): a rabiola de fitas é redesenhada no lugar e na escala atuais antes de medir (ela cai na gravidade)
            foreach (var r in pecas) { var rf = r.GetComponent<RabiolaFitas>(); if (rf != null) rf.Atualizar(); }
            float y0 = PontaDeBaixo.y, min = y0;
            foreach (var r in pecas) min = Mathf.Min(min, r.bounds.min.y);
            float compr = y0 - min, livre = Mathf.Min(maximo, EspacoLivreEmbaixo(compr + FOLGA_RABIOLA));
            if (compr <= livre || compr < 1e-4f) return;
            var lg = g.GetComponent<LODGroup>();
            if (livre >= RABIOLA_MINIMA)
            {
                float f = livre / compr;
                foreach (var r in pecas) r.transform.localScale *= f;
            }
            else
            {
                // não cabe: some a rabiola (os materiais das tiras são novos, desta pipa: vão junto)
                var fora = new HashSet<Renderer>(pecas);
                var mats = new HashSet<Material>();
                foreach (var r in pecas) if (r.name == "Rabiola" && r.sharedMaterial != null && r.GetComponent<RabiolaFitas>() == null) mats.Add(r.sharedMaterial);   // 26/11 (T05): o material das fitas é de todas (não apaga)
                if (lg != null)
                {
                    var lods = lg.GetLODs();
                    for (int k = 0; k < lods.Length; k++)
                        lods[k].renderers = System.Array.FindAll(lods[k].renderers, r => r != null && !fora.Contains(r));
                    lg.SetLODs(lods);
                }
                foreach (var r in pecas) Apagar(r.gameObject);
                foreach (var m in mats) Apagar(m);
            }
            if (lg != null) lg.RecalculateBounds();
        }

        /// <summary>Pipas de cenário irmãs (mesmo pai): o painel, o expositor, a parede do Hall.</summary>
        IEnumerable<PipaDecorativa> Vizinhas()
        {
            if (transform.parent == null) yield break;
            foreach (var d in transform.parent.GetComponentsInChildren<PipaDecorativa>(true))
                if (d != this && d.tipo == Tipo.Pipa) yield return d;
        }

        /// <summary>
        /// Espaço livre (m) embaixo da ponta, até <paramref name="ate"/>: outra pipa de cenário do mesmo grupo logo abaixo (painel da loja)
        /// e colisores (prateleira, chão), já descontada a folga.
        /// </summary>
        float EspacoLivreEmbaixo(float ate)
        {
            var p = PontaDeBaixo;
            float livre = ate;
            foreach (var d in Vizinhas())
            {
                var c = d.transform.position;
                float topo = c.y + TOPO * d.altura * d.transform.lossyScale.y;
                var dh = new Vector2(c.x - p.x, c.z - p.z);
                if (topo > p.y || dh.magnitude > MEIA_LARGURA * d.altura + 0.03f) continue;
                livre = Mathf.Min(livre, p.y - topo - FOLGA_RABIOLA);
            }
            var fis = gameObject.scene.IsValid() ? gameObject.scene.GetPhysicsScene() : Physics.defaultPhysicsScene;
            if (fis.Raycast(p + Vector3.up * 0.01f, Vector3.down, out var hit, ate + 0.01f, ~0, QueryTriggerInteraction.Ignore))
                livre = Mathf.Min(livre, hit.distance - 0.01f - FOLGA_RABIOLA);
            return livre;
        }

        /// <summary>
        /// A vela desta pipa cruza a de uma vizinha no mesmo plano (a quadrada é retangular: no expositor as bordas de lado se
        /// cruzavam) e esta é a mais baixa (empate: a que vem depois na hierarquia)? Então esta vai para a frente.
        /// </summary>
        bool VelaCruzaVizinha()
        {
            var t = transform;
            foreach (var d in Vizinhas())
            {
                var l = t.InverseTransformPoint(d.transform.position);   // no espaço desta pipa (sem escala no cenário)
                if (Mathf.Abs(l.z) > MESMO_PLANO) continue;
                if (Mathf.Abs(l.x) >= MEIA_LARGURA * (altura + d.altura)) continue;
                // faixas verticais das velas: de −PONTA_BAIXO até +VELA_CIMA (em alturas de cada uma)
                float b1 = -PONTA_BAIXO * altura, c1 = VELA_CIMA * altura, b2 = l.y - PONTA_BAIXO * d.altura, c2 = l.y + VELA_CIMA * d.altura;
                if (c2 <= b1 || c1 <= b2) continue;
                bool souMaisBaixa = l.y > 0.001f || Mathf.Abs(l.y) <= 0.001f && d.transform.GetSiblingIndex() < t.GetSiblingIndex();
                if (souMaisBaixa) return true;
            }
            return false;
        }

        // ------------------------------------------------------------ tabela medida na malha do cenário
        [System.Serializable] public class AjusteCenario { public string nome; public float rabiolaMax = -1f; }
        [System.Serializable] class TabelaAjustes { public AjusteCenario[] itens; }
        static Dictionary<string, AjusteCenario> ajustes;

        /// <summary>
        /// Ajuste medido para a pipa de cenário com este nome (Resources/PipaRealista/cenario_ajustes.json, gerado por
        /// tools/ue/rs/p3v_fotos_1d.cs contra as malhas de render do entorno, que os colisores do jogo não cobrem: carretéis do
        /// expositor na vitrine). Nulo se não tem.
        /// </summary>
        public static AjusteCenario Ajuste(string nome)
        {
            if (ajustes == null)
            {
                ajustes = new Dictionary<string, AjusteCenario>();
                var ta = Resources.Load<TextAsset>("PipaRealista/cenario_ajustes");
                if (ta != null)
                {
                    var tab = JsonUtility.FromJson<TabelaAjustes>(ta.text);
                    if (tab != null && tab.itens != null) foreach (var a in tab.itens) if (a != null && !string.IsNullOrEmpty(a.nome)) ajustes[a.nome] = a;
                }
            }
            return ajustes.TryGetValue(nome, out var x) ? x : null;
        }

        /// <summary>Esquece a tabela lida (a prova em modo de edição relê depois de gravar uma nova).</summary>
        public static void RecarregarAjustes() => ajustes = null;

        static void Apagar(Object o)
        {
            if (Application.isPlaying) Destroy(o); else DestroyImmediate(o);
        }
    }
}
