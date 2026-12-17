#if GENIES_PACOTE
using System;
using Cysharp.Threading.Tasks;
using Genies.Sdk;
using UnityEngine;

namespace PipaVerse.Avatares
{
    /// <summary>
    /// Diagnóstico do carregamento de avatar Genies (passo a passo, com tempo).
    /// Uso em Play: DiagGenies.Rodar("default" | "test" | json). Estado em DiagGenies.Relato.
    /// </summary>
    /// <summary>Dispara o diagnóstico de dentro do laço do jogo (contexto de runtime).</summary>
    public class DiagGeniesRunner : MonoBehaviour
    {
        public string modo = "test";
        void Start()
        {
            if (modo == "catalogo") { DiagGenies.Catalogo().Forget(); return; }
            if (modo == "icones") { DiagGenies.IconesCabelo().Forget(); return; }
            if (modo == "icones_roupas") { DiagGenies.IconesRoupas().Forget(); return; }
            if (modo == "cores") { DiagGenies.Cores().Forget(); return; }
                        if (modo == "npcs") { NpcsGenies.Gerar(new Vector3(-6f, 0.08f, 57f)).Forget(); return; }
            if (modo == "criacao")
            {
                // abre a criação de personagem como o botão do menu faria
                var jogo = FindFirstObjectByType<Jogo>();
                typeof(Jogo).GetMethod("AbrirCriacao", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)?.Invoke(jogo, null);
                return;
            }
            DiagGenies.Rodar(modo);
        }
    }

    public static class DiagGenies
    {
        public static string Relato = "";
        static float t0;

        static void Log(string s)
        {
            var linha = $"[{Time.realtimeSinceStartup - t0:F1}s] {s}";
            Relato += linha + "\n";
            Debug.Log("DiagGenies " + linha);
        }

        public static void Rodar(string modo) => RodarAsync(modo).Forget();

        /// <summary>Salva os ícones de uma lista (cabelos) numa folha numerada: icones_cabelo.png.</summary>
        public static async UniTaskVoid IconesCabelo()
        {
            Relato = ""; t0 = Time.realtimeSinceStartup;
            try
            {
                await AvatarSdk.InitializeAsync();
                if (!AvatarSdk.IsLoggedIn) await AvatarSdk.StartLoginAnonymousAsync();
                var l = await AvatarSdk.GetDefaultHairAssets(HairType.Hair);
                const int c = 128, col = 12;
                int lin = (l.Count + col - 1) / col;
                var folha = new Texture2D(col * c, lin * c, TextureFormat.RGBA32, false);
                var fundo = new Color32[col * c * lin * c];
                for (int i = 0; i < fundo.Length; i++) fundo[i] = new Color32(60, 60, 60, 255);
                folha.SetPixels32(fundo);
                var rt = RenderTexture.GetTemporary(c, c, 0);
                for (int i = 0; i < l.Count; i++)
                {
                    var sp = l[i].Icon;
                    if (sp == null || sp.texture == null) continue;
                    var tr = sp.textureRect;
                    var sc = new Vector2(tr.width / sp.texture.width, tr.height / sp.texture.height);
                    var of = new Vector2(tr.x / sp.texture.width, tr.y / sp.texture.height);
                    Graphics.Blit(sp.texture, rt, sc, of);
                    var prev = RenderTexture.active; RenderTexture.active = rt;
                    int x = (i % col) * c, y = (lin - 1 - i / col) * c;
                    folha.ReadPixels(new Rect(0, 0, c, c), x, y);
                    RenderTexture.active = prev;
                }
                RenderTexture.ReleaseTemporary(rt);
                folha.Apply();
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(Application.persistentDataPath, "icones_cabelo.png"), folha.EncodeToPNG());
                Log("ícones: " + l.Count);
            }
            catch (Exception e) { Log("EXCEÇÃO ícones: " + e.Message); }
        }

        /// <summary>Folha com o ícone de cada roupa do catálogo padrão, por categoria (icones_roupas_&lt;cat&gt;.png), índice na lista.</summary>
        public static async UniTaskVoid IconesRoupas()
        {
            Relato = ""; t0 = Time.realtimeSinceStartup;
            try
            {
                await AvatarSdk.InitializeAsync();
                if (!AvatarSdk.IsLoggedIn) await AvatarSdk.StartLoginAnonymousAsync();
                foreach (WearablesCategory cat in Enum.GetValues(typeof(WearablesCategory)))
                {
                    if (cat == WearablesCategory.All) continue;
                    var l = await AvatarSdk.GetDefaultWearablesByCategoryAsync(cat);
                    if (l.Count == 0) continue;
                    const int c = 160, col = 8;
                    int lin = (l.Count + col - 1) / col;
                    var folha = new Texture2D(col * c, lin * c, TextureFormat.RGBA32, false);
                    var fundo = new Color32[col * c * lin * c];
                    for (int i = 0; i < fundo.Length; i++) fundo[i] = new Color32(200, 200, 200, 255);
                    folha.SetPixels32(fundo);
                    var rt = RenderTexture.GetTemporary(c, c, 0);
                    for (int i = 0; i < l.Count; i++)
                    {
                        var sp = l[i].Icon;
                        if (sp == null || sp.texture == null) continue;
                        var tr = sp.textureRect;
                        Graphics.Blit(sp.texture, rt, new Vector2(tr.width / sp.texture.width, tr.height / sp.texture.height), new Vector2(tr.x / sp.texture.width, tr.y / sp.texture.height));
                        var prev = RenderTexture.active; RenderTexture.active = rt;
                        folha.ReadPixels(new Rect(0, 0, c, c), (i % col) * c, (lin - 1 - i / col) * c);
                        RenderTexture.active = prev;
                    }
                    RenderTexture.ReleaseTemporary(rt);
                    folha.Apply();
                    System.IO.File.WriteAllBytes(System.IO.Path.Combine(Application.persistentDataPath, "icones_roupas_" + cat + ".png"), folha.EncodeToPNG());
                    var nomes = "";
                    for (int i = 0; i < l.Count; i++) nomes += i + "=" + l[i].Name + "; ";
                    Log(cat + ": " + nomes);
                }
                Log("FIM");
            }
            catch (Exception e) { Log("EXCEÇÃO roupas: " + e.Message); }
        }

        public static async UniTaskVoid Cores()
        {
            Relato = ""; t0 = Time.realtimeSinceStartup;
            await AvatarSdk.InitializeAsync();
            if (!AvatarSdk.IsLoggedIn) await AvatarSdk.StartLoginAnonymousAsync();
            foreach (var ct in new[] { ColorType.Hair, ColorType.Skin })
            {
                var l = await AvatarSdk.GetDefaultColorsAsync(ct);
                var sb = ct + ":";
                for (int i = 0; i < l.Count; i++)
                {
                    Color[] h = l[i] switch { HairColor c => c.Hexes, SkinColor c => c.Hexes, _ => null };
                    sb += $" {i}=#{(h != null && h.Length > 0 ? ColorUtility.ToHtmlStringRGB(h[0]) : "?")}";
                }
                Log(sb);
            }
        }

        /// <summary>Lista o catálogo padrão (roupas por categoria, cabelos, cores) em catalogo_genies.txt.</summary>
        public static async UniTaskVoid Catalogo()
        {
            Relato = ""; t0 = Time.realtimeSinceStartup;
            var sb = new System.Text.StringBuilder();
            try
            {
                await AvatarSdk.InitializeAsync();
                if (!AvatarSdk.IsLoggedIn) await AvatarSdk.StartLoginAnonymousAsync();
                foreach (WearablesCategory cat in Enum.GetValues(typeof(WearablesCategory)))
                {
                    if (cat == WearablesCategory.All) continue;
                    var l = await AvatarSdk.GetDefaultWearablesByCategoryAsync(cat);
                    sb.AppendLine($"## {cat} ({l.Count})");
                    foreach (var w in l) sb.AppendLine($"{w.AssetId}	{w.Name}	{w.Category}");
                }
                foreach (HairType ht in new[] { HairType.Hair, HairType.FacialHair, HairType.Eyebrows })
                {
                    var l = await AvatarSdk.GetDefaultHairAssets(ht);
                    sb.AppendLine($"## Cabelo {ht} ({l.Count})");
                    foreach (var w in l) sb.AppendLine($"{w.AssetId}	{w.Name}");
                }
                foreach (ColorType ct in new[] { ColorType.Skin, ColorType.Hair, ColorType.Eyes })
                {
                    var l = await AvatarSdk.GetDefaultColorsAsync(ct);
                    sb.AppendLine($"## Cor {ct} ({l.Count})");
                }
                var dir = System.IO.Path.Combine(Application.persistentDataPath, "catalogo_genies.txt");
                System.IO.File.WriteAllText(dir, sb.ToString());
                Log("catálogo salvo em " + dir);
            }
            catch (Exception e) { Log("EXCEÇÃO catálogo: " + e.Message); }
        }

        static async UniTaskVoid RodarAsync(string modo)
        {
            Relato = "";
            t0 = Time.realtimeSinceStartup;
            try
            {
                Log("InitializeAsync...");
                var ini = await AvatarSdk.InitializeAsync();
                Log("InitializeAsync = " + ini + " logado=" + AvatarSdk.IsLoggedIn + " anon=" + AvatarSdk.IsLoggedInAnonymously);
                if (!AvatarSdk.IsLoggedIn)
                {
                    var (ok, motivo) = await AvatarSdk.StartLoginAnonymousAsync();
                    Log("login anônimo = " + ok + " " + motivo);
                }
                Log("carregando avatar " + modo + "...");
                ManagedAvatar av;
                Action<ManagedAvatar> fim = a => Log("OnLoadingComplete (qualidade final)");
                if (modo == "test")
                    av = await AvatarSdk.LoadAvatarAsync(new LoadAvatarOptions.Test { AvatarName = "Diag", OnLoadingComplete = fim, TargetLods = new[] { AvatarLods.Low } });
                else if (modo == "default")
                    av = await AvatarSdk.LoadAvatarAsync(new LoadAvatarOptions.Default { AvatarName = "Diag", OnLoadingComplete = fim, TargetLods = new[] { AvatarLods.Low } });
                else
                    av = await AvatarSdk.LoadAvatarAsync(new LoadAvatarOptions.ByDefinition { DefinitionToLoad = modo, AvatarName = "Diag", OnLoadingComplete = fim, TargetLods = new[] { AvatarLods.Low } });
                if (av == null) { Log("LoadAvatarAsync devolveu null"); return; }
                var rs = av.Root != null ? av.Root.GetComponentsInChildren<Renderer>(true).Length : -1;
                Log($"LoadAvatarAsync voltou: root={(av.Root != null ? av.Root.name : "null")} renderers={rs} animator={(av.Animator != null)} human={(av.Animator != null && av.Animator.avatar != null && av.Animator.avatar.isHuman)} completo={av.IsLoadingComplete}");
            }
            catch (Exception e)
            {
                Log("EXCEÇÃO: " + e.GetType().Name + ": " + e.Message);
            }
        }
    }
}
#endif
