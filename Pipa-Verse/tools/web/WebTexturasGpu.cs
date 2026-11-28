#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor.SceneManagement;
using UnityEditor;
using UnityEngine;

namespace PipaVerse.Web
{
    /// <summary>
    /// 06/11/2026 (agente UU; medição do TT: ~3,8 GB do commit são reserva do driver D3D11 para texturas 2.164 MB + malhas 1.627 MB).
    /// Passo único do pipeline, DEPOIS do <c>WebSetoresCenas.Dividir</c> (as 603 cenas de setor já existem) e ANTES do registro do
    /// Addressables (função do agente QQ, que só é CHAMADA aqui no fim, para os bundles verem os materiais/texturas/malhas novos):
    /// <list type="number">
    /// <item><see cref="WebImagensGltf.Aplicar"/>: imagens embutidas nos .glb → uma textura por CONTEÚDO (dedupe por hash; ou a textura
    ///   única que já existe em PipaVerse/Texturas e Cenario/ReeloCity/Texturas), comprimida (DXT1 cor, DXT5 alfa real, BC5 normal,
    ///   DXT1 ORM/AO, BC7 placa); materiais-cópia nas cenas (núcleo + setores), prefabs e campos de script.</item>
    /// <item><see cref="WebStreamingMip.Aplicar"/>: streaming de mip no cenário (UI e personagens fora).</item>
    /// <item><see cref="WebMalhasLegiveis.Aplicar"/>: Read/Write desligado onde nada lê vértices (os grupos de layout do Addressables
    ///   não contam mais como "carregado em runtime").</item>
    /// <item><see cref="WebGlbNaoLegivelCenas.Aplicar"/>: malhas de .glb sem Read/Write nas cenas (cópia idêntica, nenhum polígono muda).</item>
    /// <item><c>WebSetoresCenas.RegistrarDeNovo()</c> (QQ).</item>
    /// </list>
    /// Relatórios: tools/web/relatorio_imagens_gltf.txt, relatorio_streaming_mip.txt, relatorio_malhas_legiveis.txt,
    /// relatorio_glb_nao_legivel_cenas.txt, relatorio_texturas_gpu.txt (este resumo). Exemplo: <c>WebTexturasGpu.PosDividir();</c>
    /// </summary>
    public static class WebTexturasGpu
    {
        const string Rel = "D:/Pipa Verse/Pipa-Verse/tools/web/";

        static void Etapa(System.Text.StringBuilder sb, string nome, System.Func<string> f)
        {
            var r = System.Diagnostics.Stopwatch.StartNew();
            string res = f();
            sb.AppendLine($"{System.DateTime.Now:HH:mm:ss} {nome} ({r.Elapsed.TotalMinutes:F1} min): {res}");
            File.WriteAllText(Rel + "relatorio_texturas_gpu.txt", sb.ToString());
            Debug.Log($"[Web] UU {nome}: {res}");
        }

        static string Primeira(string arq) { try { var l = File.ReadAllLines(Rel + arq); return l.Length > 1 ? l[0] + " | " + l[1] + (l.Length > 2 ? " | " + l[2] : "") : string.Join(" ", l); } catch { return "(sem relatório)"; } }

        /// <summary>true durante <see cref="AntesDaDivisao"/>: as coletas de cenas usam a ReeloCity inteira e ignoram as cenas de setor
        /// velhas da rodada anterior (o Dividir as refaz).</summary>
        public static bool AntesDaDivisaoAtivo;

        /// <summary>Filtro de cenas das coletas (WebImagensGltf, WebMalhasLegiveis, WebGlbNaoLegivelCenas).</summary>
        public static List<string> Filtrar(List<string> cenas)
        {
            if (!AntesDaDivisaoAtivo) return cenas;
            var l = cenas.Where(c => !c.StartsWith(WebSetoresCenas.PastaCenas + "/")).ToList();
            if (!l.Contains(Cidade) && File.Exists(Cidade)) l.Add(Cidade);
            return l;
        }

        const string Cidade = "Assets/PipaVerse/Cenas/ReeloCity.unity";

        /// <summary>
        /// Combinado com o QQ (06/11): entre o WebLod.Aplicar e o Planejar. Imagens dos .glb extraídas (dedupe + compressão +
        /// streaming) e malhas de .glb sem Read/Write como arquivos (.png/.asset/.mat) — a divisão e o Registrar do QQ já os veem e
        /// os deixam explícitos compartilhados, sem duplicar. Grava a ReeloCity e a deixa aberta; não depende do Dividir.
        /// </summary>
        public static void AntesDaDivisao()
        {
            var sb = new System.Text.StringBuilder();
            AntesDaDivisaoAtivo = true;
            try
            {
                Etapa(sb, "imagens dos glb (dedupe + compressão + streaming)", () => { WebImagensGltf.Aplicar(); return Primeira("relatorio_imagens_gltf.txt"); });
                Etapa(sb, "malhas legíveis (só medir: candidatas de glb)", () => { WebMalhasLegiveis.Medir(); return Primeira("relatorio_malhas_legiveis.txt"); });
                Etapa(sb, "malhas de glb sem Read/Write", WebGlbNaoLegivelCenas.Aplicar);
            }
            finally { AntesDaDivisaoAtivo = false; }
            EditorSceneManager.OpenScene(Cidade, OpenSceneMode.Single);
            File.WriteAllText(Rel + "relatorio_texturas_gpu.txt", sb.ToString());
        }

        /// <summary>Depois do Dividir (que registra): streaming de mip em TODA textura de cenário que vai para um bundle.</summary>
        public static void DepoisDaDivisao()
        {
            var sb = new System.Text.StringBuilder(File.Exists(Rel + "relatorio_texturas_gpu.txt") ? File.ReadAllText(Rel + "relatorio_texturas_gpu.txt") : "");
            Etapa(sb, "streaming de mip (bundles)", () => WebStreamingMip.Aplicar().Split(System.Environment.NewLine[0])[0]);
            // relatório de layout do Addressables (conferir textura em dois bundles depois da build)
            UnityEditor.AddressableAssets.Settings.ProjectConfigData.GenerateBuildLayout = true;
        }

        /// <summary>Os dois passos seguidos (menu/teste).</summary>
        public static void PosDividir() { AntesDaDivisao(); DepoisDaDivisao(); }

        /// <summary>
        /// Prova sem a build completa: na cópia que JÁ passou pelo pipeline até o Dividir (estado da última build), roda
        /// <see cref="PosDividir"/> e a build (BuildWindows.Gerar). Batch: -executeMethod PipaVerse.Web.WebTexturasGpu.WindowsSoTexturas
        /// </summary>
        public static void WindowsSoTexturas()
        {
            int codigo = 0;
            try
            {
                PosDividir();
                PipaVerse.EditorTools.BuildWindows.CidadeEnderecavel = true;
                PipaVerse.EditorTools.BuildWindows.Gerar();
                File.WriteAllText(Rel + "relatorio_build_windows.txt", "resultado Succeeded (BuildWindows.Gerar, só os passos de textura/malha do UU) — ver o tamanho em Build/Windows");
            }
            catch (System.Exception e) { File.WriteAllText(Rel + "relatorio_build_windows.txt", "resultado Failed: " + e.Message + System.Environment.NewLine + e.StackTrace); codigo = 1; }
            if (Application.isBatchMode) EditorApplication.Exit(codigo);
        }

        /// <summary>Só os passos (sem build), para medir no editor. Batch: -executeMethod PipaVerse.Web.WebTexturasGpu.SoPassos</summary>
        public static void SoPassos()
        {
            int codigo = 0;
            try { PosDividir(); }
            catch (System.Exception e) { File.AppendAllText(Rel + "relatorio_texturas_gpu.txt", "FALHOU: " + e.Message + System.Environment.NewLine + e.StackTrace); codigo = 1; }
            if (Application.isBatchMode) EditorApplication.Exit(codigo);
        }
    }
}
#endif
