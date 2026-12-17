using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PipaVerse
{
    /// <summary>
    /// 23/11/2026 (P06 — Eduardo pela 5ª vez: "engarrafamento enorme" perto da Arena e carros um dentro do outro). Regra dele:
    /// NO MÁXIMO <see cref="Maximo"/> carros no campo de visão do jogador, sempre; nada de carro surgindo à vista; carros sólidos.
    /// Roda no fim do quadro, depois de a câmera do jogo se mexer (ordem 29500: CameraRig/PontosCamera já rodaram; antes do
    /// EspelhoPlanar, 30000) e antes de desenhar. Conta TODOS os carros — trânsito (Motorista), estacionados com modelo
    /// (CarroEstacionado.visual) e os carro_* das cenas de setor — pela caixa de cada um contra o frustum da Camera.main (até o
    /// farClipPlane: conta até o carro minúsculo lá longe, a conta é a mais rígida).
    ///  • quem já está sendo visto continua (nunca some na frente do jogador);
    ///  • quem ENTRA no quadro só é admitido se ainda há vaga (&lt; Maximo), se não acabou de aparecer (ligado/teleportado neste quadro)
    ///    e se não está encostado/dentro de outro carro; senão é escondido ANTES de ser desenhado — o jogador nunca o vê;
    ///  • escondido do trânsito: quando sai do quadro, volta num trecho livre fora da vista (TrafegoCidade.Reposicionar); estacionado
    ///    escondido volta no mesmo lugar quando sai do quadro.
    /// Contadores públicos para a medição (tools/pedidos_2026-11-23/p06_transito).
    /// </summary>
    [DefaultExecutionOrder(29500)]
    public class OrcamentoVistaCarros : MonoBehaviour
    {
        /// <summary>Máximo de carros no campo de visão (regra do Eduardo, 23/11/2026).</summary>
        public static int Maximo = 6;
        /// <summary>Medição: carros no quadro agora; escondidos por falta de vaga, por terem surgido à vista, por estarem dentro de outro; religados.</summary>
        public static int NaVista, MaxNaVista, OcultosVaga, OcultosSurgiu, OcultosSobreposto, Religados;

        enum Tipo { Transito, Estacionado, Cena }
        struct Item { public GameObject go; public Tipo tipo; public Motorista m; public Transform lugar; }
        class Est { public bool vendo, meu; public int quadroAtivo = -10; public Vector3 ultPos; public Bounds caixa; public float proxCaixa; public Renderer[] rends; public float proxRends; }

        readonly Dictionary<int, Est> estados = new Dictionary<int, Est>();
        readonly List<Item> itens = new List<Item>(), ativos = new List<Item>(), escondidos = new List<Item>();
        readonly List<(Item it, float d2, bool surgiu)> novos = new List<(Item, float, bool)>();
        readonly List<Transform> carrosCena = new List<Transform>();
        readonly Plane[] planos = new Plane[6];
        TrafegoCidade tr; float t0, proxEstac, proxReligar;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Zerar() { NaVista = MaxNaVista = OcultosVaga = OcultosSurgiu = OcultosSobreposto = Religados = 0; }

        void Start()
        {
            tr = GetComponent<TrafegoCidade>(); t0 = Time.time;
            TrafegoCidade.CarrosProntos += CenaPronta;
            // cenas de setor já carregadas antes de este componente nascer
            for (int i = 0; i < SceneManager.sceneCount; i++) CenaPronta(SceneManager.GetSceneAt(i));
        }

        void OnDestroy() { TrafegoCidade.CarrosProntos -= CenaPronta; }

        void CenaPronta(Scene s)
        {
            if (this == null) return;
            foreach (var c in TrafegoCidade.CarrosParadosDe(s)) if (c != null && !carrosCena.Contains(c)) carrosCena.Add(c);
        }

        Est De(GameObject g)
        {
            int id = g.GetInstanceID();
            if (!estados.TryGetValue(id, out var e)) { e = new Est(); estados[id] = e; }
            return e;
        }

        void Juntar()
        {
            itens.Clear();
            if (tr != null)
                foreach (var m in tr.Motoristas) if (m != null) itens.Add(new Item { go = m.gameObject, tipo = Tipo.Transito, m = m });
            if (Time.unscaledTime >= proxEstac) { proxEstac = Time.unscaledTime + 1f; carrosCena.RemoveAll(c => c == null); }
            // 23/11 (P06, Play final 1): a lista era refeita a cada 1 s e o modelo posto nesse intervalo era desenhado sem ser contado
            // (vista medida 7). Agora a lista do EstacionadosPerto, a cada quadro.
            foreach (var c in EstacionadosPerto.LugaresAtuais) if (c != null && c.visual != null) itens.Add(new Item { go = c.visual, tipo = Tipo.Estacionado, lugar = c.transform });
            foreach (var c in carrosCena) if (c != null && c.GetComponent<CarroEstacionado>() == null) itens.Add(new Item { go = c.gameObject, tipo = Tipo.Cena, lugar = c });
        }

        /// <summary>Caixa do mundo do carro (folgada: conta antes de entrar no quadro).</summary>
        Bounds Caixa(in Item it, Est e)
        {
            // 23/11 (P06, Play "depois" 1): a caixa em volta de Motorista.pos deixou passar carro na beira do quadro (o modelo fica
            // deslocado do ponto da faixa) — vista medida 7. Agora: a soma dos Renderers ligados do carro, a mesma caixa que a câmera usa.
            if (it.go.activeInHierarchy)
            {
                if (e.rends == null || Time.unscaledTime >= e.proxRends) { e.rends = it.go.GetComponentsInChildren<Renderer>(); e.proxRends = Time.unscaledTime + 3f; }
                bool tem = false; var bb = default(Bounds);
                foreach (var r in e.rends)
                {
                    if (r == null || !r.enabled || r is ParticleSystemRenderer || r is LineRenderer) continue;
                    if (tem) bb.Encapsulate(r.bounds); else { bb = r.bounds; tem = true; }
                }
                if (tem) { bb.Expand(0.5f); return bb; }
            }
            if (it.tipo == Tipo.Transito)
            {
                float hl = it.m.MeioComprimento + 1.5f;
                return new Bounds(it.m.pos + Vector3.up * 1.3f, new Vector3(2f * hl, 3.2f, 2f * hl));
            }
            // parados: a caixa muda só quando o lugar muda (vaga, meio-fio) — refeita a cada 2 s
            if (Time.unscaledTime >= e.proxCaixa)
            {
                e.proxCaixa = Time.unscaledTime + 2f;
                if (!CarroEstacionado.Limites(it.lugar, out e.caixa)) e.caixa = new Bounds(it.lugar.position + Vector3.up, new Vector3(5f, 2.5f, 5f));
                e.caixa.Expand(0.6f);
            }
            return e.caixa;
        }

        static Vector3 Pos(in Item it) => it.tipo == Tipo.Transito ? it.m.pos : it.lugar.position;

        /// <summary>Caixa 2D (planta) do carro, para "um dentro do outro".</summary>
        static bool Caixa2D(in Item it, out VagasEstacionados.Caixa cx)
        {
            if (it.tipo == Tipo.Transito)
            {
                var f = new Vector2(it.m.frenteV.x, it.m.frenteV.z); if (f.sqrMagnitude < 1e-6f) f = Vector2.up;
                cx = new VagasEstacionados.Caixa { c = new Vector2(it.m.pos.x, it.m.pos.z), u = f.normalized, hl = it.m.MeioComprimento, hw = it.m.MeiaLargura };
                return true;
            }
            return VagasEstacionados.CaixaDe(it.lugar, out cx);
        }

        bool DentroDeOutro(in Item it)
        {
            if (!Caixa2D(it, out var a)) return false;
            var p = Pos(it);
            foreach (var o in ativos)
            {
                if (o.go == it.go) continue;
                var q = Pos(o); if ((q - p).sqrMagnitude > 15f * 15f || Mathf.Abs(q.y - p.y) > 3f) continue;
                if (Caixa2D(o, out var b) && VagasEstacionados.Cruzam(a, b, 0f, 0f)) return true;
            }
            return false;
        }

        static bool DoJogador(in Item it)
        {
            if (it.m != null && !it.m.enabled) return true;          // carro que o jogador tomou (o Motorista desliga)
            var j = Jogador.Atual;
            return j != null && j.transform.IsChildOf(it.go.transform);
        }

        void LateUpdate()
        {
            var cam = Camera.main; if (cam == null) return;
            GeometryUtility.CalculateFrustumPlanes(cam, planos);
            var olho = cam.transform.position; float far2 = cam.farClipPlane * cam.farClipPlane;
            int q = Time.frameCount;
            // debaixo da tela de carregamento (trânsito montando) nada "surge": é a primeira arrumação
            bool inicio = TrafegoCidade.Montando || Time.time - t0 < 1f;
            Juntar();
            ativos.Clear(); novos.Clear(); escondidos.Clear();
            int naVista = 0;
            foreach (var it in itens)
            {
                var e = De(it.go);
                if (!it.go.activeInHierarchy)
                {
                    if (e.meu && !it.go.activeSelf) escondidos.Add(it);
                    e.vendo = false; continue;
                }
                e.meu = false;
                var b = Caixa(it, e);
                bool dentro = (b.center - olho).sqrMagnitude < far2 && GeometryUtility.TestPlanesAABB(planos, b);
                var p = Pos(it);
                bool surgiu = !inicio && (e.quadroAtivo != q - 1 || (p - e.ultPos).sqrMagnitude > 8f * 8f);
                e.quadroAtivo = q; e.ultPos = p;
                ativos.Add(it);
                if (!dentro) { e.vendo = false; continue; }
                if (e.vendo) { naVista++; continue; }
                novos.Add((it, (p - olho).sqrMagnitude, surgiu));
            }
            // quem entra no quadro: do mais perto para o mais longe, enquanto houver vaga
            novos.Sort((x, y) => x.d2.CompareTo(y.d2));
            foreach (var n in novos)
            {
                var e = De(n.it.go);
                if (DoJogador(n.it)) { e.vendo = true; naVista++; continue; }
                if (n.surgiu) { Esconder(n.it, e); OcultosSurgiu++; continue; }
                if (naVista >= Maximo) { Esconder(n.it, e); OcultosVaga++; continue; }
                if (DentroDeOutro(n.it)) { Esconder(n.it, e); OcultosSobreposto++; continue; }
                e.vendo = true; naVista++;
            }
            NaVista = naVista; if (naVista > MaxNaVista) MaxNaVista = naVista;
            if (Time.unscaledTime >= proxReligar) { proxReligar = Time.unscaledTime + 0.25f; Religar(olho, far2); }
        }

        void Esconder(in Item it, Est e)
        {
            var g = it.go;
            g.SetActive(false); e.meu = true; e.vendo = false;
            ativos.RemoveAll(x => x.go == g);
        }

        /// <summary>Escondidos que já saíram do quadro voltam: o do trânsito num trecho livre fora da vista; o parado no lugar dele.</summary>
        void Religar(Vector3 olho, float far2)
        {
            int feitos = 0;
            foreach (var it in escondidos)
            {
                if (feitos >= 3) break;
                var e = De(it.go);
                if (it.tipo == Tipo.Transito)
                {
                    if (tr == null || !tr.Reposicionar(it.m, true)) continue;      // Reposicionar: fora do quadro, ≥ 80 m, trecho livre
                }
                else
                {
                    e.proxCaixa = 0f; var b = Caixa(it, e);
                    if ((b.center - olho).sqrMagnitude < far2 && GeometryUtility.TestPlanesAABB(planos, b)) continue;   // ainda no quadro
                    if (it.tipo == Tipo.Estacionado)
                    {
                        var ce = it.lugar != null ? it.lugar.GetComponent<CarroEstacionado>() : null;
                        if (ce == null || ce.visual != it.go) continue;               // o EstacionadosPerto já devolveu o modelo ao pool
                    }
                }
                // quadroAtivo antigo: se no próximo quadro ele já estiver no quadro da câmera, conta como "surgiu" e é escondido de novo
                it.go.SetActive(true); e.meu = false; e.vendo = false; e.quadroAtivo = -10; e.ultPos = Pos(it);
                Religados++; feitos++;
            }
        }
    }
}
