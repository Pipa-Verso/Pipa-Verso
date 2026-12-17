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
        static void RegistrarSoltar() => CargaCidade.AoSair("AguaMundo", () => { grade = null; tri = null; cenaCarregada = -1; pedida = false; });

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
