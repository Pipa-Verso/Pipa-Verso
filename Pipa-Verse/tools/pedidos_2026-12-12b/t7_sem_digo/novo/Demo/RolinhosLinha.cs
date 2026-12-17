using UnityEngine;

namespace PipaVerse.Demo
{
    /// <summary>
    /// 26/11/2026 (t06, Eduardo: "Linha tem que ser SÓ o rolinho de linha"): os itens "Linha nível N" da Reelo Pipas (aba Linhas, bag,
    /// vender, completar) aparecem só como o rolinho de linha do nível — tubo de papelão com a linha enrolada, 6 cm × 9,3 cm —
    /// em vez do carretel com cabos de madeira. Modelos aprovados no Blender: Resources/Pipa/Rolinho_Linha_Nivel1..4
    /// (1 branca, 2 preta, 3 vermelha, 4 dourada; nível acima de 4 usa o 4). Também o carretel novo (Resources/Pipa/Carretel_Novo,
    /// o do vídeo de referência) no lugar da carretilha antiga (carretel_manivela) quando ela aparece com linha instalada.
    /// </summary>
    public static class RolinhosLinha
    {
        /// <summary>Maior nível com rolinho próprio.</summary>
        public const int NivelMax = 4;

        /// <summary>Cor da linha de cada nível, a mesma das texturas rolinho_linha_1..4 aprovadas (sRGB).</summary>
        static readonly Color[] CoresLinha =
        {
            new Color32(190, 190, 184, 255),   // 1 branca
            new Color32(6, 6, 7, 255),         // 2 preta
            new Color32(153, 12, 12, 255),     // 3 vermelha
            new Color32(173, 126, 24, 255),    // 4 dourada
        };

        /// <summary>Item de linha sozinha (não é carretel): "Linha nível N", vender linha, completar linha.</summary>
        public static bool EhRolinho(Catalogo.Item it) => it != null && it.tipo == "linha" && it.eqTipo != "carretel";

        /// <summary>Nível do rolinho (1..4) para o nível da linha (0 ou menos = 1; acima de 4 = 4).</summary>
        public static int NivelRolinho(int nivel) => Mathf.Clamp(nivel, 1, NivelMax);

        /// <summary>Prefab do rolinho do nível (null se o modelo ainda não estiver no projeto).</summary>
        public static GameObject Prefab(int nivel) => Resources.Load<GameObject>("Pipa/Rolinho_Linha_Nivel" + NivelRolinho(nivel));

        /// <summary>
        /// 11/12/2026 (Eduardo, item 17a: "quando pede para completar a linha, o ícone tem que ser só uma linha solta, fora do rolinho,
        /// para diferenciar"): o cartão "Completar linha" mostra só o fio solto, em voltas frouxas (meada), na cor do nível — sem tubo
        /// de papelão. Tubo fino (1,2 mm de raio, 6 lados) ao longo de 4 voltas elípticas de ~6 × 4 cm, cada uma girada e deslocada,
        /// com as duas pontas soltas para fora.
        /// </summary>
        public static GameObject CriarLinhaSolta(int nivel)
        {
            const int VOLTAS = 4, PASSOS = 48, LADOS = 6; const float R = 0.0012f;
            var pts = new System.Collections.Generic.List<Vector3>();
            pts.Add(new Vector3(-0.055f, -0.012f, 0.004f));   // ponta solta de um lado
            for (int v = 0; v < VOLTAS; v++)
            {
                float giro = v * 0.55f, dx = (v - 1.5f) * 0.004f, dz = (v - 1.5f) * 0.0025f;
                float a = 0.030f + 0.002f * (v % 2), b = 0.019f - 0.0015f * (v % 2);
                for (int i = 0; i < PASSOS; i++)
                {
                    float t = (v * PASSOS + i) / (float)PASSOS * Mathf.PI * 2f;
                    var p = new Vector3(a * Mathf.Cos(t), b * Mathf.Sin(t), 0.003f * Mathf.Sin(2f * t + v));
                    pts.Add(Quaternion.Euler(0f, 0f, giro * Mathf.Rad2Deg) * p + new Vector3(dx, 0f, dz));
                }
            }
            pts.Add(new Vector3(0.05f, 0.03f, -0.004f));      // outra ponta solta
            int n = pts.Count;
            var V = new Vector3[n * LADOS]; var Nn = new Vector3[n * LADOS]; var T = new int[(n - 1) * LADOS * 6];
            Vector3 ref0 = Vector3.forward;
            for (int i = 0; i < n; i++)
            {
                var tg = (pts[Mathf.Min(i + 1, n - 1)] - pts[Mathf.Max(i - 1, 0)]).normalized;
                var u = Vector3.Cross(tg, ref0); if (u.sqrMagnitude < 1e-6f) u = Vector3.Cross(tg, Vector3.up); u.Normalize();
                var w = Vector3.Cross(tg, u);
                for (int k = 0; k < LADOS; k++)
                {
                    float ang = k / (float)LADOS * Mathf.PI * 2f; var d = u * Mathf.Cos(ang) + w * Mathf.Sin(ang);
                    V[i * LADOS + k] = pts[i] + d * R; Nn[i * LADOS + k] = d;
                }
            }
            int o = 0;
            for (int i = 0; i < n - 1; i++)
                for (int k = 0; k < LADOS; k++)
                {
                    int a0 = i * LADOS + k, a1 = i * LADOS + (k + 1) % LADOS, b0 = a0 + LADOS, b1 = a1 + LADOS;
                    T[o++] = a0; T[o++] = b0; T[o++] = a1; T[o++] = a1; T[o++] = b0; T[o++] = b1;
                }
            var m = new Mesh { name = "linha_solta" }; m.vertices = V; m.normals = Nn; m.triangles = T; m.RecalculateBounds();
            var g = new GameObject("linha_solta_" + NivelRolinho(nivel));
            g.AddComponent<MeshFilter>().sharedMesh = m;
            g.AddComponent<MeshRenderer>().sharedMaterial = Pipa.MaterialLit(CoresLinha[NivelRolinho(nivel) - 1], 0.35f);
            return g;
        }

        /// <summary>
        /// Instancia o rolinho do nível: raiz vazia com o centro do rolinho na origem e o eixo do tubo no X local (a maior medida da
        /// caixa, 9,3 cm, é o comprimento do tubo — conta feita na caixa do modelo parado na origem, vale para qualquer eixo do import).
        /// Null sem o modelo (quem chama mantém o que já mostrava).
        /// </summary>
        public static GameObject Criar(int nivel)
        {
            var p = Prefab(nivel);
            if (p == null) return null;
            var raiz = new GameObject("rolinho_linha_" + NivelRolinho(nivel));
            var eixo = new GameObject("eixo").transform;
            eixo.SetParent(raiz.transform, false);
            var m = Object.Instantiate(p);
            m.name = p.name;
            m.transform.SetParent(eixo, false);   // raiz e eixo na origem sem giro: mundo = local de eixo
            var rs = m.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return raiz;
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            m.transform.position -= b.center;    // centro do rolinho na origem
            var s = b.size;
            if (s.y > s.x && s.y >= s.z) eixo.localRotation = Quaternion.FromToRotation(Vector3.up, Vector3.right);
            else if (s.z > s.x && s.z > s.y) eixo.localRotation = Quaternion.FromToRotation(Vector3.forward, Vector3.right);
            return raiz;
        }

        /// <summary>
        /// 26/11/2026 (pose aprovada segurar_carretel_novo): põe a peça numa raiz vazia com o centro da caixa na origem e o eixo de giro
        /// no X local, qualquer que seja o giro que o import do FBX deu à raiz do modelo. Carretel: eixo = a MENOR medida da caixa
        /// (15,8 cm contra 22 cm de diâmetro); rolinho: a MAIOR (9,3 cm contra 6 cm). O quadro gravado no Blender
        /// (segurar_carretel_novo_na_mao.json) é o da peça nesse referencial.
        /// </summary>
        public static GameObject NoEixoX(GameObject peca, bool eixoEhMaior)
        {
            if (peca == null) return null;
            var raiz = new GameObject(peca.name + "_eixo");
            var eixo = new GameObject("eixo").transform;
            eixo.SetParent(raiz.transform, false);
            peca.transform.SetParent(eixo, false);
            peca.transform.localPosition = Vector3.zero;
            var rs = peca.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return raiz;
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            peca.transform.position -= b.center;
            var s = b.size;
            int k = eixoEhMaior ? (s.x >= s.y && s.x >= s.z ? 0 : s.y >= s.z ? 1 : 2) : (s.x <= s.y && s.x <= s.z ? 0 : s.y <= s.z ? 1 : 2);
            if (k == 1) eixo.localRotation = Quaternion.FromToRotation(Vector3.up, Vector3.right);
            else if (k == 2) eixo.localRotation = Quaternion.FromToRotation(Vector3.forward, Vector3.right);
            return raiz;
        }

        /// <summary>
        /// Carretel novo (Resources/Pipa/Carretel_Novo, eixo de giro = X local, origem no centro) com a linha enrolada na cor do nível
        /// da linha instalada (material "linha_*"; nível 1 = a branca do modelo). <paramref name="comLinha"/> = false: o carretel vendido
        /// vazio — as submalhas da linha deixam de ser desenhadas (material de recorte total). Null sem o modelo (quem chama usa o de antes).
        /// </summary>
        public static GameObject CriarCarretelNovo(int nivelLinha, bool comLinha = true)
        {
            var p = Resources.Load<GameObject>("Pipa/Carretel_Novo");
            if (p == null) return null;
            var g = Object.Instantiate(p);
            g.name = "carretel_novo";
            if (comLinha) TingirLinhaCarretelNovo(g, nivelLinha);
            else if (!EsconderLinha(g)) { if (Application.isPlaying) Object.Destroy(g); else Object.DestroyImmediate(g); return null; }
            return g;
        }

        static Material matInvisivel;

        /// <summary>
        /// Some com a linha enrolada do carretel novo: a submalha de material "linha*" recebe um material URP Lit com recorte de alfa
        /// (alfa 0, corte 1: nenhum pixel desenhado). As outras submalhas (plástico, borda, rótulo, furo) ficam como no modelo.
        /// False se o shader não existir no build (aí quem chama mostra o carretel vazio antigo).
        /// </summary>
        static bool EsconderLinha(GameObject g)
        {
            if (matInvisivel == null)
            {
                var sh = Shader.Find("Universal Render Pipeline/Lit");
                if (sh == null) return false;
                matInvisivel = new Material(sh) { name = "linha_escondida" };
                matInvisivel.SetFloat("_AlphaClip", 1f);
                matInvisivel.SetFloat("_Cutoff", 1f);
                matInvisivel.EnableKeyword("_ALPHATEST_ON");
                matInvisivel.SetColor("_BaseColor", new Color(1f, 1f, 1f, 0f));
                matInvisivel.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
            }
            foreach (var r in g.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                bool mudou = false;
                for (int i = 0; i < mats.Length; i++)
                    if (mats[i] != null && mats[i].name.StartsWith("linha")) { mats[i] = matInvisivel; mudou = true; }
                if (mudou) r.sharedMaterials = mats;
            }
            return true;
        }

        /// <summary>Linha do carretel novo na cor do rolinho do nível (só as submalhas de material "linha*").</summary>
        public static void TingirLinhaCarretelNovo(GameObject g, int nivelLinha)
        {
            int n = NivelRolinho(nivelLinha);
            if (g == null || n <= 1) return;
            var cor = CoresLinha[n - 1];
            var bloco = new MaterialPropertyBlock();
            foreach (var r in g.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null || !mats[i].name.StartsWith("linha")) continue;
                    r.GetPropertyBlock(bloco, i);
                    bloco.SetColor("_BaseColor", cor); bloco.SetColor("baseColorFactor", cor);
                    r.SetPropertyBlock(bloco, i);
                }
            }
        }
    }
}
