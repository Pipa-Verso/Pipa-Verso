#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PipaVerse.Web
{
    /// <summary>
    /// 05/11/2026 (agente M, "pico de RAM" / item "glb/gltf legíveis: 824 MB"): o importador do glTFast 6.0.1
    /// (GLTFast.Editor.GltfImporter, classe interna) não tem opção de Read/Write — chama Mesh.UploadMeshData(false)
    /// (PrimitiveCreateContext.cs:134), então toda malha de .glb/.gltf vai legível para a build e a cópia da CPU fica na RAM.
    ///
    /// Na hora da BUILD (só na cena processada para o player; o projeto e os arquivos não mudam), cada MeshFilter cuja malha
    /// está em tools/web/malhas_glb_candidatas.txt (escrito pelo WebMalhasLegiveis com as MESMAS exceções: pele/blend shapes,
    /// pastas de personagem/pipa/veículo/Resources, objetos lidos por nome/componente, objetos de rua que tombam, partículas,
    /// Cloth, carregado em runtime) passa a usar uma CÓPIA idêntica da malha (Object.Instantiate: mesmos vértices, índices,
    /// submalhas, bounds — nenhum polígono muda) marcada m_IsReadable = false. Uma cópia por malha por cena (compartilhada).
    /// Conservador: malha usada por algum MeshCollider na cena NÃO é trocada (fica a original legível).
    ///
    /// DESLIGADO por padrão: só age com o arquivo tools/web/glb_nao_legivel.ligar presente (o coordenador liga depois de
    /// conferir em uma build). Relatório: tools/web/relatorio_glb_nao_legivel.txt. Para desligar: apagar o .ligar.
    /// </summary>
    public class WebGlbNaoLegivel : IProcessSceneWithReport
    {
        const string Rel = "D:/Pipa Verse/Pipa-Verse/tools/web/";
        const string ArqLigar = "glb_nao_legivel.ligar", ArqRel = "relatorio_glb_nao_legivel.txt";

        /// <summary>Depois dos outros processadores de cena (se algum tirar objetos, não copia malha à toa).</summary>
        public int callbackOrder => 1000;

        /// <summary>Chamado pelo Unity para cada cena da build (e no Play do editor, quando report é null — aí não faz nada).</summary>
        public void OnProcessScene(Scene cena, BuildReport report)
        {
            if (report == null || !BuildPipeline.isBuildingPlayer) return;
            if (!File.Exists(Rel + ArqLigar) || !File.Exists(Rel + WebMalhasLegiveis.ArqGlb)) return;
            var candidatas = new HashSet<string>();
            foreach (var l in File.ReadAllLines(Rel + WebMalhasLegiveis.ArqGlb))
            {
                int t = l.IndexOf('\t');
                if (t > 0) candidatas.Add(l.Substring(0, t));
            }
            if (candidatas.Count == 0) return;

            var raizes = cena.GetRootGameObjects();
            // malhas com MeshCollider na cena: ficam como estão (a colisão continua com a malha original legível)
            var comColisor = new HashSet<Mesh>();
            foreach (var r in raizes)
                foreach (var mc in r.GetComponentsInChildren<MeshCollider>(true))
                    if (mc.sharedMesh != null) comColisor.Add(mc.sharedMesh);

            var copia = new Dictionary<Mesh, Mesh>();
            int objetos = 0, puladasColisor = 0; long bytes = 0;
            var puladas = new HashSet<Mesh>();
            foreach (var r in raizes)
                foreach (var mf in r.GetComponentsInChildren<MeshFilter>(true))
                {
                    var m = mf.sharedMesh;
                    if (m == null || !m.isReadable) continue;
                    if (!copia.TryGetValue(m, out var c))
                    {
                        if (puladas.Contains(m)) continue;
                        var k = WebMalhasLegiveis.Chave(m);
                        if (k == null || !candidatas.Contains(k)) { puladas.Add(m); continue; }
                        if (comColisor.Contains(m)) { puladas.Add(m); puladasColisor++; continue; }
                        c = Object.Instantiate(m);
                        c.name = m.name;
                        using (var so = new SerializedObject(c))
                        {
                            var pr = so.FindProperty("m_IsReadable");
                            if (pr == null) { Object.DestroyImmediate(c); puladas.Add(m); continue; }
                            pr.boolValue = false; so.ApplyModifiedPropertiesWithoutUndo();
                        }
                        copia[m] = c;
                        bytes += Cpu(m);
                    }
                    mf.sharedMesh = c;
                    objetos++;
                }

            const float MB = 1048576f;
            var linha = $"{System.DateTime.Now:dd/MM HH:mm} {cena.path}: {copia.Count} malhas de glb sem Read/Write ({bytes / MB:F1} MB de cópia da CPU a menos), {objetos} MeshFilter; {puladasColisor} puladas por MeshCollider; candidatas {candidatas.Count}";
            File.AppendAllText(Rel + ArqRel, linha + System.Environment.NewLine, Encoding.UTF8);
            Debug.Log("[Web] glb não legível: " + linha);
        }

        static long Cpu(Mesh m)
        {
            long b = 0;
            try
            {
                for (int s = 0; s < m.vertexBufferCount; s++) b += (long)m.GetVertexBufferStride(s) * m.vertexCount;
                long idx = 0; for (int s = 0; s < m.subMeshCount; s++) idx += m.GetIndexCount(s);
                b += idx * (m.indexFormat == UnityEngine.Rendering.IndexFormat.UInt16 ? 2 : 4);
            }
            catch { }
            return b;
        }
    }
}
#endif
