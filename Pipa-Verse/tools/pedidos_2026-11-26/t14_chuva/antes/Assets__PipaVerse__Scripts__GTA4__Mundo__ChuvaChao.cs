using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

namespace PipaVerse.GTA4
{
    /// <summary>
    /// Chuva — ETAPA 3 (chão molhado). A umidade do chão sobe aos poucos com a chuva (ClimaHorario.Chuva) e seca devagar quando
    /// para (minutos reais). Molhado = cor um pouco mais escura e brilho mais alto (reflete poste, farol e céu).
    /// Sem trocar shader de nada e sem salvar nada na cena: no primeiro pingo, os renderers de rua, calçada, laje e telhado trocam
    /// o material por uma CÓPIA de execução (uma por material original) e é nessa cópia que a cor/brilho mudam; quando seca de
    /// todo, cada renderer volta ao material original. Funciona nos três tipos de material de chão do mapa: URP Lit
    /// (_BaseColor/_Smoothness), PipaVerse/Triplanar (_Cor/_Rugosidade/_SuavidadeMax) e glTF dos telhados das casas novas
    /// (baseColorFactor/roughnessFactor). Interiores nunca molham: renderers de Interior*/salas e pisos internos ficam fora, e
    /// as lojas usam materiais próprios (MAT_Reelo*), que não entram na lista.
    /// Referência GTA IV (materials.dat): só traz o multiplicador de aderência molhada (asfalto −10 %) — já usado por
    /// ClimaVeiculos.Umidade; o visual aqui é próprio.
    /// </summary>
    [DefaultExecutionOrder(845)]
    public class ChuvaChao : MonoBehaviour
    {
        /// <summary>Umidade do chão 0–1 (sobe com a chuva, seca devagar).</summary>
        public static float Umidade { get; private set; }
        /// <summary>Materiais de chão que molham / renderers trocados (para conferir).</summary>
        public static int MateriaisMolhaveis { get; private set; }
        public static int RenderersMolhaveis { get; private set; }
        /// <summary>Teste: força a umidade (−1 = automática).</summary>
        public static float UmidadeForcada = -1f;

        enum Tipo { Asfalto, Calcada, Faixa, Telhado }
        class Par { public Material original, copia; public Tipo tipo; public Color cor0; public float liso0, rug0, suavMax0; public int modo; }
        struct Troca { public Renderer r; public Material[] originais, molhados; }

        static readonly Regex Molha = new Regex(
            "asfalt|calcad|calçad|meio_fio|meiofio|faixa|piso_pedra|piso_intertrav|piso_borda|passeio|ladrilho|mosaico|paralelep|" +
            "laje|telha|roof|concreto|cimento|ln_piso|ln_degrau|degrau|piso_bege|piso_claro|pavimento|rua", RegexOptions.IgnoreCase);
        static readonly Regex NaoMolha = new Regex(
            "interno|interior|xadrez|madeira|hall|vidro|glass|agua|água|lago|grama|terra|metal|ferro|muro|parede|tijolo|esquadria|" +
            "luminaria|janela|porta|vitrine|neon|luz|mat_reelo|placa|letra", RegexOptions.IgnoreCase);

        readonly Dictionary<Material, Par> pares = new Dictionary<Material, Par>();
        readonly List<Troca> trocas = new List<Troca>();
        bool trocado; float ultimaAplicada = -1f;
        static readonly int idBase = Shader.PropertyToID("_BaseColor"), idLiso = Shader.PropertyToID("_Smoothness"),
            idCor = Shader.PropertyToID("_Cor"), idRug = Shader.PropertyToID("_Rugosidade"), idSuav = Shader.PropertyToID("_SuavidadeMax"),
            idGltfCor = Shader.PropertyToID("baseColorFactor"), idGltfRug = Shader.PropertyToID("roughnessFactor"),
            idGlobal = Shader.PropertyToID("_ChuvaUmidade");

        static ConfigChuva Cfg => ChuvaClima.Config != null ? ChuvaClima.Config : ConfigChuva.Carregar();

        static ChuvaChao atual;

        // 05/11/2026 (agente FF, ativação travada): a varredura de todos os MeshRenderer da cidade (cópias de material de chão)
        // saía no quadro da ativação (1,4 s no editor). Agora anda em fatias pela FilaCarga, por baixo da tela de carregamento.
        void Start() { atual = this; PipaVerse.FilaCarga.Pedir(this, "ChuvaChao.Coletar", ColetarAosPoucos()); }

        void OnDestroy() { if (atual == this) atual = null; Devolver(); foreach (var p in pares.Values) if (p.copia != null) Destroy(p.copia); }

        /// <summary>
        /// Cena de setor da cidade entrou/saiu (Mundo.StreamingSetores, 04/11/2026): os renderers dela entram na lista do chão molhado
        /// (já molhados se estiver chovendo) ou saem dela antes de a cena descarregar. Antes do Start não faz nada: o Coletar acha todos.
        /// </summary>
        public static void Registrar(Renderer[] rs, bool entrou)
        {
            if (atual == null || rs == null) return;
            if (entrou) { foreach (var r in rs) if (r is MeshRenderer mr) atual.Incluir(mr); atual.ultimaAplicada = -1f; }
            else { var fora = new HashSet<Renderer>(rs); atual.trocas.RemoveAll(t => t.r == null || fora.Contains(t.r)); atual.incluidos.ExceptWith(fora); }
            RenderersMolhaveis = atual.trocas.Count; MateriaisMolhaveis = atual.pares.Count;
        }

        /// <summary>Põe o renderer na lista (se tem material molhável e não é de interior); se o chão já está molhado, troca na hora.</summary>
        readonly HashSet<Renderer> incluidos = new HashSet<Renderer>();   // setor que entrou antes da coleta não entra duas vezes

        void Incluir(MeshRenderer r)
        {
            if (r == null || !incluidos.Add(r)) return;
            var mats = r.sharedMaterials; bool algum = false;
            for (int i = 0; i < mats.Length; i++) if (mats[i] != null && Molhavel(mats[i])) { algum = true; break; }
            if (!algum || DentroDeInterior(r.transform)) return;
            var molhados = new Material[mats.Length];
            for (int i = 0; i < mats.Length; i++) molhados[i] = mats[i] != null && Molhavel(mats[i]) ? Copia(mats[i]).copia : mats[i];
            trocas.Add(new Troca { r = r, originais = mats, molhados = molhados });
            if (trocado) r.sharedMaterials = molhados;
        }

        static bool DentroDeInterior(Transform t)
        {
            for (int i = 0; t != null && i < 6; i++, t = t.parent)
            {
                var n = t.name;
                if (n.StartsWith("Interior") || n.StartsWith("Sala") || n.StartsWith("Loja_Interior") || n.StartsWith("SM_Interior") || n.StartsWith("Piso.")) return true;
            }
            return false;
        }

        System.Collections.IEnumerator ColetarAosPoucos()
        {
            var todos = FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            yield return null;
            for (int i = 0; i < todos.Length; i++)
            {
                Incluir(todos[i]);
                if (i % 256 == 255) yield return null;
            }
            ultimaAplicada = -1f;   // se já começou a chover enquanto coletava, as cópias novas recebem a umidade no próximo Update
            MateriaisMolhaveis = pares.Count; RenderersMolhaveis = trocas.Count;
            Debug.Log($"[Chuva] chão molhado: {pares.Count} materiais, {trocas.Count} renderers");
        }

        /// <summary>Renderer de chão de rua/calçada (material molhável que não é telhado/laje) — onde pode ter poça.</summary>
        public static bool EhChaoDeRua(Renderer r)
        {
            foreach (var m in r.sharedMaterials)
            {
                if (m == null || !Molhavel(m)) continue;
                var n = m.name.ToLowerInvariant();
                if (n.Contains("telha") || n.Contains("roof") || n.Contains("laje") || n.Contains("degrau")) continue;
                return true;
            }
            return false;
        }

        static readonly Dictionary<Material, bool> cacheMolhavel = new Dictionary<Material, bool>();
        // 04/11/2026 (agente F, memória): as chaves são os materiais da cidade (3 mil) — segurá-las prendia as texturas deles no
        // menu leve. Zera quando a cidade sai.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void RegistrarSoltar() => PipaVerse.CargaCidade.AoSair("ChuvaChao", () => cacheMolhavel.Clear());
        static bool Molhavel(Material m)
        {
            if (cacheMolhavel.TryGetValue(m, out var v)) return v;
            var n = m.name;
            bool temProp = m.HasProperty("_Smoothness") || m.HasProperty("_SuavidadeMax") || m.HasProperty("roughnessFactor");
            v = temProp && Molha.IsMatch(n) && !NaoMolha.IsMatch(n) && m.renderQueue < 2450;   // só opacos
            cacheMolhavel[m] = v;
            return v;
        }

        Par Copia(Material m)
        {
            if (pares.TryGetValue(m, out var p)) return p;
            var n = m.name.ToLowerInvariant();
            p = new Par { original = m, copia = new Material(m) { name = m.name + "_molhado" } };
            p.tipo = n.Contains("asfalt") ? Tipo.Asfalto : n.Contains("calcad") || n.Contains("calçad") ? Tipo.Calcada
                   : n.Contains("rua") ? Tipo.Asfalto : n.Contains("faixa") ? Tipo.Faixa
                   : n.Contains("telha") || n.Contains("roof") || n.Contains("laje") ? Tipo.Telhado : Tipo.Calcada;
            if (m.HasProperty(idLiso) && m.HasProperty(idBase)) { p.modo = 0; p.cor0 = m.GetColor(idBase); p.liso0 = m.GetFloat(idLiso); }
            else if (m.HasProperty(idSuav)) { p.modo = 1; p.cor0 = m.HasProperty(idCor) ? m.GetColor(idCor) : Color.white; p.rug0 = m.GetFloat(idRug); p.suavMax0 = m.GetFloat(idSuav); }
            else { p.modo = 2; p.cor0 = m.HasProperty(idGltfCor) ? m.GetColor(idGltfCor) : Color.white; p.rug0 = m.GetFloat(idGltfRug); }
            pares[m] = p;
            return p;
        }

        void Update()
        {
            var cfg = Cfg;
            float c = ClimaHorario.Chuva, dt = Time.deltaTime;
            if (UmidadeForcada >= 0f) Umidade = Mathf.MoveTowards(Umidade, UmidadeForcada, dt / 3f);
            else if (c > 0.03f) Umidade = Mathf.MoveTowards(Umidade, 1f, dt * Mathf.Lerp(0.35f, 1f, c) / Mathf.Max(1f, cfg.tempoMolhar));
            else Umidade = Mathf.MoveTowards(Umidade, 0f, dt / Mathf.Max(1f, cfg.tempoSecar));
            Shader.SetGlobalFloat(idGlobal, Umidade);

            if (Umidade > 0.001f && !trocado) Trocar(true);
            else if (Umidade <= 0.001f && trocado) Trocar(false);
            if (trocado && Mathf.Abs(Umidade - ultimaAplicada) > 0.004f) Aplicar(Umidade, cfg);
        }

        void Trocar(bool molhar)
        {
            foreach (var t in trocas) if (t.r != null) t.r.sharedMaterials = molhar ? t.molhados : t.originais;
            trocado = molhar; ultimaAplicada = -1f;
            if (molhar) Aplicar(Umidade, Cfg);
        }

        void Devolver() { if (trocado) Trocar(false); }

        void Aplicar(float u, ConfigChuva cfg)
        {
            ultimaAplicada = u;
            float w = Mathf.SmoothStep(0f, 1f, u);
            foreach (var p in pares.Values)
            {
                float escurece, liso;
                switch (p.tipo)
                {
                    case Tipo.Asfalto: escurece = cfg.escurecerAsfalto; liso = cfg.brilhoAsfalto; break;
                    case Tipo.Faixa: escurece = cfg.escurecerCalcada * 0.6f; liso = cfg.brilhoCalcada; break;
                    case Tipo.Telhado: escurece = cfg.escurecerCalcada; liso = cfg.brilhoTelhado; break;
                    default: escurece = cfg.escurecerCalcada; liso = cfg.brilhoCalcada; break;
                }
                float k = 1f - escurece * w;
                var cor = new Color(p.cor0.r * k, p.cor0.g * k, p.cor0.b * k, p.cor0.a);
                switch (p.modo)
                {
                    case 0:
                        p.copia.SetColor(idBase, cor);
                        p.copia.SetFloat(idLiso, Mathf.Lerp(p.liso0, Mathf.Max(p.liso0, liso), w));
                        break;
                    case 1:
                        if (p.copia.HasProperty(idCor)) p.copia.SetColor(idCor, cor);
                        p.copia.SetFloat(idSuav, Mathf.Lerp(p.suavMax0, Mathf.Max(p.suavMax0, liso), w));
                        p.copia.SetFloat(idRug, Mathf.Lerp(p.rug0, Mathf.Min(p.rug0, 1f - liso), w));
                        break;
                    default:
                        if (p.copia.HasProperty(idGltfCor)) p.copia.SetColor(idGltfCor, cor);
                        p.copia.SetFloat(idGltfRug, Mathf.Lerp(p.rug0, Mathf.Min(p.rug0, 1f - liso), w));
                        break;
                }
            }
        }
    }
}
