using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.Demo
{
    /// <summary>
    /// Coisas com que o jogador interage apertando E perto: o Digo, as portas
    /// das lojas e os colecionáveis no chão (carretel, rabiola). O jogo mostra
    /// "E · <rótulo>" quando o mais próximo está ao alcance.
    /// </summary>
    public class Interativo : MonoBehaviour
    {
        public string rotulo = "Interagir";
        public float alcance = 2.6f;
        public bool ativo = true;
        public System.Action aoInteragir;
        /// <summary>20/10/2026 (60 fps): todos os Interativo ativos — as buscas de todo quadro usam esta lista em vez de FindObjectsByType.</summary>
        public static readonly System.Collections.Generic.List<Interativo> Todos = new System.Collections.Generic.List<Interativo>();
        void OnEnable() { if (!Todos.Contains(this)) Todos.Add(this); }
        void OnDisable() { Todos.Remove(this); }
    }

    public static class Interativos
    {
        public static Interativo Criar(string nome, Vector3 pos, string rotulo, float alcance, System.Action ao)
        {
            var go = new GameObject($"interativo_{nome}");
            go.transform.position = pos;
            var i = go.AddComponent<Interativo>();
            i.rotulo = rotulo;
            i.alcance = alcance;
            i.aoInteragir = ao;
            return i;
        }

        /// <summary>Colecionável: carretel de linha (cilindro com linha enrolada) ou rabiola (fita com laços).</summary>
        public static Interativo Colecionavel(string id, Vector3 pos, System.Action<string> aoPegar)
        {
            var go = new GameObject($"colecionavel_{id}");
            go.transform.position = pos;
            if (id.StartsWith("linha"))
            {
                var c = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Object.Destroy(c.GetComponent<Collider>());
                c.transform.SetParent(go.transform, false);
                c.transform.localScale = new Vector3(0.18f, 0.06f, 0.18f);
                c.transform.localPosition = new Vector3(0, 0.06f, 0);
                c.transform.localRotation = Quaternion.Euler(90, 0, 0);
                c.GetComponent<MeshRenderer>().material = Pipa.MaterialLit(new Color(0.95f, 0.9f, 0.8f), 0.3f);
                var miolo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Object.Destroy(miolo.GetComponent<Collider>());
                miolo.transform.SetParent(go.transform, false);
                miolo.transform.localScale = new Vector3(0.08f, 0.09f, 0.08f);
                miolo.transform.localPosition = new Vector3(0, 0.06f, 0);
                miolo.transform.localRotation = Quaternion.Euler(90, 0, 0);
                miolo.GetComponent<MeshRenderer>().material = Pipa.MaterialLit(new Color(0.55f, 0.35f, 0.2f), 0.3f);
            }
            else if (PipaVerse.RabiolaFitas.Disponivel)
            {
                // 26/11/2026 (T05, Eduardo: "todas as rabiolas do jogo"): a rabiola de FITAS deitada em curva no chão (o mesmo caminho dos
                // laços de antes), com as fitas deitadas ao longo do fio e a franja achatada (nada entra no chão)
                var rf = PipaVerse.RabiolaFitas.Criar(go.transform, new Color(1f, 0.82f, 0.4f), 1.5f);
                var caminho = new List<Vector3>();
                for (int i = 0; i < 6; i++) caminho.Add(new Vector3(Mathf.Sin(i * 1.3f) * 0.12f, 0.025f, i * 0.16f - 0.4f));
                rf.Cores(new Color(1f, 0.82f, 0.4f), new Color(0.9f, 0.22f, 0.27f));
                rf.Fixar(caminho, PipaVerse.RabiolaFitas.DirecaoFitas.Tangente, 0.15f);
            }
            else
            {
                // 17/10/2026: tiras de sacola realistas (as da pipa aprovada), deitadas em curva no chão
                var matA = PipaVerse.Rabiola.MaterialLaco(new Color(1f, 0.82f, 0.4f));
                var matB = PipaVerse.Rabiola.MaterialLaco(new Color(0.9f, 0.22f, 0.27f));
                var tira = PipaVerse.Rabiola.MalhaLaco();
                for (int i = 0; i < 6; i++)
                {
                    var b = new GameObject("laco", typeof(MeshFilter), typeof(MeshRenderer));
                    b.transform.SetParent(go.transform, false);
                    b.transform.localScale = Vector3.one * 0.55f;
                    b.transform.localPosition = new Vector3(Mathf.Sin(i * 1.3f) * 0.12f, 0.02f, i * 0.16f - 0.4f);
                    b.transform.localRotation = Quaternion.Euler(0, i * 25f, 0) * Quaternion.Euler(90f, 0f, 0f);
                    b.GetComponent<MeshFilter>().sharedMesh = tira;
                    b.GetComponent<MeshRenderer>().sharedMaterial = i % 2 == 0 ? matA : matB;
                }
            }
            var brilho = go.AddComponent<Flutua>();
            var it = go.AddComponent<Interativo>();
            it.rotulo = id.StartsWith("linha") ? "pegar o carretel de linha" : "pegar a rabiola";
            it.alcance = 2.2f;
            it.aoInteragir = () =>
            {
                aoPegar(id);
                Object.Destroy(go);
            };
            _ = brilho;
            return it;
        }

        /// <summary>Encontra o interativo mais próximo ao alcance.</summary>
        public static Interativo MaisProximo(Vector3 p)
        {
            Interativo melhor = null;
            float md = float.MaxValue;
            foreach (var i in Interativo.Todos)
            {
                if (!i.ativo) continue;
                float d = Vector3.Distance(i.transform.position, p);
                if (d < i.alcance && d < md) { md = d; melhor = i; }
            }
            return melhor;
        }

        /// <summary>
        /// 11/11/2026 (item 9, quarto do Prólogo: o espelho fica a 0,27 m da mesa do caderno): entre os que estão ao alcance, vence
        /// o que o jogador está olhando — nota = distância + <paramref name="pesoAngulo"/> × (1 − cos do ângulo entre a frente do
        /// jogador e a direção do ponto), no chão. De frente para o caderno ganha o caderno; de frente para o espelho, o espelho.
        /// </summary>
        public static Interativo MaisProximoOlhando(Vector3 p, Vector3 frente, float pesoAngulo)
        {
            Interativo melhor = null;
            float mn = float.MaxValue;
            var f = new Vector2(frente.x, frente.z);
            bool temFrente = f.sqrMagnitude > 1e-4f; if (temFrente) f.Normalize();
            foreach (var i in Interativo.Todos)
            {
                if (!i.ativo) continue;
                float d = Vector3.Distance(i.transform.position, p);
                if (d >= i.alcance) continue;
                var dir = new Vector2(i.transform.position.x - p.x, i.transform.position.z - p.z);
                float cos = temFrente && dir.sqrMagnitude > 1e-4f ? Vector2.Dot(f, dir.normalized) : 1f;
                float nota = d + pesoAngulo * (1f - cos);
                if (nota < mn) { mn = nota; melhor = i; }
            }
            return melhor;
        }
    }

    /// <summary>Colecionável girando e subindo/descendo de leve, para chamar atenção.</summary>
    public class Flutua : MonoBehaviour
    {
        float y0;
        void Start() => y0 = transform.position.y;
        void Update()
        {
            transform.position = new Vector3(transform.position.x, y0 + Mathf.Sin(Time.time * 2f) * 0.05f, transform.position.z);
            transform.Rotate(0, 40f * Time.deltaTime, 0);
        }
    }

}

