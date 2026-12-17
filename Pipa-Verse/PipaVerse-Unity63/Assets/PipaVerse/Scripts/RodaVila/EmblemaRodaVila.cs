using System.Collections.Generic;
using PipaVerse.Historia;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// 10/12/2026 (Eduardo: "Tem que inventar o emblema"): o Emblema Da Roda da Vila, prêmio da M06. Um distintivo redondo de lata,
    /// tipo bottom: borda laranja, o céu azul no meio e seis pipinhas em roda (a do jogador, a do Otávio e as da molecada que ele
    /// chamou), cada uma em duas cores (as quatro estampas da Vila da M03, a branca e vermelha da pipa de sempre e a amarela e azul
    /// da rabiola colorida), com as linhas descendo para o mesmo carretel no meio. Atrás, só a lata laranja.
    /// Montado aqui mesmo (sem modelo no projeto) para o ícone da bag e a prévia girando da vitrine (VitrinePrevia.Criar). A frente
    /// fica para -Z (a câmera da vitrine olha para +Z); a vitrine reescala tudo para 1 m.
    /// </summary>
    public static class EmblemaRodaVila
    {
        const float RAIO_RODA = 0.255f, ALTURA_PIPA = 0.17f, LARGURA_PIPA = 0.13f, LARGURA_LINHA = 0.007f;

        public static GameObject Criar()
        {
            var g = new GameObject("emblema_roda_vila");
            var mats = new Dictionary<Color, Material>();
            Material Mat(Color c, float liso = 0.55f, float metal = 0f)
            {
                if (mats.TryGetValue(c, out var m)) return m;
                var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Universal Render Pipeline/Unlit");
                m = new Material(sh) { name = "emblema_" + ColorUtility.ToHtmlStringRGB(c) };
                m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", liso); m.SetFloat("_Metallic", metal);
                mats[c] = m;
                return m;
            }

            // a lata: disco laranja com 8 cm de espessura (diâmetro 1); o céu, um disco fino na frente
            Disco(g.transform, "Lata", 1f, 0.08f, 0f, Mat(new Color(1f, 0.55f, 0.1f), 0.7f, 0.35f));
            Disco(g.transform, "Ceu", 0.84f, 0.01f, -0.045f, Mat(new Color(0.36f, 0.66f, 0.96f), 0.45f));

            // as seis pipinhas em roda, de bico para cima, e as linhas até o carretel do meio
            var cores = new List<(Color cima, Color baixo)>();
            foreach (var e in RodaVila.Estampas) cores.Add((e.cima, e.baixo));
            cores.Add((new Color(0.97f, 0.96f, 0.93f), new Color(0.9f, 0.22f, 0.27f)));
            cores.Add((new Color(1f, 0.82f, 0.25f), new Color(0.2f, 0.55f, 0.95f)));
            var linha = new List<Vector3>();
            for (int i = 0; i < 6; i++)
            {
                float a = (90f + i * 60f) * Mathf.Deg2Rad;
                var c = new Vector3(Mathf.Cos(a) * RAIO_RODA, Mathf.Sin(a) * RAIO_RODA, 0f);
                float h = ALTURA_PIPA * 0.5f, w = LARGURA_PIPA * 0.5f;
                var topo = c + new Vector3(0f, h, 0f); var dir = c + new Vector3(w, h * 0.15f, 0f);
                var esq = c + new Vector3(-w, h * 0.15f, 0f); var pe = c + new Vector3(0f, -h, 0f);
                Malha(g.transform, "Pipa" + i + "_cima", -0.058f, Mat(cores[i].cima), new[] { topo, dir, esq });
                Malha(g.transform, "Pipa" + i + "_baixo", -0.058f, Mat(cores[i].baixo), new[] { esq, dir, pe });
                // a linha sai do cabresto (o meio da pipa) para o carretel, por trás das pipas
                var d = (Vector3.zero - c).normalized; var n = new Vector3(-d.y, d.x, 0f) * LARGURA_LINHA;
                linha.AddRange(new[] { c + n, c - n, -n, c + n, -n, n });
            }
            Malha(g.transform, "Linhas", -0.052f, Mat(new Color(0.16f, 0.16f, 0.2f), 0.2f), linha.ToArray());
            // o carretel do meio
            Disco(g.transform, "Carretel", 0.1f, 0.02f, -0.06f, Mat(new Color(0.97f, 0.96f, 0.93f), 0.6f));
            Disco(g.transform, "Carretel_miolo", 0.045f, 0.022f, -0.061f, Mat(new Color(0.9f, 0.22f, 0.27f), 0.6f));
            return g;
        }

        /// <summary>Disco (cilindro deitado no eixo Z) de <paramref name="diametro"/> e <paramref name="espessura"/>, centrado em z.</summary>
        static void Disco(Transform pai, string nome, float diametro, float espessura, float z, Material m)
        {
            var d = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(d.GetComponent<Collider>());
            d.name = nome;
            d.transform.SetParent(pai, false);
            d.transform.localPosition = new Vector3(0f, 0f, z);
            d.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            d.transform.localScale = new Vector3(diametro, espessura * 0.5f, diametro);
            d.GetComponent<MeshRenderer>().sharedMaterial = m;
        }

        /// <summary>Triângulos no plano z (de 3 em 3 vértices), virados para -Z (a câmera): a ordem de cada um é acertada aqui.</summary>
        static void Malha(Transform pai, string nome, float z, Material m, Vector3[] v)
        {
            var vs = new Vector3[v.Length]; var ns = new Vector3[v.Length]; var ts = new int[v.Length];
            for (int i = 0; i + 2 < v.Length; i += 3)
            {
                Vector3 a = v[i], b = v[i + 1], c = v[i + 2];
                // horário visto de -Z (x para a direita, y para cima): área com sinal negativa
                float area = (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
                if (area > 0f) { var t = b; b = c; c = t; }
                vs[i] = new Vector3(a.x, a.y, z); vs[i + 1] = new Vector3(b.x, b.y, z); vs[i + 2] = new Vector3(c.x, c.y, z);
                ns[i] = ns[i + 1] = ns[i + 2] = Vector3.back;
                ts[i] = i; ts[i + 1] = i + 1; ts[i + 2] = i + 2;
            }
            var mesh = new Mesh { name = nome, vertices = vs, normals = ns, triangles = ts };
            mesh.RecalculateBounds();
            var go = new GameObject(nome, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(pai, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = m;
        }
    }
}
