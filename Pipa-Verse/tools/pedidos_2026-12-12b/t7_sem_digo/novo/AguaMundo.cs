using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Superfície das águas do mapa (lago e riacho da Reelo City), lida das próprias malhas visíveis
    /// (<c>Lago_agua</c>, <c>Riacho_agua</c>) sem colisor: nada muda para o chão, a câmera ou o IK dos pés.
    /// <see cref="Nivel"/> devolve a altura da água num ponto (ou null fora d'água), por busca numa grade de 4 m.
    /// </summary>
    public static class AguaMundo
    {
        static readonly string[] Nomes = { "Lago_agua", "Riacho_agua" };
        const float CEL = 4f;
        static Dictionary<Vector2Int, List<int>> grade;
        static List<Vector3> tri;           // 3 vértices (mundo) por triângulo
        static int cenaCarregada = -1;

        /// <summary>
        /// 05/11/2026 (agente P, sobras depois de sair da cidade): a grade e os ~150 mil vértices do lago/riacho ficavam vivos no menu
        /// (<c>AguaMundo.tri</c>, ~1,8 MB + listas da grade). Ao sair são soltos; o próximo <see cref="Nivel"/> na cidade monta de novo.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void RegistrarSoltar() => CargaCidade.AoSair("AguaMundo", () => { grade = null; tri = null; alturaDados = null; cenaCarregada = -1; pedida = false; });

        // ------------------------------------------------------------ 06/11/2026 (agente WW): água pelos dados do pipeline
        // O lago e o riacho eram procurados pelo nome na partida (prendiam a malha no núcleo e exigiam Read/Write). O pipeline das
        // cenas de setor mede a superfície (DadosSetoresCidade.aguas, grade de CEL_DADOS m) e aqui ela é lida sem a malha.
        // Sem pacote (projeto do editor) continua lendo a malha, como antes.

        /// <summary>Lado da célula da grade medida no pipeline (m).</summary>
        public const float CEL_DADOS = 1f;
        static Dictionary<Vector2Int, float> alturaDados;

        /// <summary>Nome de malha de água (Lago_agua, Riacho_agua).</summary>
        public static bool EhAgua(string nome) => System.Array.IndexOf(Nomes, nome) >= 0;

        /// <summary>Pipeline (DadosSetoresCidade.Coleta): superfície da malha em grade de <see cref="CEL_DADOS"/> m (a maior altura por célula).</summary>
        public static Mundo.AguaSetor Rasterizar(MeshFilter mf)
        {
            var m = mf != null ? mf.sharedMesh : null; if (m == null) return null;
            var v = m.vertices; var t = m.triangles; var W = mf.transform.localToWorldMatrix;
            var alt = new Dictionary<Vector2Int, float>();
            void Por(Vector2Int k, float y) { if (!alt.TryGetValue(k, out var y0) || y > y0) alt[k] = y; }
            Vector2Int K(float x, float z) => new Vector2Int(Mathf.FloorToInt(x / CEL_DADOS), Mathf.FloorToInt(z / CEL_DADOS));
            for (int i = 0; i + 2 < t.Length; i += 3)
            {
                Vector3 a = W.MultiplyPoint3x4(v[t[i]]), b = W.MultiplyPoint3x4(v[t[i + 1]]), c = W.MultiplyPoint3x4(v[t[i + 2]]);
                // o centro de cada célula coberta; e as células dos vértices (triângulo fino que não cobre nenhum centro)
                var k0 = K(Mathf.Min(a.x, Mathf.Min(b.x, c.x)), Mathf.Min(a.z, Mathf.Min(b.z, c.z)));
                var k1 = K(Mathf.Max(a.x, Mathf.Max(b.x, c.x)), Mathf.Max(a.z, Mathf.Max(b.z, c.z)));
                for (int x = k0.x; x <= k1.x; x++)
                    for (int z = k0.y; z <= k1.y; z++)
                        if (Altura(a, b, c, (x + 0.5f) * CEL_DADOS, (z + 0.5f) * CEL_DADOS, out var y)) Por(new Vector2Int(x, z), y);
                Por(K(a.x, a.z), a.y); Por(K(b.x, b.z), b.y); Por(K(c.x, c.z), c.y);
            }
            var r = new Mundo.AguaSetor { nome = mf.name, cel = CEL_DADOS, cx = new int[alt.Count], cz = new int[alt.Count], y = new float[alt.Count] };
            int n = 0; foreach (var kv in alt) { r.cx[n] = kv.Key.x; r.cz[n] = kv.Key.y; r.y[n] = kv.Value; n++; }
            return r;
        }

        /// <summary>Altura do plano do triângulo em (x, z), se o ponto está dentro dele.</summary>
        static bool Altura(Vector3 a, Vector3 b, Vector3 c, float px, float pz, out float y)
        {
            y = 0f;
            float d = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z);
            if (Mathf.Abs(d) < 1e-8f) return false;
            float u = ((b.z - c.z) * (px - c.x) + (c.x - b.x) * (pz - c.z)) / d;
            float w = ((c.z - a.z) * (px - c.x) + (a.x - c.x) * (pz - c.z)) / d;
            if (u < -1e-4f || w < -1e-4f || u + w > 1.0001f) return false;
            y = a.y * u + b.y * w + c.y * (1 - u - w);
            return true;
        }

        /// <summary>Monta a grade pelos dados do pacote (true) — sem pacote ou sem águas medidas, false (lê a malha).</summary>
        static bool MontarDados()
        {
            var d = Mundo.DadosSetoresCidade.Atual;
            if (d == null || d.aguas == null || d.aguas.Length == 0) { alturaDados = null; return false; }
            alturaDados = new Dictionary<Vector2Int, float>();
            foreach (var a in d.aguas)
            {
                if (a == null || a.cx == null || a.cz == null || a.y == null) continue;
                int n = Mathf.Min(a.cx.Length, Mathf.Min(a.cz.Length, a.y.Length));
                for (int i = 0; i < n; i++)
                {
                    var k = new Vector2Int(a.cx[i], a.cz[i]);
                    if (!alturaDados.TryGetValue(k, out var y0) || a.y[i] > y0) alturaDados[k] = a.y[i];
                }
            }
            return true;
        }

        /// <summary>05/11/2026 (agente FF): a grade da água desta carga da cidade já está montada.</summary>
        public static bool Montada => grade != null && cenaCarregada == UnityEngine.SceneManagement.SceneManager.GetActiveScene().handle;

        /// <summary>05/11/2026 (agente FF): monta a grade agora, se ainda não estiver (trabalho da FilaCarga na tela de carregamento).</summary>
        public static void Preparar() { pedida = false; if (!Montada) Montar(); }

        static bool pedida;
        /// <summary>
        /// 05/11/2026 (agente FF): true = ainda não dá para perguntar o nível sem montar a grade no meio de um quadro pesado (tela de
        /// carregamento com a FilaCarga trabalhando); a grade é pedida na fila e quem chamou pula este quadro.
        /// </summary>
        public static bool EsperarFila()
        {
            if (Montada || FilaCarga.Vazia) return false;
            if (!pedida) { pedida = true; FilaCarga.Pedir(null, "AguaMundo.Preparar", Preparar); }
            return true;
        }

        static void Montar()
        {
            grade = new Dictionary<Vector2Int, List<int>>(); tri = new List<Vector3>();
            // 06/11/2026 (agente WW): com a superfície no pacote, não procura a malha pelo nome
            if (MontarDados()) { cenaCarregada = UnityEngine.SceneManagement.SceneManager.GetActiveScene().handle; return; }
            foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (System.Array.IndexOf(Nomes, mf.name) < 0 || mf.sharedMesh == null) continue;
                var m = mf.sharedMesh; var v = m.vertices; var t = m.triangles; var W = mf.transform.localToWorldMatrix;
                for (int i = 0; i < t.Length; i += 3)
                {
                    Vector3 a = W.MultiplyPoint3x4(v[t[i]]), b = W.MultiplyPoint3x4(v[t[i + 1]]), c = W.MultiplyPoint3x4(v[t[i + 2]]);
                    int id = tri.Count / 3; tri.Add(a); tri.Add(b); tri.Add(c);
                    int x0 = Mathf.FloorToInt(Mathf.Min(a.x, Mathf.Min(b.x, c.x)) / CEL), x1 = Mathf.FloorToInt(Mathf.Max(a.x, Mathf.Max(b.x, c.x)) / CEL);
                    int z0 = Mathf.FloorToInt(Mathf.Min(a.z, Mathf.Min(b.z, c.z)) / CEL), z1 = Mathf.FloorToInt(Mathf.Max(a.z, Mathf.Max(b.z, c.z)) / CEL);
                    for (int x = x0; x <= x1; x++)
                        for (int z = z0; z <= z1; z++)
                        {
                            var k = new Vector2Int(x, z);
                            if (!grade.TryGetValue(k, out var l)) grade[k] = l = new List<int>();
                            l.Add(id);
                        }
                }
            }
            cenaCarregada = UnityEngine.SceneManagement.SceneManager.GetActiveScene().handle;
        }

        /// <summary>Altura da superfície da água em (x, z), ou null se não há água ali.</summary>
        public static float? Nivel(Vector3 p)
        {
            if (grade == null || cenaCarregada != UnityEngine.SceneManagement.SceneManager.GetActiveScene().handle) Montar();
            if (alturaDados != null)
                return alturaDados.TryGetValue(new Vector2Int(Mathf.FloorToInt(p.x / CEL_DADOS), Mathf.FloorToInt(p.z / CEL_DADOS)), out var yd) ? yd : (float?)null;
            if (!grade.TryGetValue(new Vector2Int(Mathf.FloorToInt(p.x / CEL), Mathf.FloorToInt(p.z / CEL)), out var l)) return null;
            float? melhor = null;
            foreach (int id in l)
            {
                Vector3 a = tri[id * 3], b = tri[id * 3 + 1], c = tri[id * 3 + 2];
                float d = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z);
                if (Mathf.Abs(d) < 1e-8f) continue;
                float u = ((b.z - c.z) * (p.x - c.x) + (c.x - b.x) * (p.z - c.z)) / d;
                float w = ((c.z - a.z) * (p.x - c.x) + (a.x - c.x) * (p.z - c.z)) / d;
                if (u < -1e-4f || w < -1e-4f || u + w > 1.0001f) continue;
                float y = a.y * u + b.y * w + c.y * (1 - u - w);
                if (melhor == null || y > melhor.Value) melhor = y;
            }
            return melhor;
        }
    }
}
