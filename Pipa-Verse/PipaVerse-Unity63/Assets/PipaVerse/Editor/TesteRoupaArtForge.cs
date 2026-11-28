#if UNITY_EDITOR && GENIES_PACOTE
using System;
using System.IO;
using Cysharp.Threading.Tasks;
using Genies.Sdk;
using UnityEngine;

namespace PipaVerse.EditorTools
{
    /// <summary>
    /// Teste (em Play): carrega um morador Genies e tenta vestir uma roupa gerada
    /// no ArtForge pelo ID. Grava o relato em tools/artforge/teste_roupa.json.
    /// </summary>
    public static class TesteRoupaArtForge
    {
        public static GameObject Ultimo;

        /// <summary>Entrada sem UniTask (para comandos do editor).</summary>
        public static void Iniciar(string slugMorador, string[] idsRoupa, Vector3 posicao) => Vestir(slugMorador, idsRoupa, posicao).Forget();

        static string relatoLogin = "";
        static void LogL(string s) { relatoLogin += s + "\n"; File.WriteAllText(Path.Combine(ArtForgeNpcs.Pasta, "teste_login.txt"), relatoLogin); }

        /// <summary>Sai do login anônimo e pede o código por e-mail (conta Genies do Eduardo).</summary>
        public static void PedirCodigo(string email) => PedirCodigoAsync(email).Forget();
        static async UniTaskVoid PedirCodigoAsync(string email)
        {
            relatoLogin = "";
            try
            {
                await AvatarSdk.InitializeAsync();
                if (AvatarSdk.IsLoggedIn) { LogL("saindo do login atual (anonimo=" + AvatarSdk.IsLoggedInAnonymously + ")"); await AvatarSdk.LogOutAsync(); }
                var r = await AvatarSdk.StartLoginEmailOtpAsync(email);
                LogL("codigo pedido: ok=" + r.succeeded + " " + r.failReason);
            }
            catch (Exception e) { LogL("EXCECAO " + e.Message); }
        }

        /// <summary>Envia o código e lista as roupas do inventário da conta.</summary>
        public static void EnviarCodigo(string codigo) => EnviarCodigoAsync(codigo).Forget();
        static async UniTaskVoid EnviarCodigoAsync(string codigo)
        {
            try
            {
                var r = await AvatarSdk.SubmitEmailOtpCodeAsync(codigo);
                LogL("login: ok=" + r.succeeded + " " + r.failReason + " anonimo=" + AvatarSdk.IsLoggedInAnonymously + " usuario=" + await AvatarSdk.GetUserNameAsync());
                foreach (UserWearablesCategory c in Enum.GetValues(typeof(UserWearablesCategory)))
                {
                    if (c == UserWearablesCategory.All) continue;
                    var l = await AvatarSdk.GetUserWearablesByCategoryAsync(c, true);
                    LogL(c + ": " + (l == null ? "null" : string.Join(" | ", l.ConvertAll(w => w.AssetId + " = " + w.Name))));
                }
                LogL("FIM");
            }
            catch (Exception e) { LogL("EXCECAO " + e.Message); }
        }

        /// <summary>
        /// Exporta o avatar Genies do morador SEM roupas (corpo + esqueleto + pesos) em FBX,
        /// para fazer o rig das roupas do ArtForge no Blender.
        /// </summary>
        public static void ExportarCorpo(string slug, string saidaFbx) => ExportarCorpoAsync(slug, saidaFbx).Forget();
        static async UniTaskVoid ExportarCorpoAsync(string slug, string saidaFbx)
        {
            relatoLogin = "";
            try
            {
                await AvatarSdk.InitializeAsync();
                if (!AvatarSdk.IsLoggedIn) await AvatarSdk.StartLoginAnonymousAsync();
                var def = Resources.Load<TextAsset>("GeniesNpcs/" + slug).text;
                PipaVerse.Avatares.GeniesCdnLocal.Garantir();
                // sem roupas: fica só o que não é WardrobeGear (corpo, olhos) + o cabelo (vem como WardrobeGear "rec...")
                var semRoupa = System.Text.RegularExpressions.Regex.Replace(def, "\"WardrobeGear/[0-9a-f]{16}\",?", "");
                semRoupa = semRoupa.Replace(",]", "]");
                var av = await AvatarSdk.LoadAvatarAsync(new LoadAvatarOptions.ByDefinition { DefinitionToLoad = semRoupa, AvatarName = "Corpo_" + slug, TargetLods = new[] { AvatarLods.Low } });
                // o esqueleto fica pronto antes da malha (igual ao AvatarJogador): espera os vértices
                float espera = 0f;
                bool TemMalha() { foreach (var r in av.Root.GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (r.sharedMesh != null && r.sharedMesh.vertexCount > 50) return true; return false; }
                while (!TemMalha() && espera < 90f) { await UniTask.Delay(250); espera += 0.25f; }
                LogL("malha apos " + espera + " s");
                await UniTask.Delay(1500);
                if (av.Animator != null) av.Animator.enabled = false; // pose de repouso
                av.Root.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                LogL("definicao sem roupa: " + av.GetDefinition());
                var malhas = "";
                foreach (var smr in av.Root.GetComponentsInChildren<SkinnedMeshRenderer>(true)) malhas += smr.name + "(" + smr.sharedMesh?.vertexCount + "); ";
                LogL("malhas: " + malhas);
                // dados do corpo no espaço da própria malha (para converter as roupas do Blender)
                var corpo = av.Root.GetComponentsInChildren<SkinnedMeshRenderer>(true)[0];
                var sb = new System.Text.StringBuilder();
                sb.Append("{\"smr\":\"").Append(corpo.name).Append("\",\"ossos\":[");
                for (int i = 0; i < corpo.bones.Length; i++) sb.Append(i > 0 ? "," : "").Append('"').Append(corpo.bones[i] ? corpo.bones[i].name : "").Append('"');
                sb.Append("],\"vertices\":[");
                var vs = corpo.sharedMesh.vertices;
                for (int i = 0; i < vs.Length; i++) sb.Append(i > 0 ? "," : "").Append(vs[i].x.ToString("R", System.Globalization.CultureInfo.InvariantCulture)).Append(',').Append(vs[i].y.ToString("R", System.Globalization.CultureInfo.InvariantCulture)).Append(',').Append(vs[i].z.ToString("R", System.Globalization.CultureInfo.InvariantCulture));
                sb.Append("]}");
                File.WriteAllText(Path.ChangeExtension(saidaFbx, ".corpo.json"), sb.ToString());
                LogL("corpo: " + corpo.name + " ossos=" + corpo.bones.Length + " vertices=" + vs.Length);
                Directory.CreateDirectory(Path.GetDirectoryName(saidaFbx));
#if FBX_EXPORTER   // 14/10: o pacote FBX Exporter saiu do projeto; sem ele o teste só grava o .corpo.json
                UnityEditor.Formats.Fbx.Exporter.ModelExporter.ExportObject(saidaFbx, av.Root.gameObject,
                    new UnityEditor.Formats.Fbx.Exporter.ExportModelOptions { ExportFormat = UnityEditor.Formats.Fbx.Exporter.ExportFormat.Binary }); // o Blender so le FBX binario
#endif
                LogL("exportado: " + saidaFbx + " existe=" + File.Exists(saidaFbx));
                LogL("FIM");
            }
            catch (Exception e) { LogL("EXCECAO " + e); }
        }

        /// <summary>Reconecta pela sessão salva e lista TODAS as roupas da conta (sem filtro de categoria).</summary>
        public static void ListarTudo() => ListarTudoAsync().Forget();
        static async UniTaskVoid ListarTudoAsync()
        {
            relatoLogin = "";
            try
            {
                await AvatarSdk.InitializeAsync();
                if (!AvatarSdk.IsLoggedIn || AvatarSdk.IsLoggedInAnonymously)
                {
                    if (AvatarSdk.IsLoggedIn) await AvatarSdk.LogOutAsync();
                    var r = await AvatarSdk.TryInstantLoginAsync();
                    LogL("login instantaneo: " + r.isLoggedIn + " " + r.username);
                }
                LogL("anonimo=" + AvatarSdk.IsLoggedInAnonymously + " id=" + await AvatarSdk.GetUserIdAsync());
                var l = await AvatarSdk.GetUserWearablesByCategoryAsync(UserWearablesCategory.All, true);
                LogL("todas: " + (l == null ? "null" : l.Count + " -> " + string.Join(" | ", l.ConvertAll(w => w.AssetId + " = " + w.Name + " [" + w.Category + "]"))));
                LogL("FIM");
            }
            catch (Exception e) { LogL("EXCECAO " + e.Message); }
        }

        /// <summary>Carrega o morador, veste as peças do inventário (por AssetId) e salva a definição.</summary>
        public static void VestirInventario(string slug, string[] assetIds, Vector3 pos) => VestirInventarioAsync(slug, assetIds, pos).Forget();
        static async UniTaskVoid VestirInventarioAsync(string slug, string[] assetIds, Vector3 pos)
        {
            try
            {
                var def = Resources.Load<TextAsset>("GeniesNpcs/" + slug).text;
                var av = await AvatarSdk.LoadAvatarAsync(new LoadAvatarOptions.ByDefinition { DefinitionToLoad = def, AvatarName = "Inv_" + slug });
                av.Root.transform.position = pos;
                Ultimo = av.Root.gameObject;
                foreach (var id in assetIds)
                {
                    try { await AvatarSdk.EquipWearableByWearableIdAsync(av, id); LogL("vestiu " + id); }
                    catch (Exception e) { LogL("falhou " + id + ": " + e.Message); }
                }
                var nova = av.GetDefinition();
                File.WriteAllText(Path.Combine(ArtForgeNpcs.Pasta, slug + "_teste.json"), nova);
                LogL("definicao salva: " + slug + "_teste.json");
                LogL("FIM_VESTIR");
            }
            catch (Exception e) { LogL("EXCECAO " + e.Message); }
        }

        /// <summary>Volta para o login anônimo (como no jogo) e carrega a definição salva.</summary>
        public static void TestarAnonimo(string slug, Vector3 pos) => TestarAnonimoAsync(slug, pos).Forget();
        static async UniTaskVoid TestarAnonimoAsync(string slug, Vector3 pos)
        {
            try
            {
                await AvatarSdk.LogOutAsync();
                var r = await AvatarSdk.StartLoginAnonymousAsync();
                LogL("anonimo: ok=" + r.succeeded + " " + r.failReason);
                var def = File.ReadAllText(Path.Combine(ArtForgeNpcs.Pasta, slug + "_teste.json"));
                var av = await AvatarSdk.LoadAvatarAsync(new LoadAvatarOptions.ByDefinition { DefinitionToLoad = def, AvatarName = "Anon_" + slug });
                av.Root.transform.position = pos;
                var mats = "";
                foreach (var smr in av.Root.GetComponentsInChildren<SkinnedMeshRenderer>(true)) mats += smr.name + "; ";
                LogL("carregou no anonimo. definicao: " + av.GetDefinition());
                LogL("malhas: " + mats);
                LogL("FIM_ANONIMO");
            }
            catch (Exception e) { LogL("EXCECAO " + e.Message); }
        }

        public static async UniTaskVoid Vestir(string slugMorador, string[] idsRoupa, Vector3 posicao)
        {
            var relato = "";
            void Log(string s) { relato += s + "\n"; File.WriteAllText(Path.Combine(ArtForgeNpcs.Pasta, "teste_roupa.txt"), relato); }
            try
            {
                await AvatarSdk.InitializeAsync();
                if (!AvatarSdk.IsLoggedIn) await AvatarSdk.StartLoginAnonymousAsync();
                Log("logado=" + AvatarSdk.IsLoggedIn);
                var def = Resources.Load<TextAsset>("GeniesNpcs/" + slugMorador)?.text;
                var av = def != null
                    ? await AvatarSdk.LoadAvatarAsync(new LoadAvatarOptions.ByDefinition { DefinitionToLoad = def, AvatarName = "Teste_" + slugMorador })
                    : await AvatarSdk.LoadAvatarAsync(new LoadAvatarOptions.Default { AvatarName = "Teste_" + slugMorador });
                if (av == null) { Log("avatar nao carregou"); return; }
                Ultimo = av.Root.gameObject;
                av.Root.transform.position = posicao;
                Log("antes: " + av.GetDefinition());
                foreach (var id in idsRoupa)
                {
                    try { await AvatarSdk.EquipWearableByWearableIdAsync(av, id); Log("equipou " + id); }
                    catch (Exception e) { Log("falhou " + id + ": " + e.Message); }
                }
                Log("depois: " + av.GetDefinition());
                var cat = await AvatarSdk.GetUserWearablesByCategoryAsync(UserWearablesCategory.Shirt, true);
                Log("camisetas do usuario (login atual): " + (cat == null ? "null" : string.Join(", ", cat.ConvertAll(w => w.AssetId + "/" + w.Name))));
                Log("FIM");
            }
            catch (Exception e) { Log("EXCECAO " + e); }
        }
    }
}
#endif
