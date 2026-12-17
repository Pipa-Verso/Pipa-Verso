using System;
using System.IO;
using UnityEngine;

namespace PipaVerse.Demo
{
    /// <summary>
    /// Capa de barbeiro APROVADA no Blender (06/10/2026): o tecido foi simulado lá (colisão com o corpo e a cadeira,
    /// a barra mexendo com os pés balançando) e gravado quadro a quadro em Resources/capa_barbearia.bytes
    /// (tools/animacao/exportar_barbearia_unity.py). Aqui ele só é tocado, em sincronia com pose_cadeira_sentado e no
    /// mesmo referencial (ponto "cena" da cadeira): o pano faz exatamente o movimento aprovado, sem simulação no jogo.
    /// A capa é ancorada na base do pescoço real do avatar (se o corpo do jogo ficar alguns mm diferente do Blender,
    /// a gola continua justa).
    /// </summary>
    [DefaultExecutionOrder(21010)]
    public class CapaBarbeiroGravada : MonoBehaviour
    {
        /// <summary>Quadro da pose sentada (0..120, contínuo; o mesmo usado em pose_cadeira_sentado).</summary>
        public float Quadro;

        float[][] quadros;
        int nCapa, nGola, nQuadros;
        Mesh malhaCapa, malhaGola;
        Vector3[] vCapa, vGola;
        Vector3 origem;
        Quaternion rot;
        Transform pescocoAvatar;
        float relogio;
        bool avisou;

        /// <summary>Lê a capa gravada e monta pano e gola. Falso se o arquivo não existir ou for de outra versão.</summary>
        public bool Configurar(Vector3 origemCena, Quaternion rotCena, Transform pescoco, Material pano, Material gola, int camada)
        {
            origem = origemCena; rot = rotCena; pescocoAvatar = pescoco;
            var arquivo = Resources.Load<TextAsset>("capa_barbearia");
            if (arquivo == null) { Debug.LogError("Barbearia: Resources/capa_barbearia.bytes ausente."); return false; }
            int[] triCapa, triGola;
            using (var r = new BinaryReader(new MemoryStream(arquivo.bytes)))
            {
                var magica = new string(r.ReadChars(4));
                int versao = r.ReadInt32();
                if (magica != "CAPA" || versao != 2) { Debug.LogError("Barbearia: capa_barbearia.bytes com formato inesperado (" + magica + " v" + versao + ")."); return false; }
                nQuadros = r.ReadInt32();
                nCapa = r.ReadInt32(); triCapa = LerInts(r, r.ReadInt32());
                nGola = r.ReadInt32(); triGola = LerInts(r, r.ReadInt32());
                int porQuadro = 3 * (nCapa + nGola + 1);
                quadros = new float[nQuadros][];
                for (int k = 0; k < nQuadros; k++)
                {
                    var q = new float[porQuadro];
                    Buffer.BlockCopy(r.ReadBytes(porQuadro * 4), 0, q, 0, porQuadro * 4);
                    quadros[k] = q;
                }
            }
            gameObject.layer = camada;
            malhaCapa = CriarParte("Pano", nCapa, triCapa, pano, camada, out vCapa);
            malhaGola = CriarParte("Gola", nGola, triGola, gola, camada, out vGola);
            Aplicar();
            return true;
        }

        static int[] LerInts(BinaryReader r, int n)
        {
            var v = new int[n];
            Buffer.BlockCopy(r.ReadBytes(n * 4), 0, v, 0, n * 4);
            return v;
        }

        Mesh CriarParte(string nome, int n, int[] tri, Material mat, int camada, out Vector3[] verts)
        {
            var go = new GameObject(nome);
            go.layer = camada;
            go.transform.SetParent(transform, false);
            verts = new Vector3[n];
            var m = new Mesh { name = "CapaBarbeiro_" + nome };
            m.indexFormat = n > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            m.MarkDynamic();
            m.vertices = verts;
            m.triangles = tri;
            m.bounds = new Bounds(Vector3.zero, Vector3.one * 4f);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            mr.receiveShadows = true;
            return m;
        }

        void LateUpdate()
        {
            if (quadros == null) return;
            Aplicar();
        }

        /// <summary>Quadro atual (interpolado entre dois gravados), posto no referencial da cadeira e ancorado no pescoço.</summary>
        void Aplicar()
        {
            float q = Mathf.Repeat(Quadro, nQuadros);
            int a = Mathf.FloorToInt(q) % nQuadros, b = (a + 1) % nQuadros;
            float w = q - Mathf.Floor(q);
            float[] A = quadros[a], B = quadros[b];
            for (int i = 0, j = 0; i < nCapa; i++, j += 3)
                vCapa[i] = new Vector3(A[j] + (B[j] - A[j]) * w, A[j + 1] + (B[j + 1] - A[j + 1]) * w, A[j + 2] + (B[j + 2] - A[j + 2]) * w);
            for (int i = 0, j = 3 * nCapa; i < nGola; i++, j += 3)
                vGola[i] = new Vector3(A[j] + (B[j] - A[j]) * w, A[j + 1] + (B[j + 1] - A[j + 1]) * w, A[j + 2] + (B[j + 2] - A[j + 2]) * w);
            int p = 3 * (nCapa + nGola);
            var pescocoBlender = new Vector3(A[p] + (B[p] - A[p]) * w, A[p + 1] + (B[p + 1] - A[p + 1]) * w, A[p + 2] + (B[p + 2] - A[p + 2]) * w);
            // âncora: a base do pescoço do Blender cai sobre a base do pescoço real do avatar
            var desvio = pescocoAvatar != null ? pescocoAvatar.position - (origem + rot * pescocoBlender) : Vector3.zero;
            transform.SetPositionAndRotation(origem + desvio, rot);
            malhaCapa.vertices = vCapa; malhaCapa.RecalculateNormals();
            malhaGola.vertices = vGola; malhaGola.RecalculateNormals();
            relogio += Time.deltaTime;
            if (!avisou && relogio > 1f)
            {
                avisou = true;
                Debug.Log($"Barbearia: capa gravada ({nQuadros} q, pano {nCapa} vért) — desvio do pescoço do avatar em relação ao Blender: {desvio.magnitude * 1000f:0.0} mm");
            }
        }
    }
}
