using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.GTA4
{
    /// <summary>
    /// Chuva etapa 4 — pedestres (moradores com agenda). A cada 0,5 s, para quem está a até <see cref="raio"/> m da câmera,
    /// decide o jeito de andar na chuva (sorteio estável por morador, Ambient.dat do GTA IV): ~50 % guarda-chuva, ~30 % gola por
    /// cima da cabeça e ~20 % só apertam o passo. O ChuvaNoNpc de cada um faz a troca sem pop (objeto só fora da vista).
    /// Menos gente na rua: o DiretorPopulacao multiplica a fração de pedestres por ChuvaPopulacao.FatorRua, e o ReguladorPedestres
    /// recolhe o excedente FORA DA VISTA e a mais de 77 m (o mesmo caminho do ciclo do dia). Na tempestade os AbrigosChuva ligam
    /// as vagas sob marquises/toldos e o AmbienteNpc (gancho já existente) leva quem passa perto para o abrigo.
    /// </summary>
    public class ChuvaPedestres : MonoBehaviour
    {
        [Tooltip("Só mexe em quem está a até tantos metros da câmera (longe ninguém vê).")] public float raio = 70f;
        [Range(0, 1)] public float fracaoGuardaChuva = 0.5f;
        [Range(0, 1)] public float fracaoGola = 0.3f;

        /// <summary>Contagem do último passo (teste): guarda-chuva / gola / apressado / sem nada.</summary>
        public static int ComGuardaChuva, ComGola, Apressados;
        float proximo; bool chovia;
        readonly List<ChuvaNoNpc> ativos = new List<ChuvaNoNpc>();

        void Update()
        {
            if (Time.time < proximo) return;
            proximo = Time.time + 0.5f;
            bool chove = ChuvaPopulacao.Chovendo, seco = ChuvaPopulacao.Seco;
            if (chove != chovia) { chovia = chove; Debug.Log($"[Chuva etapa 4] pedestres: {(chove ? "chuva — guarda-chuva / gola / passo apressado" : "parou")} (fator de rua {ChuvaPopulacao.FatorRua:0.00}, animações {(ChuvaNoNpc.Pronto ? "ok" : "FALTANDO: só passo apressado")})"); }
            var olho = VistaCamera.Olho;
            int gc = 0, go = 0, ap = 0;
            // fora do raio: devolve (sai da pose; o objeto some só fora da vista)
            for (int i = ativos.Count - 1; i >= 0; i--)
            {
                var a = ativos[i];
                if (a == null) { ativos.RemoveAt(i); continue; }
                if ((a.transform.position - olho).sqrMagnitude > raio * raio * 1.3f)
                {
                    a.pedido = ChuvaNoNpc.Modo.Nenhum;
                    if (a.Atual == ChuvaNoNpc.Modo.Nenhum && (a.transform.position - olho).sqrMagnitude > (raio + 30f) * (raio + 30f)) { a.enabled = false; ativos.RemoveAt(i); }
                }
            }
            if (!chove && ativos.Count == 0) return;
            foreach (var ag in ControleMorador.Todos())
            {
                if (ag == null || !ag.isActiveAndEnabled && ag.GetComponent<ChuvaNoNpc>() == null) continue;
                if ((ag.transform.position - olho).sqrMagnitude > raio * raio) continue;
                var c = ag.GetComponent<ChuvaNoNpc>();
                if (c == null)
                {
                    if (!chove) continue;
                    c = ag.gameObject.AddComponent<ChuvaNoNpc>();
                }
                if (!c.enabled) c.enabled = true;
                if (!ativos.Contains(c)) ativos.Add(c);
                if (chove) c.pedido = Escolher(ag.gameObject.GetInstanceID());
                else if (seco) { c.pedido = ChuvaNoNpc.Modo.Nenhum; c.largou = false; }
                switch (c.Atual) { case ChuvaNoNpc.Modo.GuardaChuva: gc++; break; case ChuvaNoNpc.Modo.Gola: go++; break; case ChuvaNoNpc.Modo.Apressado: ap++; break; }
            }
            ComGuardaChuva = gc; ComGola = go; Apressados = ap;
        }

        ChuvaNoNpc.Modo Escolher(int id)
        {
            float r = ChuvaPopulacao.Sorteio(id, 7);
            if (r < fracaoGuardaChuva) return ChuvaNoNpc.Modo.GuardaChuva;
            if (r < fracaoGuardaChuva + fracaoGola) return ChuvaNoNpc.Modo.Gola;
            return ChuvaNoNpc.Modo.Apressado;
        }
    }
}
