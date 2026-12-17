using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace PipaVerse.Mundo
{
    /// <summary>
    /// i09 (29/11/2026) — horizonte de silhuetas. Eduardo: "ali do gramado sem nada, andei um pouco aí apareceram os prédios ali, acho que
    /// deveria mostrar um pouco mesmo longe, tipo bem de leve, só pra não parecer que não tem nada e dá aquela sensação de vazio."
    /// <para>Causa: a build gera só os anéis PERTO e MÉDIO (Gerado/Cidade/geracao.json: "longe": false, "0 longe"); o médio só vai até
    /// <see cref="StreamingSetores.Medio"/> (110/150/170 m) no campo de visão e <see cref="StreamingSetores.MEDIO_VOLTA"/> (80 m) em volta.
    /// Além disso não existe NADA da cidade na memória — no gramado o horizonte fica vazio e o prédio "aparece" quando a cena média chega.</para>
    /// <para>Correção (a mais barata): UMA malha sempre carregada com um prisma de 10 triângulos por prédio/casa (gerada fora do jogo,
    /// Resources/<see cref="MALHA"/>), desenhada pelo shader PipaVerse/HorizonteSilhueta: sem luz, sem textura, sem sombra, na cor da
    /// névoa levemente escurecida, puxada até logo antes do corte distante (fica atrás de todo o cenário carregado e não é cortada).
    /// Perto (onde o streaming garante o modelo de verdade) o prisma some; a força entra aos poucos até o fim do anel médio.</para>
    /// <para>Correção 06/12/2026 (itens 7 e 8: paredões azuis no céu, face gigante colada na câmera): o shader virou transparente (alfa = força,
    /// ZWrite Off), o prisma só aparece depois de <c>_HzCheio</c> (não <c>_HzPerto</c>) pela borda mais próxima, nunca cobre a tela
    /// (<c>_FatorTam</c>, <c>_FragMin</c>), e o gerador (tools/ue/rs/hz_regerar.cs) não faz mais silhueta de estátua/arquibancada/cobertura
    /// nem de caixa grande e vazia, e quebra peças compridas em caixas de até 30 m. Ajustes: propriedades do material.</para>
    /// Desliga sozinha quando a câmera não está vendo o céu da cidade: interior (CameraInterior põe fundo de cor sólida), embaixo d'água
    /// (névoa não linear), névoa desligada (FotoAerea) e câmera ortográfica. Nasce com a cena "ReeloCity" (editor e build) e sai com ela.
    /// </summary>
    public class HorizonteSilhuetas : MonoBehaviour
    {
        /// <summary>Malha das silhuetas (Resources).</summary>
        public const string MALHA = "Horizonte/HorizonteSilhuetas";
        /// <summary>Material com o shader PipaVerse/HorizonteSilhueta (Resources; é ele que leva o shader para a build).</summary>
        public const string MATERIAL = "Horizonte/HorizonteSilhueta";
        /// <summary>Resumo gravado pelo hz_regerar.cs ("excluidos=M"): usado só na linha de log de prova.</summary>
        public const string RESUMO = "Horizonte/HorizonteResumo";
        /// <summary>Fração do corte distante onde as silhuetas ficam (o fim da névoa é 0,94 do corte: atrás de todo cenário visível).</summary>
        public const float RAIO = 0.98f;
        /// <summary>Distância (m, do centro do prédio) em que a força cai até a do fundo.</summary>
        public const float LONGE = 1200f;
        /// <summary>Folga (m) depois do fim do anel médio até a força cheia.</summary>
        public const float FOLGA_CHEIO = 20f;
        /// <summary>Intervalo (s) entre as atualizações dos globais.</summary>
        public const float INTERVALO = 0.25f;

        /// <summary>Desligado = como antes do i09 (para comparar).</summary>
        public static bool Ligado { get; set; } = true;

        static readonly int idPerto = Shader.PropertyToID("_HzPerto"), idCheio = Shader.PropertyToID("_HzCheio"),
                            idLonge = Shader.PropertyToID("_HzLonge"), idRaio = Shader.PropertyToID("_HzRaio");
        static HorizonteSilhuetas atual;
        MeshRenderer mr;
        float relogio = INTERVALO;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Registrar()
        {
            SceneManager.sceneLoaded -= AoCarregar; SceneManager.sceneLoaded += AoCarregar;
            AoCarregar(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        static void AoCarregar(Scene s, LoadSceneMode m)
        {
            if (s.name != "ReeloCity" || atual != null || !s.isLoaded) return;
            var malha = Resources.Load<Mesh>(MALHA);
            var mat = Resources.Load<Material>(MATERIAL);
            if (malha == null || mat == null) { Debug.LogWarning($"[Horizonte] silhuetas não achadas em Resources ({MALHA}, {MATERIAL}): rode o i09_gerar.cs"); return; }
            var go = new GameObject("HorizonteSilhuetas");
            SceneManager.MoveGameObjectToScene(go, s);
            go.layer = Tri.CamadaPanorama;   // fora das máscaras de física/cenário; a FotoAerea já tira esta camada
            go.AddComponent<MeshFilter>().sharedMesh = malha;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            r.allowOcclusionWhenDynamic = false;
            atual = go.AddComponent<HorizonteSilhuetas>();
            atual.mr = r;
            atual.Globais(Camera.main);
            var resumo = Resources.Load<TextAsset>(RESUMO);
            string excluidos = resumo != null ? resumo.text.Trim() : "excluidos=?";
            // prova (uma vez por carga da cidade): prismas=N excluidos=M; anel (perto/cheio) e que o material é transparente
            Debug.Log($"[Horizonte] prismas={malha.vertexCount / 8} {excluidos} ({malha.vertexCount} vértices, {(malha.GetIndexCount(0) / 3)} triângulos, 1 desenho, transparente={mat.renderQueue >= 2500}, perto={Shader.GetGlobalFloat(idPerto):F0} m, cheio={Shader.GetGlobalFloat(idCheio):F0} m)");
        }

        void OnDestroy() { if (atual == this) atual = null; }

        void LateUpdate()
        {
            if (mr == null) return;
            var cam = Camera.main;
            bool liga = Ligado && cam != null && !cam.orthographic && cam.clearFlags == CameraClearFlags.Skybox
                        && RenderSettings.fog && RenderSettings.fogMode == FogMode.Linear;
            if (mr.enabled != liga) mr.enabled = liga;
            if (!liga) return;
            relogio += Time.unscaledDeltaTime;
            if (relogio < INTERVALO) return;
            relogio = 0f;
            Globais(cam);
        }

        /// <summary>
        /// Onde o modelo de verdade está garantido pelo streaming: na Baixa (sem anel em volta) só o anel do jogador
        /// (<see cref="StreamingSetores.Anel"/>, 50 m); na Média/Alta o médio em volta (<see cref="StreamingSetores.MEDIO_VOLTA"/>, 80 m).
        /// A força cheia vem depois do fim do anel médio no campo de visão (na Baixa ele sobe com a altura da câmera).
        /// </summary>
        void Globais(Camera cam)
        {
            float perto = StreamingSetores.SemLonge ? StreamingSetores.RaioDetalhe : StreamingSetores.MEDIO_VOLTA;
            float medio = cam != null ? Horizonte.NaAltura(StreamingSetores.Medio, cam.transform.position.y) : StreamingSetores.Medio;
            float cheio = Mathf.Max(perto + FOLGA_CHEIO, medio + FOLGA_CHEIO);
            Shader.SetGlobalFloat(idPerto, perto);
            Shader.SetGlobalFloat(idCheio, cheio);
            Shader.SetGlobalFloat(idLonge, Mathf.Max(LONGE, cheio + 100f));
            Shader.SetGlobalFloat(idRaio, RAIO);
        }
    }
}
