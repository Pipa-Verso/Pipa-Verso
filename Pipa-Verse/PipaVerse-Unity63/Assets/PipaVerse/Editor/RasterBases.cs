using System.IO;
using UnityEditor;
using UnityEngine;

namespace PipaVerse.Editor
{
    /// <summary>
    /// Mede, numa grade de 0,5 m, a BASE (geometria mais baixa) e o TOPO de tudo que existe na cena, por raios
    /// de baixo para cima e de cima para baixo (colisões físicas + malhas visuais da camada da câmera).
    /// Serve para o relevo do chão encostar exatamente na base de cada casa, escada, poste e vaso
    /// (tools/chao_irregular.py). Saída: tools/cena_bases.bytes (float32 base, float32 topo; NaN = livre).
    /// </summary>
    public static class RasterBases
    {
        public const float X0 = -160f, X1 = 160f, Z0 = -240f, Z1 = 135f, CEL = 0.5f;

        [MenuItem("Pipa Verse/Chão/Medir bases da cena")]
        public static void Medir()
        {
            int nx = Mathf.RoundToInt((X1 - X0) / CEL) + 1, nz = Mathf.RoundToInt((Z1 - Z0) / CEL) + 1;
            var baseY = new float[nx * nz]; var topo = new float[nx * nz];
            bool costas = Physics.queriesHitBackfaces; Physics.queriesHitBackfaces = true;
            var chao = GameObject.Find("ChaoIrregular"); var raizChao = chao != null ? chao.transform : null;
            bool Ignorar(Collider c)
            {
                if (raizChao != null && c.transform.IsChildOf(raizChao)) return true;
                var n = c.gameObject.name;
                if (n == "Cuboid_0" || n == "Panorama") return true;
                if (c is BoxCollider b && b.bounds.size.y > 30f) return true;           // paredes invisíveis de limite
                var t = c.transform.root.name;
                return t == "Jogador" || t == "Moradores" || c is CharacterController || c.isTrigger;
            }
            var hits = new RaycastHit[32];
            for (int iz = 0; iz < nz; iz++)
            {
                if (iz % 40 == 0) EditorUtility.DisplayProgressBar("Medindo bases", $"{iz}/{nz}", iz / (float)nz);
                for (int ix = 0; ix < nx; ix++)
                {
                    float x = X0 + ix * CEL, z = Z0 + iz * CEL; int k = iz * nx + ix;
                    float b = float.NaN, t = float.NaN;
                    int n = Physics.RaycastNonAlloc(new Vector3(x, -3f, z), Vector3.up, hits, 120f, ~0, QueryTriggerInteraction.Ignore);
                    for (int i = 0; i < n; i++) { if (Ignorar(hits[i].collider)) continue; float y = hits[i].point.y; if (float.IsNaN(b) || y < b) b = y; }
                    n = Physics.RaycastNonAlloc(new Vector3(x, 118f, z), Vector3.down, hits, 125f, ~0, QueryTriggerInteraction.Ignore);
                    for (int i = 0; i < n; i++) { if (Ignorar(hits[i].collider)) continue; float y = hits[i].point.y; if (float.IsNaN(t) || y > t) t = y; }
                    baseY[k] = b; topo[k] = t;
                }
            }
            EditorUtility.ClearProgressBar();
            Physics.queriesHitBackfaces = costas;
            var dados = new byte[nx * nz * 8];
            System.Buffer.BlockCopy(baseY, 0, dados, 0, nx * nz * 4);
            System.Buffer.BlockCopy(topo, 0, dados, nx * nz * 4, nx * nz * 4);
            File.WriteAllBytes("../tools/cena_bases.bytes", dados);
            File.WriteAllText("../tools/cena_bases.json", $"{{\"x0\":{X0},\"x1\":{X1},\"z0\":{Z0},\"z1\":{Z1},\"cel\":{CEL},\"nx\":{nx},\"nz\":{nz}}}");
            Debug.Log($"BASES_OK {nx}x{nz}");
        }
    }
}
