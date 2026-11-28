#if UNITY_EDITOR && GENIES_PACOTE
using System;
using System.Collections.Generic;
using System.IO;
using Cysharp.Threading.Tasks;
using Genies.Sdk;
using UnityEngine;

namespace PipaVerse.EditorTools
{
    /// <summary>
    /// Em Play: salva o catálogo padrão da Genies (roupas por categoria, cabelos,
    /// barbas) em tools/artforge/catalogo/ — uma folha de ícones numerada por
    /// categoria e uma lista em texto — para escolher as peças de cada morador.
    /// </summary>
    public static class CatalogoGenies
    {
        static string Pasta => Path.Combine(ArtForgeNpcs.Pasta, "catalogo");

        public static void Salvar() => SalvarAsync().Forget();

        static Texture2D Legivel(Sprite s)
        {
            if (s == null) return null;
            var t = s.texture;
            var r = s.textureRect;
            var rt = RenderTexture.GetTemporary(t.width, t.height, 0);
            Graphics.Blit(t, rt);
            var ant = RenderTexture.active; RenderTexture.active = rt;
            var o = new Texture2D((int)r.width, (int)r.height, TextureFormat.RGBA32, false);
            o.ReadPixels(new Rect(r.x, t.height - r.y - r.height, r.width, r.height), 0, 0);
            o.Apply(); RenderTexture.active = ant; RenderTexture.ReleaseTemporary(rt);
            return o;
        }

        static void Folha(string nome, List<(string rotulo, Sprite icone)> itens)
        {
            const int C = 8, T = 128;
            int linhas = Mathf.Max(1, (itens.Count + C - 1) / C);
            var folha = new Texture2D(C * T, linhas * T, TextureFormat.RGBA32, false);
            var fundo = new Color32[C * T * linhas * T];
            for (int i = 0; i < fundo.Length; i++) fundo[i] = new Color32(235, 235, 235, 255);
            folha.SetPixels32(fundo);
            for (int i = 0; i < itens.Count; i++)
            {
                var tex = Legivel(itens[i].icone);
                if (tex == null) continue;
                int x0 = (i % C) * T, y0 = (linhas - 1 - i / C) * T;
                for (int y = 0; y < T; y++)
                    for (int x = 0; x < T; x++)
                    {
                        var c = tex.GetPixelBilinear((x + 0.5f) / T, (y + 0.5f) / T);
                        var b = folha.GetPixel(x0 + x, y0 + y);
                        folha.SetPixel(x0 + x, y0 + y, Color.Lerp(b, c, c.a));
                    }
            }
            folha.Apply();
            File.WriteAllBytes(Path.Combine(Pasta, nome + ".png"), folha.EncodeToPNG());
        }

        static async UniTaskVoid SalvarAsync()
        {
            Directory.CreateDirectory(Pasta);
            var txt = new System.Text.StringBuilder();
            try
            {
                await AvatarSdk.InitializeAsync();
                if (!AvatarSdk.IsLoggedIn) await AvatarSdk.StartLoginAnonymousAsync();
                foreach (WearablesCategory cat in Enum.GetValues(typeof(WearablesCategory)))
                {
                    if (cat == WearablesCategory.All) continue;
                    var l = await AvatarSdk.GetDefaultWearablesByCategoryAsync(cat);
                    var itens = new List<(string, Sprite)>();
                    txt.AppendLine("== " + cat + " (" + (l?.Count ?? 0) + ")");
                    if (l != null) for (int i = 0; i < l.Count; i++) { txt.AppendLine(i + ": " + l[i].Name + " | " + l[i].AssetId); itens.Add((l[i].Name, l[i].Icon)); }
                    Folha("roupas_" + cat, itens);
                }
                foreach (var ht in new[] { HairType.Hair, HairType.FacialHair })
                {
                    var l = await AvatarSdk.GetDefaultHairAssets(ht);
                    var itens = new List<(string, Sprite)>();
                    txt.AppendLine("== " + ht + " (" + (l?.Count ?? 0) + ")");
                    if (l != null) for (int i = 0; i < l.Count; i++) { txt.AppendLine(i + ": " + l[i].Name); itens.Add((l[i].Name, l[i].Icon)); }
                    Folha("cabelo_" + ht, itens);
                }
                txt.AppendLine("FIM");
            }
            catch (Exception e) { txt.AppendLine("EXCECAO " + e); }
            File.WriteAllText(Path.Combine(Pasta, "catalogo.txt"), txt.ToString());
        }
    }
}
#endif
