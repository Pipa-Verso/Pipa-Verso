using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.Avatares
{
    /// <summary>
    /// Rosto vivo nos avatares Genies (26/09/2026: o Eduardo achou os avatares
    /// "sem expressões, sem vida, bonecos estáticos"). A malha "unified-face" da
    /// Genies tem 84 formas (FACS: EYES_CLOSED, LIP_CORNER_PULLER, BROW...);
    /// nada as animava.
    ///
    /// Por cima de qualquer animação do corpo:
    ///  • sorriso de base, como nas imagens de referência (cada um com o seu jeito),
    ///    com bochecha levantada e covinha;
    ///  • piscadas naturais (às vezes duplas), pálpebra acompanhando o olhar;
    ///  • olhos passeando (pequenos saltos de olhar e pausas);
    ///  • sobrancelhas que sobem de vez em quando, sorriso que abre e fecha;
    ///  • boca falando quando <see cref="falando"/> (celular, conversa).
    /// Longe da câmera atualiza menos vezes (placa integrada).
    /// </summary>
    [DefaultExecutionOrder(10004)]
    public class ExpressaoFacial : MonoBehaviour
    {
        [Range(0f, 1f)] public float sorriso = 0.55f;
        public bool falando;

        SkinnedMeshRenderer rosto;
        readonly Dictionary<string, int> idx = new Dictionary<string, int>();
        float escalaPeso = 100f;
        int tentativas;

        // estado
        float tPiscar, piscar, proximaPiscada;
        bool piscadaDupla;
        Vector2 olhar, olharAlvo;
        float proximoOlhar;
        float sorrisoAtual, sorrisoAlvo, proximoSorriso;
        float sobrancelha, sobrancelhaAlvo, proximaSobrancelha;
        float fala, semente;
        float acumulado;

        void Start()
        {
            semente = Random.value * 100f;
            sorrisoAtual = sorrisoAlvo = sorriso;
            proximaPiscada = Random.Range(0.5f, 3f);
        }

        // 16/10/2026: cara de repouso própria da ficha (personagens da história, AvatarMontado.jeito). Com ela o sorriso de base
        // passa a ser o do personagem; piscar, olhar, sobrancelha e fala continuam por cima (vale o maior dos dois).
        readonly Dictionary<string, float> jeito = new Dictionary<string, float>();
        static readonly HashSet<string> Dirigidas = new HashSet<string> {
            "LIP_CORNER_PULLER_L", "LIP_CORNER_PULLER_R", "CHEEK_RAISER_L", "CHEEK_RAISER_R", "DIMPLER_L", "DIMPLER_R", "LID_TIGHTENER_L",
            "LID_TIGHTENER_R", "UPPER_LIP_RAISER_L", "UPPER_LIP_RAISER_R", "JAW_DROP", "LIP_FUNNELER_LT", "LIP_FUNNELER_RT", "EYES_CLOSED_L",
            "EYES_CLOSED_R", "EYES_LOOK_LEFT_L", "EYES_LOOK_LEFT_R", "EYES_LOOK_RIGHT_L", "EYES_LOOK_RIGHT_R", "EYES_LOOK_UP_L", "EYES_LOOK_UP_R",
            "EYES_LOOK_DOWN_L", "EYES_LOOK_DOWN_R", "INNER_BROW_RAISER_L", "INNER_BROW_RAISER_R", "OUTER_BROW_RAISER_L", "OUTER_BROW_RAISER_R" };

        // 13/10/2026 (avatar próprio): cílios, sobrancelhas e olhos são malhas separadas com as mesmas expressões — mexem junto
        readonly List<(SkinnedMeshRenderer r, Dictionary<string, int> idx)> outros = new List<(SkinnedMeshRenderer, Dictionary<string, int>)>();

        bool Achar()
        {
            foreach (var r in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var m = r.sharedMesh;
                if (m == null || m.blendShapeCount < 10) continue;
                if (m.GetBlendShapeIndex("EYES_CLOSED_L") < 0) continue;
                rosto = r;
                jeito.Clear();
                var am = GetComponentInParent<AvatarProprio.AvatarMontado>();
                if (am != null && am.jeito.Count > 0)
                {
                    foreach (var kv in am.jeito) jeito[kv.Key] = kv.Value;
                    sorriso = 0f; sorrisoAtual = sorrisoAlvo = 0f;
                }
                idx.Clear();
                for (int i = 0; i < m.blendShapeCount; i++) idx[m.GetBlendShapeName(i)] = i;
                int fc = m.GetBlendShapeFrameCount(idx["EYES_CLOSED_L"]);
                escalaPeso = fc > 0 ? m.GetBlendShapeFrameWeight(idx["EYES_CLOSED_L"], fc - 1) : 100f;
                outros.Clear();
                foreach (var o in GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    if (o == r || o.sharedMesh == null || o.sharedMesh.blendShapeCount == 0) continue;
                    var d = new Dictionary<string, int>();
                    for (int i = 0; i < o.sharedMesh.blendShapeCount; i++) d[o.sharedMesh.GetBlendShapeName(i)] = i;
                    outros.Add((o, d));
                }
                return true;
            }
            return false;
        }

        void Peso(string nome, float v)
        {
            if (jeito.Count > 0 && jeito.TryGetValue(nome, out float b)) v = Mathf.Max(v, b);
            float w = Mathf.Clamp01(v) * escalaPeso;
            if (idx.TryGetValue(nome, out int i)) rosto.SetBlendShapeWeight(i, w);
            for (int k = 0; k < outros.Count; k++)
                if (outros[k].r != null && outros[k].idx.TryGetValue(nome, out int j)) outros[k].r.SetBlendShapeWeight(j, w);
        }

        void LateUpdate()
        {
            if (rosto == null || rosto.sharedMesh == null)
            {
                if (Time.frameCount % 20 != 0) return;
                if (++tentativas > 200) { enabled = false; return; }
                if (!Achar()) return;
            }
            float dt = Time.deltaTime;
            // longe da câmera: atualiza menos
            var cam = Camera.main;
            if (cam != null)
            {
                float d = (cam.transform.position - rosto.bounds.center).sqrMagnitude;
                if (d > 40f * 40f) { if (!rosto.isVisible) return; acumulado += dt; if (acumulado < 0.2f) return; dt = acumulado; acumulado = 0f; }
                else if (!rosto.isVisible) return;
            }
            float t = Time.time;

            // ---- piscar
            proximaPiscada -= dt;
            if (proximaPiscada <= 0f && tPiscar <= 0f)
            {
                tPiscar = 0.16f;
                piscadaDupla = Random.value < 0.15f;
                proximaPiscada = Random.Range(2.2f, 5.5f);
            }
            if (tPiscar > 0f)
            {
                tPiscar -= dt;
                float f = 1f - Mathf.Abs(tPiscar / 0.16f * 2f - 1f); // sobe e desce
                piscar = Mathf.SmoothStep(0f, 1f, f);
                if (tPiscar <= 0f && piscadaDupla) { piscadaDupla = false; tPiscar = 0.16f; }
            }
            else piscar = 0f;

            // ---- olhar passeando (saltos curtos com pausas)
            proximoOlhar -= dt;
            if (proximoOlhar <= 0f)
            {
                olharAlvo = Random.value < 0.45f ? Vector2.zero : new Vector2(Random.Range(-0.6f, 0.6f), Random.Range(-0.35f, 0.3f));
                proximoOlhar = Random.Range(0.7f, 2.8f);
            }
            olhar = Vector2.Lerp(olhar, olharAlvo, 1f - Mathf.Exp(-dt * 18f));

            // ---- sorriso que respira (abre e fecha devagar)
            proximoSorriso -= dt;
            if (proximoSorriso <= 0f)
            {
                sorrisoAlvo = Mathf.Clamp01(sorriso + Random.Range(-0.2f, 0.3f));
                proximoSorriso = Random.Range(2f, 6f);
            }
            sorrisoAtual = Mathf.Lerp(sorrisoAtual, sorrisoAlvo, 1f - Mathf.Exp(-dt * 1.5f));

            // ---- sobrancelhas
            proximaSobrancelha -= dt;
            if (proximaSobrancelha <= 0f)
            {
                sobrancelhaAlvo = Random.value < 0.35f ? Random.Range(0.25f, 0.6f) : 0f;
                proximaSobrancelha = Random.Range(1.5f, 5f);
            }
            sobrancelha = Mathf.Lerp(sobrancelha, sobrancelhaAlvo, 1f - Mathf.Exp(-dt * 6f));

            // ---- fala: boca abrindo em sílabas irregulares
            float alvoFala = 0f;
            if (falando)
            {
                float s = Mathf.PerlinNoise(t * 7.5f, semente) * 1.4f - 0.2f;
                float pausa = Mathf.PerlinNoise(t * 0.8f, semente + 7f) > 0.3f ? 1f : 0f;
                alvoFala = Mathf.Clamp01(s) * pausa;
            }
            fala = Mathf.Lerp(fala, alvoFala, 1f - Mathf.Exp(-dt * 20f));

            // ---- aplica
            float sr = sorrisoAtual * (1f - fala * 0.5f);
            Peso("LIP_CORNER_PULLER_L", sr * 0.85f);
            Peso("LIP_CORNER_PULLER_R", sr * 0.8f);
            Peso("CHEEK_RAISER_L", sr * 0.55f);
            Peso("CHEEK_RAISER_R", sr * 0.5f);
            Peso("DIMPLER_L", sr * 0.25f);
            Peso("DIMPLER_R", sr * 0.25f);
            Peso("LID_TIGHTENER_L", sr * 0.2f);
            Peso("LID_TIGHTENER_R", sr * 0.2f);
            // sorriso largo mostra os dentes, como nas imagens das crianças
            float dentes = Mathf.Clamp01((sr - 0.55f) * 2f);
            Peso("UPPER_LIP_RAISER_L", dentes * 0.35f);
            Peso("UPPER_LIP_RAISER_R", dentes * 0.35f);
            Peso("JAW_DROP", Mathf.Max(fala * 0.45f, dentes * 0.12f));
            Peso("LIP_FUNNELER_LT", fala * 0.25f * Mathf.PerlinNoise(t * 5f, semente + 3f));
            Peso("LIP_FUNNELER_RT", fala * 0.25f * Mathf.PerlinNoise(t * 5f, semente + 3f));

            float olharBaixo = Mathf.Max(0f, -olhar.y);
            Peso("EYES_CLOSED_L", piscar + olharBaixo * 0.25f);
            Peso("EYES_CLOSED_R", piscar + olharBaixo * 0.25f);
            Peso("EYES_LOOK_LEFT_L", Mathf.Max(0f, olhar.x));
            Peso("EYES_LOOK_LEFT_R", Mathf.Max(0f, olhar.x));
            Peso("EYES_LOOK_RIGHT_L", Mathf.Max(0f, -olhar.x));
            Peso("EYES_LOOK_RIGHT_R", Mathf.Max(0f, -olhar.x));
            Peso("EYES_LOOK_UP_L", Mathf.Max(0f, olhar.y));
            Peso("EYES_LOOK_UP_R", Mathf.Max(0f, olhar.y));
            Peso("EYES_LOOK_DOWN_L", olharBaixo);
            Peso("EYES_LOOK_DOWN_R", olharBaixo);

            float sob = sobrancelha + fala * 0.2f * Mathf.PerlinNoise(t * 2f, semente + 11f);
            Peso("INNER_BROW_RAISER_L", sob * 0.8f);
            Peso("INNER_BROW_RAISER_R", sob * 0.8f);
            Peso("OUTER_BROW_RAISER_L", sob);
            Peso("OUTER_BROW_RAISER_R", sob * 0.9f);
            foreach (var kv in jeito) if (!Dirigidas.Contains(kv.Key)) Peso(kv.Key, 0f);
        }
    }
}
