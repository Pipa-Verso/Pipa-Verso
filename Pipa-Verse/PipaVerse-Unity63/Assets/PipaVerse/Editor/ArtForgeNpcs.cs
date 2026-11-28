#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Newtonsoft.Json;
using UnityEditor;
using UnityEngine;

namespace PipaVerse.EditorTools
{
    /// <summary>
    /// Ponte para o ArtForge (gerador de roupas da Genies) usada para recriar os
    /// moradores com roupas iguais às imagens de referência do Meshy.
    ///
    /// As classes do ArtForge são internas; aqui elas são chamadas por reflexão,
    /// com a sessão que o Eduardo abriu no Art Forge Hub. Cada chamada é
    /// assíncrona e grava o resultado em Pipa-Verse/tools/artforge/&lt;nome&gt;.json.
    /// </summary>
    public static class ArtForgeNpcs
    {
        public static readonly string Pasta =
            Path.GetFullPath(Path.Combine(Application.dataPath, "../../tools/artforge"));

        static Type Servico() => AppDomain.CurrentDomain.GetAssemblies()
            .SelectMany(a => { try { return a.GetTypes(); } catch { return Type.EmptyTypes; } })
            .FirstOrDefault(t => t.Name == "GeniesArtForgeService");

        static object Cliente()
        {
            var p = Servico()?.GetProperty("ContentClient", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            return p?.GetValue(null);
        }

        /// <summary>
        /// Depois de recompilar, a sessão some da memória: o provedor de configuração
        /// do Hub reconecta sozinho com o token salvo no login (EditorPrefs).
        /// </summary>
        static async Task<object> ClienteConectado()
        {
            var c = Cliente();
            if (c != null && (bool)c.GetType().GetProperty("IsAuthenticated").GetValue(c)) return c;
            var prov = Servico()?.GetProperty("BackendConfigProvider", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(null);
            if (prov == null) return null;
            var t = (Task)prov.GetType().GetMethod("ReloadAsync").Invoke(prov, null);
            await t;
            return Cliente();
        }

        static void Gravar(string nome, object obj)
        {
            Directory.CreateDirectory(Pasta);
            var txt = obj as string ?? JsonConvert.SerializeObject(obj, Formatting.Indented,
                new JsonSerializerSettings { ReferenceLoopHandling = ReferenceLoopHandling.Ignore });
            File.WriteAllText(Path.Combine(Pasta, nome + ".json"), txt);
        }

        /// <summary>Chama um método assíncrono do cliente e grava o resultado (ou o erro).</summary>
        static async void Chamar(string saida, string metodo, params object[] args)
        {
            Gravar(saida, "{\"estado\":\"aguardando\"}");
            object c;
            try { c = await ClienteConectado(); }
            catch (Exception e) { Gravar(saida, new { erro = "reconexao: " + e.GetBaseException().Message }); return; }
            if (c == null) { Gravar(saida, "{\"erro\":\"ArtForge sem sessão: fazer login no Art Forge Hub\"}"); return; }
            var m = c.GetType().GetMethods().First(x => x.Name == metodo && x.GetParameters().Length >= args.Length);
            var ps = m.GetParameters();
            var todos = new object[ps.Length];
            for (int i = 0; i < ps.Length; i++)
                todos[i] = i < args.Length ? args[i] : (ps[i].HasDefaultValue ? ps[i].DefaultValue : null);
            Gravar(saida, "{\"estado\":\"aguardando\"}");
            Task t;
            try { t = (Task)m.Invoke(c, todos); }
            catch (Exception e) { Gravar(saida, new { erro = e.InnerException?.Message ?? e.Message }); return; }
            t.ContinueWith(x =>
            {
                if (x.IsFaulted) { Gravar(saida, new { erro = x.Exception?.GetBaseException().Message }); return; }
                var r = x.GetType().GetProperty("Result")?.GetValue(x);
                Gravar(saida, new { ok = true, resultado = r });
            });
        }

        public static void Config() => Chamar("config", "GetWearableConfigAsync");
        public static void Saldo() => Chamar("saldo", "GetPaymentsBalanceAsync");

        /// <summary>Sobe as imagens de referência (caminhos absolutos).</summary>
        public static void SubirReferencias(string saida, string[] caminhos) =>
            Chamar(saida, "UploadWearableReferenceImagesAsync", (System.Collections.Generic.IReadOnlyList<string>)caminhos);

        /// <summary>Cria a roupa: devolve (assetId, jobId) das imagens de prévia.</summary>
        public static void CriarRoupa(string saida, string descricao, string tipo, string[] refIds, string nome) =>
            Chamar(saida, "CreateWearableAsync", descricao, tipo, refIds, nome);

        public static void Status(string saida, string jobId) => Chamar(saida, "GetJobStatusAsync", jobId);
        public static void Imagens(string saida, string assetId) => Chamar(saida, "GetAssetImagesAsync", assetId);
        public static void CriarModelo(string saida, string assetId, string imageId) =>
            Chamar(saida, "CreateWearableModelAsync", assetId, imageId);
        public static void Modelo(string saida, string assetId) => Chamar(saida, "GetAssetModelAsync", assetId);
        public static void ItemGenies(string saida, string assetId, string modelId) =>
            Chamar(saida, "CreateGameAssetAsync", assetId, modelId);
    }
}
#endif
