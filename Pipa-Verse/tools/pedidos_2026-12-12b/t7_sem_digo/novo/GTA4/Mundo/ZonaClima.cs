using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.GTA4
{
    // MUN-02 — Modificadores de clima por área. Origem: GTA IV timecyclemodifiers1..4.dat (249 caixas nomeadas que, com a
    // CÂMERA dentro, sobrescrevem corte, névoa, luz ambiente RGB × multiplicador, luz direcional, exposição...).
    // Ex.: *nomoon (ambiente 150 150 180, sem luz direcional), MH3carpark (garagem), noambient, erosware (corte 266–269 m).
    // Caixa = este Transform (cubo unitário escalado por 'tamanho', com rotação). Mistura em ~1 s ao entrar/sair.
    public enum PresetZona { Personalizado, SemLua, Interior, TunelGaragem, SemAmbiente, Viela }

    public class ZonaClima : MonoBehaviour
    {
        public PresetZona preset = PresetZona.Personalizado;
        [Tooltip("Tamanho da caixa (m), no espaço local.")]
        public Vector3 tamanho = new Vector3(10, 5, 10);
        [Tooltip("Tempo de mistura ao entrar/sair (s). GTA: ~1 s.")]
        public float mistura = 1f;
        public int prioridade = 0;
        [Header("Sobrescritas")]
        [Tooltip("Tinta da luz ambiente (GTA: RGB do modificador).")]
        public Color tintaAmbiente = Color.white;
        [Tooltip("Multiplicador da luz ambiente (GTA: multiplicador do modificador).")]
        public float multAmbiente = 1f;
        [Tooltip("Multiplicador do sol/lua (0 = sem luz direcional, como *nomoon).")]
        public float multLuz = 1f;
        [Tooltip("Fim da névoa (m) dentro da zona. 0 = não mexe.")]
        public float nevoaFim = 0f;
        [Tooltip("Soma na exposição (EV).")]
        public float deltaExposicao = 0f;

        public static readonly List<ZonaClima> Todas = new List<ZonaClima>();
        float peso;

        void OnEnable() => Todas.Add(this);
        void OnDisable() => Todas.Remove(this);

        void OnValidate() { if (preset != PresetZona.Personalizado) AplicarPreset(); }

        /// <summary>Preenche os valores pelo preset (números do timecyclemodifiers do GTA IV, adaptados).</summary>
        public void AplicarPreset()
        {
            switch (preset)
            {
                case PresetZona.SemLua:       // *nomoon: ambiente 150 150 180, sem luz direcional
                    tintaAmbiente = new Color(150 / 255f, 150 / 255f, 180 / 255f); multAmbiente = 1f; multLuz = 0f; nevoaFim = 0f; deltaExposicao = 0f; break;
                case PresetZona.Viela:        // viela fechada: "sem lua" mais escuro
                    tintaAmbiente = new Color(150 / 255f, 150 / 255f, 180 / 255f); multAmbiente = 0.7f; multLuz = 0.25f; nevoaFim = 0f; deltaExposicao = 0.1f; break;
                case PresetZona.Interior:     // dentro de casa/loja: exposição própria, sem sol, sem névoa da rua
                    tintaAmbiente = Color.white; multAmbiente = 1f; multLuz = 0f; nevoaFim = 400f; deltaExposicao = 0.3f; break;
                case PresetZona.TunelGaragem: // MH3carpark
                    tintaAmbiente = new Color(0.9f, 0.92f, 1f); multAmbiente = 0.5f; multLuz = 0f; nevoaFim = 250f; deltaExposicao = 0.2f; break;
                case PresetZona.SemAmbiente:  // noambient
                    tintaAmbiente = Color.white; multAmbiente = 0f; multLuz = 1f; nevoaFim = 0f; deltaExposicao = 0f; break;
            }
        }

        public bool Contem(Vector3 p)
        {
            var l = transform.InverseTransformPoint(p);
            var s = transform.lossyScale; var h = tamanho * 0.5f;
            // InverseTransformPoint já divide pela escala; a caixa é 'tamanho' em metros locais sem escala
            l = Vector3.Scale(l, s);
            return Mathf.Abs(l.x) <= h.x && Mathf.Abs(l.y) <= h.y && Mathf.Abs(l.z) <= h.z;
        }

        public struct Resultado
        {
            public Color tintaAmbiente; public float multAmbiente, multLuz, nevoaFim, deltaExposicao, peso;
            public static Resultado Neutro => new Resultado { tintaAmbiente = Color.white, multAmbiente = 1f, multLuz = 1f };
        }

        /// <summary>Atualiza os pesos de todas as zonas e devolve a mistura (a de maior prioridade por cima).</summary>
        public static Resultado Combinar(Vector3 camera, float dt)
        {
            var r = Resultado.Neutro;
            if (Todas.Count == 0) return r;
            Todas.Sort((a, b) => a.prioridade.CompareTo(b.prioridade));
            foreach (var z in Todas)
            {
                float alvo = z.Contem(camera) ? 1f : 0f;
                z.peso = Mathf.MoveTowards(z.peso, alvo, dt / Mathf.Max(0.01f, z.mistura));
                if (z.peso <= 0f) continue;
                float w = Mathf.SmoothStep(0f, 1f, z.peso);
                r.tintaAmbiente = Color.Lerp(r.tintaAmbiente, z.tintaAmbiente, w);
                r.multAmbiente = Mathf.Lerp(r.multAmbiente, z.multAmbiente, w);
                r.multLuz = Mathf.Lerp(r.multLuz, z.multLuz, w);
                r.deltaExposicao = Mathf.Lerp(r.deltaExposicao, z.deltaExposicao, w);
                if (z.nevoaFim > 0f) { r.nevoaFim = z.nevoaFim; r.peso = Mathf.Max(r.peso, w); }
            }
            return r;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);
            Gizmos.color = new Color(0.3f, 0.6f, 1f, 0.25f);
            Gizmos.DrawCube(Vector3.zero, tamanho);
            Gizmos.color = new Color(0.3f, 0.6f, 1f, 1f);
            Gizmos.DrawWireCube(Vector3.zero, tamanho);
        }
    }
}
