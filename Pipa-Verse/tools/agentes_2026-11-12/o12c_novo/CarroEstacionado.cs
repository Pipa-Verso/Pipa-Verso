using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// 12/11/2026 (o12c, otimização; TT mediu 706 MB sempre vivos com os 13 modelos de Resources/Povoamento/Carros): lugar de um
    /// carro estacionado do <see cref="PovoarCidade"/>. O objeto <c>carro_&lt;bairro&gt;_&lt;n&gt;</c> continua existindo com a mesma posição e
    /// giro de antes (o TrafegoCidade, o ReguladorTransito e o GerenteCenarios o acham pelo nome), mas sem malha: o modelo só é carregado e
    /// posto dentro dele pelo <see cref="EstacionadosPerto"/> quando o jogador chega perto, e sai quando ele se afasta.
    /// As medidas de cada modelo vêm de <c>Resources/Povoamento/carros_medidas.json</c> (tools/ue/rs/o12c_medidas.cs), então a caixa do
    /// carro (<see cref="Limites"/>) é a mesma que os Renderers dariam, com ou sem o modelo carregado.
    /// </summary>
    public class CarroEstacionado : MonoBehaviour
    {
        /// <summary>Nome do prefab em Resources/Povoamento/Carros.</summary>
        public string modelo;
        /// <summary>Modelo posto agora (null = só o lugar).</summary>
        [System.NonSerialized] public GameObject visual;

        /// <summary>
        /// Caixa do carro no mundo (AABB de cada peça, como o Renderer.bounds, somadas). Lugar de estacionado: pelas medidas do modelo;
        /// qualquer outro carro: pelos Renderers ativos (como antes). false = sem nada para medir.
        /// </summary>
        public static bool Limites(Transform c, out Bounds b)
        {
            var ce = c.GetComponent<CarroEstacionado>();
            var md = ce != null ? MedidasCarros.De(ce.modelo) : null;
            if (md != null && md.pecas != null && md.pecas.Length > 0) { b = LimitesEm(md, c.localToWorldMatrix); return true; }
            var rs = c.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) { b = default; return false; }
            b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            return true;
        }

        /// <summary>Caixa do mundo do modelo <paramref name="md"/> posto com a matriz <paramref name="M"/> (a do lugar).</summary>
        public static Bounds LimitesEm(MedidasCarros.Modelo md, Matrix4x4 M)
        {
            bool primeiro = true; var b = default(Bounds);
            foreach (var p in md.pecas)
            {
                var m = M * p.rel; var cen = m.MultiplyPoint3x4(p.centro); var e = p.ext;
                var ew = new Vector3(Mathf.Abs(m.m00) * e.x + Mathf.Abs(m.m01) * e.y + Mathf.Abs(m.m02) * e.z,
                                     Mathf.Abs(m.m10) * e.x + Mathf.Abs(m.m11) * e.y + Mathf.Abs(m.m12) * e.z,
                                     Mathf.Abs(m.m20) * e.x + Mathf.Abs(m.m21) * e.y + Mathf.Abs(m.m22) * e.z);
                var bp = new Bounds(cen, ew * 2f);
                if (primeiro) { b = bp; primeiro = false; } else b.Encapsulate(bp);
            }
            return b;
        }

        /// <summary>13/11 (o12c): o lugar ficou sem vaga fora das faixas até agora — o EstacionadosPerto procura a vaga quando o
        /// jogador chega perto (com o cenário de lá carregado); até lá não tem modelo nem NavMeshObstacle ligado.</summary>
        [System.NonSerialized] public bool precisaVaga;

        /// <summary>Marca o lugar para procurar vaga (TrafegoCidade.TirarEstacionadosDasFaixas/SoOndeCabe, no lugar de apagar/desligar).</summary>
        public void PrecisaVaga()
        {
            precisaVaga = true;
            var ob = GetComponent<UnityEngine.AI.NavMeshObstacle>(); if (ob != null) ob.enabled = false;
        }
    }

    /// <summary>Medidas dos modelos de carro estacionado (Resources/Povoamento/carros_medidas.json), lidas uma vez, sem carregar modelo.</summary>
    public static class MedidasCarros
    {
        public class Peca { public Matrix4x4 rel; public Vector3 centro, ext; }
        public class Modelo { public string nome; public float comprimento, largura; public bool aoLongoDeX; public Peca[] pecas; }

        [System.Serializable] class PecaJ { public float[] m, c, e; }
        [System.Serializable] class ModeloJ { public string nome; public float comprimento, largura; public bool aoLongoDeX; public float[] escala; public PecaJ[] pecas; }
        [System.Serializable] class ListaJ { public ModeloJ[] modelos; }

        static List<Modelo> todos;
        static readonly Dictionary<string, Modelo> porNome = new Dictionary<string, Modelo>();

        /// <summary>Os modelos na ordem do arquivo (a mesma do Resources.LoadAll de antes: o sorteio dos carros sai igual). Vazio = sem arquivo.</summary>
        public static List<Modelo> Todos
        {
            get
            {
                if (todos != null) return todos;
                todos = new List<Modelo>(); porNome.Clear();
                var ta = Resources.Load<TextAsset>("Povoamento/carros_medidas");
                if (ta == null) return todos;
                var l = JsonUtility.FromJson<ListaJ>(ta.text);
                Resources.UnloadAsset(ta);
                if (l?.modelos == null) return todos;
                foreach (var mj in l.modelos)
                {
                    var md = new Modelo { nome = mj.nome, comprimento = mj.comprimento, largura = mj.largura, aoLongoDeX = mj.aoLongoDeX };
                    var ps = new List<Peca>();
                    if (mj.pecas != null)
                        foreach (var pj in mj.pecas)
                        {
                            if (pj.m == null || pj.m.Length != 16 || pj.c == null || pj.e == null) continue;
                            var M = new Matrix4x4(); for (int i = 0; i < 16; i++) M[i] = pj.m[i];
                            ps.Add(new Peca { rel = M, centro = new Vector3(pj.c[0], pj.c[1], pj.c[2]), ext = new Vector3(pj.e[0], pj.e[1], pj.e[2]) });
                        }
                    md.pecas = ps.ToArray();
                    todos.Add(md); porNome[md.nome] = md;
                }
                return todos;
            }
        }

        public static Modelo De(string nome)
        {
            if (string.IsNullOrEmpty(nome)) return null;
            if (todos == null) { var _ = Todos; }
            return porNome.TryGetValue(nome, out var m) ? m : null;
        }
    }
}
