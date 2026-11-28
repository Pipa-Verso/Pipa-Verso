#if UNITY_EDITOR
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Build.DataBuilders;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PipaVerse.EditorTools.Cidade
{
    /// <summary>
    /// o12f (12/11/2026, plano production/otimizacao-2026-11-12/auditoria_carregamento_mapa_npcs.md §4, passo A): a cidade em pedaços
    /// também no Play do editor. A <c>Assets/PipaVerse/Cenas/ReeloCity.unity</c> continua sendo a cena que se edita (FONTE: nada nela
    /// muda). Este gerador copia a fonte para <see cref="Nucleo"/> (mesmo nome de cena "ReeloCity", que 33 pontos do código comparam) e
    /// divide a CÓPIA com o mesmo código do pipeline da build (tools/web/WebSetores*.cs, portado em CidadeSetores*.cs): as cenas
    /// Perto_x_y / Medio_bx_by (e Longe_bx_by, opcional) em <see cref="Gerado"/>/Cidade/Setores, registradas no Addressables do projeto
    /// (modo "Use Asset Database": nenhum bundle é montado). O Play (PlayCidade.cs) abre o núcleo e o StreamingSetores carrega as cenas
    /// em volta do jogador. Menu: Pipa Verse › Cidade.
    /// </summary>
    public static class GeradorCidade
    {
        /// <summary>Pasta de tudo que o gerador cria (regerável; fica fora do git).</summary>
        public const string Gerado = "Assets/PipaVerse/Gerado";
        /// <summary>A cena que o Eduardo edita (só lida).</summary>
        public const string Fonte = "Assets/PipaVerse/Cenas/ReeloCity.unity";
        /// <summary>Núcleo gerado: a cópia dividida da fonte, com o MESMO nome de cena.</summary>
        public const string Nucleo = Gerado + "/Cidade/ReeloCity.unity";
        /// <summary>Marca da geração (tamanho e data da fonte usada, área, totais).</summary>
        public const string Marca = Gerado + "/Cidade/geracao.json";
        public static string FonteAbs => Path.GetFullPath(Fonte).Replace('\\', '/');
        /// <summary>Relatórios do gerador (fora do Assets).</summary>
        public static string Relatorios
        {
            get { var p = Path.GetFullPath("../tools/cidade_editor/").Replace('\\', '/'); Directory.CreateDirectory(p + "prints/setores"); return p; }
        }
        /// <summary>Teste numa parte da cidade: só o cenário com o centro dentro desta caixa (plano XZ) vai para as cenas; o resto fica no núcleo como hoje. null = cidade inteira.</summary>
        public static Bounds? Area;
        /// <summary>true (padrão): no Addressables só as entradas de cena (o editor lê do AssetDatabase). false: também os grupos compartilhados da build.</summary>
        public static bool SoEntradasDeCena = true;

        public static bool NaArea(Vector3 p)
        {
            if (!Area.HasValue) return true;
            var a = Area.Value;
            return Mathf.Abs(p.x - a.center.x) <= a.extents.x && Mathf.Abs(p.z - a.center.z) <= a.extents.z;
        }

        /// <summary>Caixas dos bairros (as mesmas do PovoarCidade / CidadeSetores.Bairro).</summary>
        public static Bounds Bairro(string nome)
        {
            switch (nome)
            {
                case "Vila": return new Bounds(new Vector3(0, 0, -50), new Vector3(300, 400, 360));
                case "LajeNova": return new Bounds(new Vector3(-10, 0, 323), new Vector3(330, 400, 250));
                case "Arena": return new Bounds(new Vector3(371, 0, 49), new Vector3(336, 400, 300));
                case "Centro": return new Bounds(new Vector3(371, 0, 371.5f), new Vector3(320, 400, 314));
                case "Parque": return new Bounds(new Vector3(778, 0, 354), new Vector3(380, 400, 284));
                case "Praca": return new Bounds(new Vector3(771, 0, 40), new Vector3(368, 400, 248));
            }
            throw new System.ArgumentException("bairro desconhecido: " + nome);
        }

        [System.Serializable]
        public class Geracao
        {
            public long fonteBytes; public long fonteData; public string area = ""; public bool longe; public string quando = ""; public float minutos;
            public int cenas; public string resumo = "";
        }

        public static Geracao Lida()
        {
            try { return File.Exists(Marca) ? JsonUtility.FromJson<Geracao>(File.ReadAllText(Marca)) : null; } catch { return null; }
        }

        /// <summary>Os derivados existem e foram gerados a partir da fonte como ela está agora (tamanho e data iguais).</summary>
        public static bool EmDia(out string porque)
        {
            var g = Lida();
            if (g == null || !File.Exists(Nucleo)) { porque = "derivados da cidade não gerados"; return false; }
            var fi = new FileInfo(FonteAbs);
            if (fi.Length != g.fonteBytes || fi.LastWriteTimeUtc.Ticks != g.fonteData)
            { porque = $"derivados desatualizados: a ReeloCity mudou depois da geração de {g.quando}"; return false; }
            porque = $"derivados em dia (gerados {g.quando}, {g.cenas} cenas{(string.IsNullOrEmpty(g.area) ? "" : ", só " + g.area)})"; return true;
        }

        public static bool Existem => File.Exists(Nucleo);

        /// <summary>
        /// Gera os derivados. <paramref name="area"/>: nome de bairro (teste) ou null (cidade inteira). <paramref name="longe"/>: gera
        /// também a versão distante (anel longe, HLOD v6: atlas + calibração; mais lento e pesado). Não roda em Play, com cena suja aberta
        /// nem com menos de 30 GB livres. Volta a abrir as cenas que estavam abertas.
        /// </summary>
        public static string Gerar(string area, bool longe)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return "ERRO: em Play";
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty) return "ERRO: cena aberta com mudança não salva: " + SceneManager.GetSceneAt(i).path + " (salve antes; o gerador não descarta trabalho de ninguém)";
            var livre = new DriveInfo(Path.GetPathRoot(FonteAbs)).AvailableFreeSpace / (1024L * 1024 * 1024);
            if (livre < 30) return $"ERRO: só {livre} GB livres (regra: ≥ 30 GB)";
            var relogio = System.Diagnostics.Stopwatch.StartNew();
            var setup = EditorSceneManager.GetSceneManagerSetup();
            var fi = new FileInfo(FonteAbs);
            long bytes = fi.Length, data = fi.LastWriteTimeUtc.Ticks;
            var sb = new StringBuilder();
            try
            {
                Area = area != null ? Bairro(area) : (Bounds?)null;
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(Nucleo)));
                // a cópia mantém o .meta (GUID) do núcleo de uma geração anterior: a entrada do Addressables continua a mesma
                File.Copy(FonteAbs, Path.GetFullPath(Nucleo), true);
                AssetDatabase.ImportAsset(Nucleo, ImportAssetOptions.ForceUpdate);
                var cena = EditorSceneManager.OpenScene(Nucleo, OpenSceneMode.Single);
                SceneManager.SetActiveScene(cena);
                // os mesmos parâmetros da build (WebOtimizar.Windows)
                CidadeSetores.PESADO = int.MaxValue; CidadeSetores.CELULA = 50f; CidadeSetores.REF_DIST = 150f;
                sb.AppendLine(CidadeSetoresCenas.Planejar());
                sb.AppendLine(longe ? CidadeSetores.GerarV6(false) : CriarCelulas(cena));
                var div = CidadeSetoresCenas.Dividir(true);
                sb.AppendLine(div);
                if (div.StartsWith("ERRO")) throw new System.Exception(div);
                sb.AppendLine(ModoAssetDatabase());
                int cenas = Directory.Exists(CidadeSetoresCenas.PastaCenas) ? Directory.GetFiles(CidadeSetoresCenas.PastaCenas, "*.unity").Length : 0;
                var g = new Geracao { fonteBytes = bytes, fonteData = data, area = area ?? "", longe = longe, quando = System.DateTime.Now.ToString("dd/MM/yyyy HH:mm"), minutos = (float)relogio.Elapsed.TotalMinutes, cenas = cenas, resumo = div };
                File.WriteAllText(Marca, JsonUtility.ToJson(g, true));
                AssetDatabase.ImportAsset(Marca);
                // a fonte não pode ter mudado por causa do gerador
                var fd = new FileInfo(FonteAbs);
                sb.AppendLine(fd.Length == bytes && fd.LastWriteTimeUtc.Ticks == data ? "fonte ReeloCity.unity intacta (mesmo tamanho e data)" : "ATENÇÃO: a fonte mudou durante a geração (outra sessão gravou): derivados marcados com a versão de antes");
                sb.AppendLine($"geração: {cenas} cenas em {relogio.Elapsed.TotalMinutes:F1} min{(area != null ? " (teste: só " + area + ")" : "")}");
            }
            catch (System.Exception e) { sb.AppendLine("ERRO: " + e); Debug.LogException(e); }
            finally
            {
                Area = null;
                try
                {
                    if (setup != null && setup.Length > 0 && setup.Any(s => !string.IsNullOrEmpty(s.path))) EditorSceneManager.RestoreSceneManagerSetup(setup);
                    else EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
                }
                catch (System.Exception e) { sb.AppendLine("cenas abertas antes não voltaram: " + e.Message); }
            }
            File.WriteAllText(Relatorios + "geracao_ultima.txt", sb.ToString());
            Debug.Log("[Cidade] " + sb.ToString().Replace("\n", " | "));
            return sb.ToString();
        }

        /// <summary>
        /// Células sem a versão distante (anel longe desligado, como no perfil mínimo da build): as mesmas células do GerarV6
        /// (Coletar6, 50 m), cada uma com a SetorCidade — sem atlas, sem calibração, sem malha distante.
        /// </summary>
        static string CriarCelulas(Scene cena)
        {
            foreach (var velho in cena.GetRootGameObjects().Where(x => x.name == "SetoresCidade").ToList()) Object.DestroyImmediate(velho);
            var celulas = CidadeSetores.Coletar6(cena, out var n);
            var pai = new GameObject("SetoresCidade"); SceneManager.MoveGameObjectToScene(pai, cena);
            long det = 0;
            foreach (var c in celulas.Values.OrderBy(c => c.chave.x).ThenBy(c => c.chave.y))
            {
                var go = new GameObject($"Setor_{c.chave.x}_{c.chave.y}");
                go.transform.SetParent(pai.transform, false); go.transform.position = c.Centro; go.isStatic = true;
                var sc = go.AddComponent<PipaVerse.Mundo.SetorCidade>();
                sc.detalhe = c.detalhe.ToArray(); sc.caixa = c.caixa; sc.bairro = CidadeSetores.Bairro(c.caixa.center); sc.chave = c.chave;
                det += c.detalhe.Count;
            }
            return $"células (sem versão distante): {celulas.Count} de {CidadeSetores.CELULA} m, {det} renderizadores; fora das células {n.fora} (script {n.script}, não estático {n.estatico}, grandes {n.grande})";
        }

        /// <summary>Play Mode Script do Addressables = "Use Asset Database (fastest)": no editor as cenas vêm do AssetDatabase, sem bundles.</summary>
        public static string ModoAssetDatabase()
        {
            var aa = AddressableAssetSettingsDefaultObject.Settings;
            if (aa == null) return "Addressables: sem configurações";
            int i = aa.DataBuilders.FindIndex(b => b is BuildScriptFastMode);
            if (i < 0) return "Addressables: sem o BuildScriptFastMode";
            if (aa.ActivePlayModeDataBuilderIndex != i) aa.ActivePlayModeDataBuilderIndex = i;
            return "Addressables no Play: " + aa.ActivePlayModeDataBuilder?.Name;
        }

        /// <summary>Tira os derivados: entradas do Addressables (grupos CidadeNucleo/SetoresCidade) e a pasta Gerado/Cidade (com as malhas geradas).</summary>
        public static string Apagar()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return "ERRO: em Play";
            var aa = AddressableAssetSettingsDefaultObject.Settings; int tiradas = 0;
            if (aa != null)
                foreach (var nome in new[] { "SetoresCidade", "CidadeNucleo", "CidadeCompartilhado", "SetoresCompartilhados" })
                {
                    var g = aa.FindGroup(nome); if (g == null) continue;
                    tiradas += g.entries.Count; aa.RemoveGroup(g);
                }
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).path.StartsWith(Gerado + "/")) EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            foreach (var p in new[] { Gerado + "/Cidade", Gerado + "/MalhasSetor", Gerado + "/PisosCelula", Gerado + "/ColisorSo", Gerado + "/PlantasCelula" })
                if (AssetDatabase.IsValidFolder(p)) AssetDatabase.DeleteAsset(p);
            AssetDatabase.SaveAssets();
            return $"derivados apagados ({tiradas} entradas do Addressables); o Play volta a abrir a cidade inteira";
        }

        [MenuItem("Pipa Verse/Cidade/Gerar derivados (cidade inteira, sem anel longe)", false, 20)]
        static void MenuGerar() { if (EditorUtility.DisplayDialog("Gerar derivados da cidade", "Divide uma CÓPIA da ReeloCity em cenas de setor (~25-40 min; o editor fica ocupado). A ReeloCity.unity não muda.", "Gerar", "Cancelar")) Debug.Log(Gerar(null, false)); }
        [MenuItem("Pipa Verse/Cidade/Gerar derivados (cidade inteira, com anel longe)", false, 21)]
        static void MenuGerarLonge() { if (EditorUtility.DisplayDialog("Gerar derivados da cidade", "Divide uma CÓPIA da ReeloCity em cenas de setor e gera a versão distante (anel longe). Mais lento. A ReeloCity.unity não muda.", "Gerar", "Cancelar")) Debug.Log(Gerar(null, true)); }
        [MenuItem("Pipa Verse/Cidade/Gerar derivados (teste: só a Vila)", false, 22)]
        static void MenuGerarVila() => Debug.Log(Gerar("Vila", false));
        [MenuItem("Pipa Verse/Cidade/Apagar derivados", false, 40)]
        static void MenuApagar() { if (EditorUtility.DisplayDialog("Apagar derivados", "Apaga Assets/PipaVerse/Gerado/Cidade e as entradas do Addressables. A ReeloCity.unity não muda.", "Apagar", "Cancelar")) Debug.Log(Apagar()); }
        [MenuItem("Pipa Verse/Cidade/Estado dos derivados", false, 41)]
        static void MenuEstado() { EmDia(out var p); Debug.Log("[Cidade] " + p + " | Play: " + PlayCidade.Descricao); }
    }
}
#endif
