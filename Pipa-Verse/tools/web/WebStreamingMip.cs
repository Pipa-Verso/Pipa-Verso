#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace PipaVerse.Web
{
    /// <summary>
    /// 06/11/2026 (agente UU, item 3 do TT: 2.715 de 2.716 texturas com streamingMipmaps 0). Liga o streaming de mip SÓ nas
    /// texturas do CENÁRIO da cópia PipaVerse-Web. O orçamento em runtime já existe e não é duplicado aqui:
    /// <c>StreamingTexturas.Ligar</c> (streamingMipmapsActive, orçamento = texturas fixas + <c>FatiaPersonagens()</c>: perfil mínimo
    /// 25% da placa, 96–256 MB; PC fraco ≤ 2,6 GB 20%, 256–512 MB) com o teto adaptativo do <c>OrcamentoVideo</c> (agente RR).
    /// Com o cenário em streaming, as texturas "fixas" encolhem e o orçamento passa a cortar o mip do cenário longe/fora da tela.
    ///
    /// Fica SEM streaming (LEI feedback-ui-sem-streaming e dados): sprite/GUI/cursor/lightmap/cookie/canal único, Read/Write, filtro
    /// Point, sem mipmap, não-2D, ignoreMipmapLimit (personagens, pipas e interface — <c>WebOtimizar.SemCorteDeMip</c>), pastas e
    /// nomes de interface/HUD/menu/ícone/fonte/logo, nomes de dado (VAT/LUT/ruído/distância), e tudo fora das pastas de cenário.
    /// Exemplo: <c>ti.streamingMipmaps = WebStreamingMip.Quer(ti.assetPath, ti);</c>
    /// Relatório: tools/web/relatorio_streaming_mip.txt.
    /// </summary>
    public static class WebStreamingMip
    {
        const string Rel = "D:/Pipa Verse/Pipa-Verse/tools/web/";
        /// <summary>Pastas (trecho do caminho) de cenário.</summary>
        static readonly string[] Cenario = { "/Cenario/", "/Environment/", "/Texturas/", "/Mundo/", "/Agua/", "/WebGerado/TexGltf/", "/WebGerado/TexGlb/" };
        /// <summary>Visto de perto (fica inteiro, sem streaming).</summary>
        static readonly string[] Perto = { "/AvatarProprio/", "/Personagens/", "/Genies", "/Acessorios/", "/PipasModelos/", "/PipaRealista", "/DigoGenies", "Objetos dos npcs" };
        /// <summary>
        /// 07/11/2026 (agente QQ; perfil mínimo da b6: 350 MB de textura SEM streaming na cidade): as 49 pipas (PipasModelos + PipaRealista,
        /// prefabs sempre vivos para a loja e os NPCs) entram no streaming de mip mesmo sendo "de perto": perto da câmera o streaming
        /// mantém o mip inteiro; a pipa que não aparece desce para o mip pequeno quando o orçamento aperta.
        /// </summary>
        static readonly string[] PertoComStreaming = { "/PipasModelos/", "/PipaRealista", "/AvatarProprio/", "/Personagens/digo_genies2/" };
        // 07/11/2026 (agente QQ, b11; censo da b10 no mínimo: 104 MB de textura de personagem, 53 MB só em quem está ativo fora da tela —
        // Tenis_Digo, Meia_Digo, digo_cabeca_cor, Camiseta_Digo... 1024): as texturas IMPORTADAS das peças do avatar (normal, metal,
        // as do Digo) entram no streaming de mip como as pipas: visto perto, o mip inteiro; fora da tela, o orçamento desce o mip.
        // As que o TingirRoupas lê (Read/Write) e as tingidas em código não entram (não dá).
        /// <summary>Interface (LEI) e dados, por trecho minúsculo do caminho.</summary>
        static readonly string[] Fora = { "/ui/", "/interface", "/icone", "icones", "/hud", "/menu", "/resources/mapa", "/resources/telainicial", "/resources/prologo",
            "/cursor", "/fonte", "/font", "textmesh pro", "logo", "sprite", "botao", "botão", "_ui", "ui_",
            "vat", "lut", "lookup", "ruido", "ruído", "noise", "flow", "distancia", "distância", "_data", "dados" };

        /// <summary>Origem de uma cópia gerada (WebGerado/TexGltf|TexGlb: o nome começa com o GUID do .glb de origem).</summary>
        public static string Origem(string p)
        {
            if (p == null || !p.StartsWith("Assets/WebGerado/")) return p;
            var nome = Path.GetFileName(p);
            if (nome.Length < 33 || nome[32] != '_') return p;
            var g = nome.Substring(0, 32);
            if (!g.All(c => (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f'))) return p;
            var o = AssetDatabase.GUIDToAssetPath(g);
            return string.IsNullOrEmpty(o) ? p : o;
        }

        /// <summary>true = esta textura do cenário deve fazer streaming de mip. <paramref name="caminho"/> = arquivo (ou o .glb de origem).</summary>
        public static bool Quer(string caminho, TextureImporter ti) => Quer(caminho, ti, false);

        /// <summary><paramref name="noBundle"/> = a textura vai para um bundle da cidade (dependência das cenas Addressables): vale
        /// mesmo fora das pastas de cenário (prova do RR, 06/11: 3.125 de 3.127 MB de texturas da cidade sem streaming).</summary>
        public static bool Quer(string caminho, TextureImporter ti, bool noBundle)
        {
            if (ti == null || string.IsNullOrEmpty(caminho)) return false;
            switch (ti.textureType)
            {
                case TextureImporterType.Default: case TextureImporterType.NormalMap: break;
                default: return false;   // Sprite, GUI, Cursor, Lightmap, DirectionalLightmap, Shadowmask, Cookie, SingleChannel
            }
            string o = Origem(caminho), l = o.ToLowerInvariant(), a = caminho.ToLowerInvariant();
            bool pipa = PertoComStreaming.Any(o.Contains) || PertoComStreaming.Any(caminho.Contains);
            if (ti.isReadable || ti.filterMode == FilterMode.Point || !ti.mipmapEnabled || ti.textureShape != TextureImporterShape.Texture2D || (ti.ignoreMipmapLimit && !pipa)) return false;
            if (pipa) return !Fora.Any(x => l.Contains(x) || a.Contains(x));
            if (!noBundle && !Cenario.Any(o.Contains) && !Cenario.Any(caminho.Contains)) return false;
            if (Perto.Any(o.Contains) || Perto.Any(caminho.Contains)) return false;
            if (Fora.Any(x => l.Contains(x) || a.Contains(x))) return false;
            if (UsadaSemUV().Contains(o) || UsadaSemUV().Contains(caminho)) return false;
            return true;
        }

        // 05/12/2026 (Eduardo: "grama sem textura" na compilação; chão do lago bege liso no .exe de 05/12 01:42): os chãos com
        // textura projetada por coordenada de mundo (sem UV) — e os pedaços de piso por célula (WebSetoresCenas) nem têm UV0 — não
        // dão ao streaming de mip como medir a resolução pedida: a textura que só eles usam (areia_cor, cascalho_cor do lago) fica
        // no menor mip = uma cor só. As texturas dos materiais destes shaders ficam fora do streaming (mip inteiro sempre).
        /// <summary>Shaders que leem textura por XZ de mundo, sem UV.</summary>
        static readonly string[] ShadersSemUV = { "PipaVerse/TerrenoMistura", "PipaVerse/ChaoNatural", "PipaVerse/ChaoTerraGrama", "PipaVerse/PisoPraca" };
        static HashSet<string> semUV;

        /// <summary>Caminhos das texturas usadas por materiais de <see cref="ShadersSemUV"/> (calculado uma vez por sessão do editor).</summary>
        public static HashSet<string> UsadaSemUV()
        {
            if (semUV != null) return semUV;
            semUV = new HashSet<string>();
            foreach (var g in AssetDatabase.FindAssets("t:Material", new[] { "Assets" }))
            {
                var mp = AssetDatabase.GUIDToAssetPath(g);
                var m = AssetDatabase.LoadAssetAtPath<Material>(mp);
                if (m == null || m.shader == null || !ShadersSemUV.Contains(m.shader.name)) continue;
                foreach (var nome in m.GetTexturePropertyNames())
                {
                    var t = m.GetTexture(nome); if (t == null) continue;
                    var tp = AssetDatabase.GetAssetPath(t); if (!string.IsNullOrEmpty(tp)) semUV.Add(tp);
                }
            }
            Debug.Log($"[WebStreamingMip] {semUV.Count} texturas de chão sem UV ficam fora do streaming: {string.Join(", ", semUV.Select(Path.GetFileName))}");
            return semUV;
        }

        /// <summary>Passo do pipeline: aplica <see cref="Quer"/> em todas as texturas importadas das pastas de cenário (em lotes).</summary>
        [MenuItem("Pipa Verse/Web/2e Streaming de mip do cenário")]
        public static string Aplicar()
        {
            var relogio = System.Diagnostics.Stopwatch.StartNew();
            semUV = null; UsadaSemUV();   // 05/12: calcula antes do StartAssetEditing (lê materiais)
            var pastas = new[] { "Assets" };
            // o que vai para os bundles: dependências das cenas e entradas do Addressables (cidade + 603 setores)
            var raizes = new List<string>();
            var aa = UnityEditor.AddressableAssets.AddressableAssetSettingsDefaultObject.Settings;
            if (aa != null) foreach (var g in aa.groups) { if (g == null) continue; foreach (var e in g.entries) if (!string.IsNullOrEmpty(e.AssetPath) && !AssetDatabase.IsValidFolder(e.AssetPath)) raizes.Add(e.AssetPath); }
            aa = null;
            var noBundle = new HashSet<string>(AssetDatabase.GetDependencies(raizes.Distinct().ToArray(), true));
            var lista = AssetDatabase.FindAssets("t:Texture2D", pastas).Select(AssetDatabase.GUIDToAssetPath).Distinct()
                .Where(p => !p.EndsWith(".asset") && (noBundle.Contains(p) || Cenario.Any(p.Contains) || Cenario.Any(Origem(p).Contains) || PertoComStreaming.Any(p.Contains))).ToList();
            int ligadas = 0, desligadas = 0, iguais = 0, lote = 0;
            for (int i = 0; i < lista.Count; i += 64)
            {
                AssetDatabase.StartAssetEditing();
                try
                {
                    foreach (var p in lista.Skip(i).Take(64))
                    {
                        if (!(AssetImporter.GetAtPath(p) is TextureImporter ti)) continue;
                        bool q = Quer(p, ti, noBundle.Contains(p));
                        if (ti.streamingMipmaps == q) { iguais++; continue; }
                        ti.streamingMipmaps = q; ti.streamingMipmapsPriority = 0;
                        if (q) ligadas++; else desligadas++;
                        ti.SaveAndReimport();
                    }
                }
                finally { AssetDatabase.StopAssetEditing(); }
                if (++lote % 8 == 0) { System.GC.Collect(); EditorUtility.UnloadUnusedAssetsImmediate(); }
            }
            // texturas .asset (geradas, ex. atlas_setores) que vão para os bundles: m_StreamingMipmaps no próprio asset
            int assets = 0;
            foreach (var p in noBundle.Where(p => p.EndsWith(".asset") && p.StartsWith("Assets/") && AssetDatabase.GetMainAssetTypeAtPath(p) == typeof(Texture2D)))
            {
                var l = p.ToLowerInvariant();
                if (Perto.Any(p.Contains) || Fora.Any(l.Contains)) continue;
                var t = AssetDatabase.LoadAssetAtPath<Texture2D>(p);
                if (t == null || t.isReadable || t.mipmapCount <= 1 || t.filterMode == FilterMode.Point) continue;
                using (var so = new SerializedObject(t))
                {
                    var pr = so.FindProperty("m_StreamingMipmaps"); if (pr == null || pr.boolValue) continue;
                    pr.boolValue = true; so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(t); assets++;
                }
            }
            AssetDatabase.SaveAssets();
            var semStream = lista.Where(p => noBundle.Contains(p) && AssetImporter.GetAtPath(p) is TextureImporter t && !t.streamingMipmaps).ToList();
            int com = lista.Count(p => AssetImporter.GetAtPath(p) is TextureImporter t && t.streamingMipmaps);
            var txt = $"streaming de mip do cenário em {relogio.Elapsed.TotalSeconds:F0} s: {lista.Count} texturas nas pastas de cenário; ligadas agora {ligadas}, desligadas {desligadas}, já certas {iguais}; com streaming no fim: {com}; .asset ligadas {assets}; " +
                      $"nos bundles sem streaming (UI/personagem/dados): {semStream.Count}" + System.Environment.NewLine + string.Join(System.Environment.NewLine, semStream.Take(300));
            File.WriteAllText(Rel + "relatorio_streaming_mip.txt", txt);
            Debug.Log("[Web] " + txt);
            return txt;
        }
    }
}
#endif
