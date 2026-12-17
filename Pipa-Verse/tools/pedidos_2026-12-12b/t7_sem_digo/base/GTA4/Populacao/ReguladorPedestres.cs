using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace PipaVerse.GTA4
{
    /// <summary>
    /// POP-02 / POP-04 / POP-08 / POP-12: quantos moradores ficam NA RUA em cada bairro segue a curva do PopCiclo
    /// (fração do pico do bairro agora). Quem passa do alvo é recolhido FORA DA VISTA e a mais de 77 m (POP-12), preferindo o tipo
    /// de gente menos pedido na hora (POP-04: às 8 h saem trabalhador/estudante, às 22 h fica a rapaziada e o pessoal do bar).
    /// Quem falta volta a nascer entre 40 e 75 m da câmera, fora da vista, um a cada 2–4 s (5–7 s perto do teto) — nada some nem
    /// aparece na frente do jogador. Quem está em casa pela agenda (AgendaNpc) já conta como fora da rua: não há corte em dobro.
    /// O orçamento de cenário (POP-08) é do GerenteCenarios; aqui conta só quem anda.
    /// </summary>
    public class ReguladorPedestres : MonoBehaviour
    {
        public float intervalo = 1f;
        public static int NaRua, Recolhidos;                // para teste
        readonly System.Random rnd = new System.Random(4242);
        float proximo, proximoNascer;
        readonly List<AgendaNpc>[] porBairro = new List<AgendaNpc>[6];
        readonly int[] naRua = new int[6], total = new int[6];

        void Awake() { for (int i = 0; i < 6; i++) porBairro[i] = new List<AgendaNpc>(); }

        void Update()
        {
            if (Time.time < proximo) return;
            proximo = Time.time + intervalo;
            var dir = DiretorPopulacao.Instancia; if (dir == null) return;
            if (LugaresCidade.Instancia == null || !LugaresCidade.Instancia.Pronto || !ControleMorador.GruposFormados) return;
            var sp = dir.spawn;
            for (int i = 0; i < 6; i++) { porBairro[i].Clear(); naRua[i] = 0; total[i] = 0; }
            int rec = 0;
            foreach (var ag in ControleMorador.Todos())
            {
                int b = (int)ZonasCidade.BairroEm(ag.transform.position);
                porBairro[b].Add(ag); total[b]++;
                bool recolhido = ag.GetComponent<ControleMorador.Recolhido>() != null;
                if (recolhido) rec++;
                else if (!ag.enabled || !ag.Escondido) naRua[b]++;   // agenda desligada = grupo/cenário: está na rua
            }
            Recolhidos = rec; NaRua = 0; foreach (var n in naRua) NaRua += n;

            for (int b = 0; b < 6; b++)
            {
                if (total[b] == 0) continue;
                var linha = dir.Linha((BairroPop)b);
                int alvo = Mathf.RoundToInt(total[b] * dir.FracaoPedestres((BairroPop)b));
                if (naRua[b] > alvo)
                {
                    // recolhe 1 por bairro por volta: o menos pedido na hora, escondido e longe
                    AgendaNpc pior = null; float wPior = float.MaxValue;
                    foreach (var ag in porBairro[b])
                    {
                        if (!ControleMorador.Livre(ag)) continue;
                        if (!VistaCamera.Escondido(ag.transform.position, sp.removerAlem)) continue;
                        float w = GruposGente.PesoAgora(GruposGente.Tipo(ag), linha) + (float)rnd.NextDouble() * 0.15f;
                        if (w < wPior) { wPior = w; pior = ag; }
                    }
                    if (pior != null) ControleMorador.Recolher(pior);
                }
                else if (naRua[b] < alvo && Time.time >= proximoNascer)
                {
                    AgendaNpc melhor = null; float wMelhor = float.MinValue;
                    foreach (var ag in porBairro[b])
                    {
                        if (ag.GetComponent<ControleMorador.Recolhido>() == null) continue;
                        float w = GruposGente.PesoAgora(GruposGente.Tipo(ag), linha) + (float)rnd.NextDouble() * 0.15f;
                        if (w > wMelhor) { wMelhor = w; melhor = ag; }
                    }
                    if (melhor == null) continue;
                    Vector3? onde = null;
                    var p = melhor.transform.position;
                    float d = (p - VistaCamera.Olho).magnitude;
                    if (!(VistaCamera.Escondido(p) && d >= sp.anelMin))
                    {
                        if (!PontoDeNascer((BairroPop)b, sp, out var q)) continue;     // sem lugar escondido agora: tenta depois
                        onde = q;
                    }
                    ControleMorador.Soltar(melhor, onde);
                    var iv = NaRua >= sp.tetoPedestres * 0.8f ? sp.intervaloNascerLento : sp.intervaloNascer;
                    proximoNascer = Time.time + Mathf.Lerp(iv.x, iv.y, (float)rnd.NextDouble());
                }
            }
        }

        /// <summary>POP-12/POP-13: ponto de calçada no anel 40–75 m, fora da vista, dentro do bairro (peso por área de calçada se houver).</summary>
        bool PontoDeNascer(BairroPop b, ParametrosSpawn sp, out Vector3 q)
        {
            var olho = VistaCamera.Olho;
            for (int t = 0; t < 12; t++)
            {
                Vector3 c;
                if (SorteioCalcada.Instancia != null && SorteioCalcada.Instancia.Sortear(olho, sp.anelMin, sp.anelMax, rnd, out c)) { }
                else
                {
                    float ang = (float)rnd.NextDouble() * Mathf.PI * 2f, r = Mathf.Lerp(sp.anelMin, sp.anelMax, (float)rnd.NextDouble());
                    c = olho + new Vector3(Mathf.Cos(ang) * r, 0f, Mathf.Sin(ang) * r);
                    if (!Physics.Raycast(new Vector3(c.x, 250f, c.z), Vector3.down, out var chao, 400f, Tri.MascaraCenario, QueryTriggerInteraction.Ignore)) continue;
                    c = chao.point;
                }
                if (!NavMesh.SamplePosition(c, out var h, 2f, 1)) continue;   // 11/11/2026 (item 8): só área andável (não pista/faixa)
                if (ZonasCidade.BairroEm(h.position) != b || !VistaCamera.Escondido(h.position)) continue;
                q = h.position; return true;
            }
            q = default; return false;
        }
    }
}
