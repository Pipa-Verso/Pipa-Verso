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
    ///
    /// 05/11/2026 (agente Y): segundo interruptor, tools/web/glb_nao_legivel_colisor.ligar (só vale junto com o primeiro): a malha
    /// que TAMBÉM é usada por MeshCollider na cena passa a usar a mesma cópia sem Read/Write no MeshFilter E no MeshCollider — o
    /// PhysX não precisa da cópia da CPU porque a colisão é assada na build (PlayerSettings.bakeCollisionMeshes = 1, conferido aqui).
    /// Só quando TODOS os MeshColliders dessa malha são seguros: sem Rigidbody no objeto/pais (nada se move pela física), transform
    /// sem escala negativa nem cisalhamento (o Unity reassaria em runtime e falharia sem Read/Write), opções de cozimento iguais às de
    /// um MeshCollider novo. Qualquer um fora disso = a malha fica a original legível (como antes). Medição sem Unity (05/11):
    /// 461 MB com o primeiro interruptor, +209 MB com os dois (tools/agentes_2026-11-05/Y_glb/).
    /// </summary>
    public class WebGlbNaoLegivel : IProcessSceneWithReport
    {
        const string Rel = "D:/Pipa Verse/Pipa-Verse/tools/web/";
        const string ArqLigar = "glb_nao_legivel.ligar", ArqColisor = "glb_nao_legivel_colisor.ligar", ArqRel = "relatorio_glb_nao_legivel.txt";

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
            // malhas com MeshCollider na cena: ficam como estão (a colisão continua com a malha original legível), salvo com o
            // segundo interruptor, quando todos os colisores da malha são seguros (ver o resumo da classe)
            bool colisor = File.Exists(Rel + ArqColisor) && PlayerSettings.bakeCollisionMeshes;
            var opcPadrao = colisor ? PadraoCozimento() : default;
            var comColisor = new HashSet<Mesh>();
            var colisoresDe = new Dictionary<Mesh, List<MeshCollider>>();
            foreach (var r in raizes)
                foreach (var mc in r.GetComponentsInChildren<MeshCollider>(true))
                {
                    if (mc.sharedMesh == null) continue;
                    if (!colisoresDe.TryGetValue(mc.sharedMesh, out var l)) colisoresDe[mc.sharedMesh] = l = new List<MeshCollider>();
                    l.Add(mc);
                    if (!colisor || !Seguro(mc, opcPadrao)) comColisor.Add(mc.sharedMesh);
                }
            int colTrocados = 0; long bytesCol = 0;

            var copia = new Dictionary<Mesh, Mesh>();
            int objetos = 0, puladasColisor = 0; long bytes = 0;
            var puladas = new HashSet<Mesh>();
            foreach (var r in raizes)
                foreach (var mf in r.GetComponentsInChildren<MeshFilter>(true))
                {
                    var m = mf.sharedMesh;
                    if (m == null || !m.isReadable) continue;
                    // 03/12/2026 (item 01): fio (material Cabo_/CF_Fio) fica com a malha legível — FiosLod engrossa em runtime
                    if (WebMalhasLegiveis.EhRendererDeFio(mf.GetComponent<MeshRenderer>())) continue;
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
                        long b = Cpu(m); bytes += b;
                        if (colisoresDe.TryGetValue(m, out var cols))
                        {
                            foreach (var mc in cols) { mc.sharedMesh = c; colTrocados++; }
                            bytesCol += b;
                        }
                    }
                    mf.sharedMesh = c;
                    objetos++;
                }

            const float MB = 1048576f;
            var linha = $"{System.DateTime.Now:dd/MM HH:mm} {cena.path}: {copia.Count} malhas de glb sem Read/Write ({bytes / MB:F1} MB de cópia da CPU a menos), {objetos} MeshFilter; {puladasColisor} puladas por MeshCollider; colisor {(colisor ? "LIGADO" : "desligado")}: {colTrocados} MeshCollider na cópia ({bytesCol / MB:F1} MB do total); candidatas {candidatas.Count}";
            File.AppendAllText(Rel + ArqRel, linha + System.Environment.NewLine, Encoding.UTF8);
            Debug.Log("[Web] glb não legível: " + linha);
        }

        static readonly string[] Fisica = { "Quebravel", "ObjetoDeRua", "ObjetoQuebravel", "DanoVeiculo", "CarroDirigivel", "AtropelamentoTrafego",
                                            "Skate", "Planador", "BikeTombada", "CorpoAtivo", "QuadraBasquete" };

        /// <summary>Opções de cozimento de um MeshCollider novo (as que o Unity usa sem ninguém mexer).</summary>
        static MeshColliderCookingOptions PadraoCozimento()
        {
            var g = new GameObject("_y_padrao") { hideFlags = HideFlags.HideAndDontSave };
            try { return g.AddComponent<MeshCollider>().cookingOptions; }
            finally { Object.DestroyImmediate(g); }
        }

        /// <summary>Colisor que funciona com a colisão assada na build e sem a cópia da CPU (nada o faz reassar em runtime).</summary>
        static bool Seguro(MeshCollider mc, MeshColliderCookingOptions padrao)
        {
            if (mc.cookingOptions != padrao) return false;
            if (mc.GetComponentInParent<Rigidbody>(true) != null) return false;
            // componentes que põem Rigidbody/convexo/malha nova em runtime (Quebravel.cs:38 no Awake, ObjetoDeRua.cs:264-267, …)
            for (var t = mc.transform; t != null; t = t.parent)
                foreach (var mb in t.GetComponents<MonoBehaviour>())
                    if (mb != null && System.Array.IndexOf(Fisica, mb.GetType().Name) >= 0) return false;
            var M = mc.transform.localToWorldMatrix;
            Vector3 x = M.GetColumn(0), y = M.GetColumn(1), z = M.GetColumn(2);
            if (M.determinant <= 0f) return false;                                  // escala negativa
            float lx = x.magnitude, ly = y.magnitude, lz = z.magnitude;
            if (lx < 1e-6f || ly < 1e-6f || lz < 1e-6f) return false;
            const float Tol = 1e-3f;                                                 // cisalhamento: eixos não perpendiculares
            if (Mathf.Abs(Vector3.Dot(x, y)) / (lx * ly) > Tol || Mathf.Abs(Vector3.Dot(y, z)) / (ly * lz) > Tol || Mathf.Abs(Vector3.Dot(x, z)) / (lx * lz) > Tol) return false;
            return true;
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
