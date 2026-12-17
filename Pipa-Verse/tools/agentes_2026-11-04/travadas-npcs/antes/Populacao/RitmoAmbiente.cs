using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.GTA4
{
    /// <summary>
    /// POP-10: ritmo das animações ambiente do Ambient.dat (SetTiming_Estado): andando (Wander) avalia a cada 8 s;
    /// 10 % param no lugar (2–4 s, olhando a rua) e 30 % andam com algo na mão (celular / bebida — os gestos aprovados).
    /// Só em quem está livre (passeando, fora de grupo, sem conversa) e a até 60 m da câmera (longe ninguém vê).
    /// Chuva (guarda-chuva 50 %, jornal na cabeça 30 %) e lanche/MP3 das 9 às 20 h ficam como gancho: faltam animação e objeto.
    /// </summary>
    public class RitmoAmbiente : MonoBehaviour
    {
        public float intervaloAndando = 8f;          // SetTiming_Wander: 8 s
        [Range(0f, 1f)] public float chanceParar = 0.10f;
        [Range(0f, 1f)] public float chanceObjeto = 0.30f;
        public float raio = 60f;
        /// <summary>Gancho de clima (o projeto ainda não tem chuva).</summary>
        public static bool Chovendo;

        class Estado { public float proximo, fimParada; public bool parado; }
        readonly Dictionary<AgendaNpc, Estado> estados = new Dictionary<AgendaNpc, Estado>();
        readonly System.Random rnd = new System.Random(808);
        readonly List<AgendaNpc> remover = new List<AgendaNpc>();

        void Update()
        {
            float t = Time.time; var olho = VistaCamera.Olho;
            // fim das paradas curtas
            remover.Clear();
            foreach (var kv in estados)
            {
                if (kv.Key == null) { remover.Add(kv.Key); continue; }
                var e = kv.Value;
                if (e.parado && (t >= e.fimParada || !ControleMorador.Livre(kv.Key)))
                {
                    e.parado = false;
                    var nav = kv.Key.GetComponent<NavegacaoNpc>(); if (nav != null) nav.Esperar(false);
                }
            }
            foreach (var k in remover) estados.Remove(k);
            if (Time.frameCount % 10 != 0 || !ControleMorador.GruposFormados) return;   // decisões espalhadas; só depois dos grupos
            foreach (var ag in ControleMorador.Todos())
            {
                if (ag == null || (ag.transform.position - olho).sqrMagnitude > raio * raio) continue;
                if (!estados.TryGetValue(ag, out var e)) { e = new Estado { proximo = t + (float)rnd.NextDouble() * intervaloAndando }; estados[ag] = e; }
                if (e.parado || t < e.proximo) continue;
                e.proximo = t + intervaloAndando;
                if (!ControleMorador.Livre(ag)) continue;
                var gestos = ag.GetComponent<GestosNpc>();
                double x = rnd.NextDouble();
                if (x < chanceParar)
                {
                    // para um pouco (a NavegacaoNpc toca a parada "idle_peso" de quem espera)
                    var nav = ag.GetComponent<NavegacaoNpc>();
                    if (nav != null) { nav.Esperar(true); e.parado = true; e.fimParada = t + 2f + (float)rnd.NextDouble() * 2f; }
                }
                else if (x < chanceParar + chanceObjeto * 0.25 && gestos != null && gestos.Livre)
                {
                    // ~30 % da gente na rua anda com algo na mão: a cada 8 s, 1/4 dessa chance renova o gesto (fica em laço por 6–16 s)
                    var g = rnd.NextDouble() < 0.7 ? GestosNpc.Gesto.Celular : GestosNpc.Gesto.Beber;
                    if (Chovendo) continue;                               // celular só sem chuva (Ambient.dat: !IsRaining)
                    gestos.Tocar(g, g == GestosNpc.Gesto.Beber ? 5.9f : 6f + (float)rnd.NextDouble() * 10f);
                }
            }
        }
    }
}
