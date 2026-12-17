using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.GTA4
{
    /// <summary>
    /// TRA-06 / TRA-07 / TRA-04 / TRA-08 / TRA-09 / TRA-10 / TRA-14 (nascer/sumir): os 200 carros do TrafegoCidade viram a
    /// "população lógica"; quantos ficam ACORDADOS em cada bairro segue o #Cars do PopCiclo (curva achatada: 0,76 de madrugada,
    /// 1,0 das 8 às 16 h; com a regra do Eduardo, à noite desce até 12 %). Liga/desliga só FORA DA VISTA e a mais de 80 m
    /// (TRA-14: nascer e sumir fora do frustum, 80–120 m), até 6 por volta — a rua enche/esvazia aos poucos.
    /// Qual carro: o de maior peso do catálogo no bairro e na hora acorda primeiro; van/caminhão de horário comercial dormem
    /// fora das 7–18 h (TRA-09). Viaturas: calcula quantas deveriam rodar (TRA-10, 3–5 %) para a frente de polícia.
    /// Estacionados (TRA-07): cada carro parado que sobrou depois do SoOndeCabe é uma VAGA (TRA-04); a fração ocupada segue o
    /// #prkdcrs (Vila/Laje Nova esvaziam de dia, Centro enche) — sempre fora da vista.
    /// SUBSTITUI a parte de carros do NoiteCidade (ver alteração no relatório: os dois juntos brigam).
    /// </summary>
    public class ReguladorTransito : MonoBehaviour
    {
        public CatalogoVeiculosTransito catalogo;
        public float intervalo = 0.5f;
        public int maxPorVolta = 6;
        public static int Acordados, Vagas, VagasOcupadas, ViaturasDesejadas;    // para teste e para a frente de polícia

        public class Vaga { public Transform carro; public BairroPop bairro; public TrafegoCidade.Trecho faixa; public float s; }
        public readonly List<Vaga> vagas = new List<Vaga>();

        CatalogoVeiculosTransito Cat => catalogo != null ? catalogo : CatalogoVeiculosTransito.Padrao;
        float proximo; bool pronto;
        readonly List<Motorista>[] porBairro = new List<Motorista>[6];
        readonly System.Random rnd = new System.Random(606);
        readonly HashSet<Motorista> excluidos = new HashSet<Motorista>();

        void Awake() { for (int i = 0; i < 6; i++) porBairro[i] = new List<Motorista>(); }

        System.Collections.IEnumerator Start()
        {
            float t = 0f;
            while ((TrafegoCidade.Instancia == null || TrafegoCidade.Instancia.Motoristas.Count == 0) && t < 120f) { t += Time.deltaTime; yield return null; }
            yield return null;
            // 15/10/2026: o aviso olhava só se o NoiteCidade EXISTE — ele existe sempre (bichos da noite), mas desde a alteração 4.1 só
            // mexe nos carros quando o DiretorPopulacao não regula o trânsito (NoiteCidade.Update). Avisa só se os dois mexerem mesmo.
            var dirP = DiretorPopulacao.Instancia;
            if (FindFirstObjectByType<NoiteCidade>() != null && (dirP == null || !dirP.regularTransito))
                Debug.LogWarning("[GTA4/Trânsito] NoiteCidade também liga/desliga carros (DiretorPopulacao.regularTransito desligado): os dois brigam.");
            MapearVagas();
            pronto = true;
            // 06/11/2026 (agente QQ, streaming): vagas dos carros parados que chegam/saem com as cenas de setor
            TrafegoCidade.CarrosProntos += VagasDaCena;
            Mundo.StreamingSetores.CenaMudou += SaiuCena;
        }

        void OnDestroy() { TrafegoCidade.CarrosProntos -= VagasDaCena; Mundo.StreamingSetores.CenaMudou -= SaiuCena; }

        void VagasDaCena(UnityEngine.SceneManagement.Scene s)
        {
            if (this == null) return;
            foreach (var c in TrafegoCidade.CarrosParadosDe(s)) if (c != null && c.gameObject.activeInHierarchy) vagas.Add(NovaVaga(c));
            Vagas = vagas.Count;
        }

        void SaiuCena(string endereco, bool entrou)
        {
            if (entrou || this == null) return;
            vagas.RemoveAll(v => v.carro == null || v.carro.gameObject.scene.name == endereco);
            Vagas = vagas.Count;
        }

        Vaga NovaVaga(Transform c)
        {
            var tr = TrafegoCidade.Instancia;
            var v = new Vaga { carro = c, bairro = ZonasCidade.BairroEm(c.position) };
            float melhor = 15f * 15f;
            foreach (var f in tr.faixas)
                for (int k = 1; k < f.p.Length; k++)
                {
                    var a = f.p[k - 1]; var ab = f.p[k] - a; float L2 = Mathf.Max(1e-4f, ab.sqrMagnitude);
                    float u = Mathf.Clamp01(Vector3.Dot(c.position - a, ab) / L2); var d = a + ab * u - c.position; d.y = 0f;
                    if (d.sqrMagnitude < melhor) { melhor = d.sqrMagnitude; v.faixa = f; v.s = f.s[k - 1] + u * (f.s[k] - f.s[k - 1]); }
                }
            return v;
        }

        /// <summary>TRA-04: carro parado ativo depois do SoOndeCabe = vaga, ligada à faixa mais perto (ramo da faixa para a vaga).</summary>
        void MapearVagas()
        {
            var tr = TrafegoCidade.Instancia;
            foreach (var nome in new[] { "PovoamentoCidade", "ModelosCenario" })
            {
                var raiz = GameObject.Find(nome); if (raiz == null) continue;
                foreach (Transform c in raiz.GetComponentsInChildren<Transform>(false))
                {
                    if (c == null || !c.name.StartsWith("carro_") || (c.parent != null && c.parent.name.StartsWith("carro_"))) continue;
                    var v = new Vaga { carro = c, bairro = ZonasCidade.BairroEm(c.position) };
                    float melhor = 15f * 15f;
                    foreach (var f in tr.faixas)
                        for (int k = 1; k < f.p.Length; k++)
                        {
                            var a = f.p[k - 1]; var ab = f.p[k] - a; float L2 = Mathf.Max(1e-4f, ab.sqrMagnitude);
                            float u = Mathf.Clamp01(Vector3.Dot(c.position - a, ab) / L2); var d = a + ab * u - c.position; d.y = 0f;
                            if (d.sqrMagnitude < melhor) { melhor = d.sqrMagnitude; v.faixa = f; v.s = f.s[k - 1] + u * (f.s[k] - f.s[k - 1]); }
                        }
                    vagas.Add(v);
                }
            }
            Vagas = vagas.Count;
            // 15/10/2026: "0 vagas" não é erro de detecção — o TrafegoCidade.SoOndeCabe desliga todo estacionado que fica a menos de 1,7 m
            // do eixo de uma faixa (no log: "0 ficam, 82 desligados"); sem estacionado ligado não há vaga (e nada parado atrapalhando a rua)
            Debug.Log(vagas.Count > 0 ? $"[GTA4/Trânsito] {vagas.Count} vagas (carros estacionados) mapeadas"
                                      : "[GTA4/Trânsito] 0 vagas: nenhum carro estacionado ficou ligado (o SoOndeCabe desligou os que invadiam faixa) — rua livre para o trânsito");
        }

        void Update()
        {
            if (!pronto || Time.time < proximo) return;
            proximo = Time.time + intervalo;
            var dir = DiretorPopulacao.Instancia; var tr = TrafegoCidade.Instancia;
            if (dir == null || tr == null) return;
            var sp = dir.spawn; float hora = CicloDiaNoite.Hora;
            Carros(dir, tr, sp, hora);
            Estacionados(dir, sp);
        }

        void Carros(DiretorPopulacao dir, TrafegoCidade tr, ParametrosSpawn sp, float hora)
        {
            for (int i = 0; i < 6; i++) porBairro[i].Clear();
            int acordados = 0, perto = 0;
            foreach (var m in tr.Motoristas)
            {
                if (m == null) continue;
                porBairro[(int)ZonasCidade.BairroEm(m.pos)].Add(m);
                if (m.gameObject.activeSelf) { acordados++; if ((m.pos - VistaCamera.Olho).sqrMagnitude < 200f * 200f) perto++; }
            }
            Acordados = acordados;
            ViaturasDesejadas = Mathf.RoundToInt(perto * dir.Linha(dir.BairroCamera).pctViatura / 100f);   // TRA-10
            int mexidos = 0;
            for (int b = 0; b < 6 && mexidos < maxPorVolta; b++)
            {
                var lista = porBairro[b]; if (lista.Count == 0) continue;
                int alvo = Mathf.RoundToInt(lista.Count * dir.FracaoCarros((BairroPop)b));
                int ativos = 0; foreach (var m in lista) if (m.gameObject.activeSelf) ativos++;
                // fora do horário: van/caminhão comercial dorme (mesmo sem passar do alvo)
                foreach (var m in lista)
                {
                    if (mexidos >= maxPorVolta) break;
                    var mod = Cat.De(CatalogoVeiculosTransito.ModeloDoObjeto(m.name));
                    if (m.gameObject.activeSelf && !Cat.NoHorario(mod, hora) && Escondido(m.pos, sp)) { m.gameObject.SetActive(false); ativos--; mexidos++; }
                }
                excluidos.Clear();
                while (ativos != alvo && mexidos < maxPorVolta)
                {
                    bool desligar = ativos > alvo;
                    Motorista escolhido = null; float wEsc = desligar ? float.MaxValue : float.MinValue;
                    foreach (var m in lista)
                    {
                        if (m.gameObject.activeSelf != desligar || !Escondido(m.pos, sp) || excluidos.Contains(m)) continue;
                        var mod = Cat.De(CatalogoVeiculosTransito.ModeloDoObjeto(m.name));
                        float w = Cat.Peso(mod, (BairroPop)b, hora) * (0.75f + 0.5f * (float)rnd.NextDouble());
                        if (!desligar && w <= 0f) continue;
                        if (desligar ? w < wEsc : w > wEsc) { wEsc = w; escolhido = m; }
                    }
                    if (escolhido == null) break;
                    // 15/10/2026 (trânsito v2): religar NO MESMO LUGAR punha o carro dentro de outro, numa fila ou no meio do cruzamento
                    // (o lugar dele ficou ocupado enquanto dormia) — trava na hora. Só religa onde está livre; senão num trecho livre fora da vista.
                    if (!desligar && !tr.PodeAcordarAqui(escolhido) && !tr.Reposicionar(escolhido, true)) { excluidos.Add(escolhido); continue; }
                    escolhido.gameObject.SetActive(!desligar);
                    ativos += desligar ? -1 : 1; mexidos++;
                }
            }
        }

        /// <summary>TRA-14 / POP-12: fora do frustum e a mais de 80 m (ou além de 120 m).</summary>
        static bool Escondido(Vector3 p, ParametrosSpawn sp) => VistaCamera.Escondido(p, sp.carroNasceAlem, sp.carroSomeAlem, 6f);

        void Estacionados(DiretorPopulacao dir, ParametrosSpawn sp)
        {
            int ocupadas = 0, mexidos = 0;
            for (int b = 0; b < 6; b++)
            {
                int total = 0, ativos = 0;
                foreach (var v in vagas) if (v.carro != null && (int)v.bairro == b) { total++; if (v.carro.gameObject.activeSelf) ativos++; }
                if (total == 0) continue;
                int alvo = Mathf.RoundToInt(total * dir.FracaoEstacionados((BairroPop)b));
                foreach (var v in vagas)
                {
                    if (ativos == alvo || mexidos >= maxPorVolta) break;
                    if (v.carro == null || (int)v.bairro != b) continue;
                    bool ligado = v.carro.gameObject.activeSelf;
                    if ((ativos > alvo) != ligado || !Escondido(v.carro.position, sp)) continue;
                    v.carro.gameObject.SetActive(!ligado); ativos += ligado ? -1 : 1; mexidos++;
                }
                ocupadas += ativos;
            }
            VagasOcupadas = ocupadas;
        }
    }
}
