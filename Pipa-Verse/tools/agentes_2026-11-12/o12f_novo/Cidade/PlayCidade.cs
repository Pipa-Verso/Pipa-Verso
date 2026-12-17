#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PipaVerse.EditorTools.Cidade
{
    /// <summary>
    /// o12f (12/11/2026): Play do editor com a cidade em pedaços (núcleo gerado + StreamingSetores), como na build.
    /// <list type="bullet">
    /// <item>Com a ReeloCity (fonte) aberta, o Play começa pelo núcleo gerado (<see cref="EditorSceneManager.playModeStartScene"/>): a
    /// fonte sai da memória durante o Play e volta ao sair (o Unity faz isso).</item>
    /// <item>Com a Abertura/Quarto aberta, o menu leva à cidade pelo Addressables ("ReeloCity" = núcleo gerado), como na build.</item>
    /// <item>Modo (menu Pipa Verse › Cidade): Automático = setores só se os derivados estão em dia com a fonte (senão a cidade inteira,
    /// como antes, com um aviso no Console); Sempre setores = mesmo desatualizados; Cidade inteira = como antes de 12/11.</item>
    /// </list>
    /// A decisão vai para o runtime por <see cref="SessionState"/> (<see cref="CHAVE_USAR"/>), que o CargaCidade.Enderecavel lê no editor.
    /// Sem derivados neste projeto (ex.: a cópia Web), nada muda.
    /// </summary>
    [InitializeOnLoad]
    public static class PlayCidade
    {
        /// <summary>Lido por PipaVerse.CargaCidade.Enderecavel (só no editor): false = a cidade vem inteira das cenas do build.</summary>
        public const string CHAVE_USAR = "PipaVerse.Cidade.UsarSetores";
        public enum Modo { Automatico = 0, SempreSetores = 1, CidadeInteira = 2 }
        static string ChaveModo => "PipaVerse.Cidade.ModoPlay." + PlayerSettings.productGUID;
        public static Modo Atual
        {
            get => (Modo)EditorPrefs.GetInt(ChaveModo, (int)Modo.Automatico);
            set { EditorPrefs.SetInt(ChaveModo, (int)value); Preparar(false); }
        }

        static PlayCidade()
        {
            EditorApplication.playModeStateChanged -= Mudou; EditorApplication.playModeStateChanged += Mudou;
            EditorSceneManager.activeSceneChangedInEditMode -= Trocou; EditorSceneManager.activeSceneChangedInEditMode += Trocou;
            EditorApplication.delayCall += () => { if (!EditorApplication.isPlayingOrWillChangePlaymode) Preparar(false); };
        }

        static void Trocou(Scene a, Scene b) { if (!EditorApplication.isPlayingOrWillChangePlaymode) Preparar(false); }

        static void Mudou(PlayModeStateChange s)
        {
            if (s == PlayModeStateChange.ExitingEditMode) Preparar(true);
        }

        /// <summary>Texto do estado atual (menu Estado).</summary>
        public static string Descricao
        {
            get
            {
                bool usar = Decidir(out var porque);
                return $"modo {Atual}: {(usar ? "cidade em pedaços (núcleo + setores)" : "cidade inteira")} — {porque}";
            }
        }

        static bool Decidir(out string porque)
        {
            if (!GeradorCidade.Existem) { porque = "derivados não gerados"; return false; }
            var m = Atual;
            if (m == Modo.CidadeInteira) { porque = "escolhido no menu (Play com a cidade inteira)"; return false; }
            bool emDia = GeradorCidade.EmDia(out porque);
            if (m == Modo.SempreSetores) { if (!emDia) porque += " — usando assim mesmo (Sempre setores)"; return true; }
            return emDia;
        }

        /// <summary>Acerta a cena inicial do Play e a chave lida pelo runtime.</summary>
        static void Preparar(bool entrando)
        {
            if (!GeradorCidade.Existem)
            {
                // projeto sem derivados (cópia Web, ou apagados): comportamento de sempre
                SessionState.EraseBool(CHAVE_USAR);
                if (EditorSceneManager.playModeStartScene != null && AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene) == GeradorCidade.Nucleo) EditorSceneManager.playModeStartScene = null;
                return;
            }
            bool usar = Decidir(out var porque);
            SessionState.SetBool(CHAVE_USAR, usar);
            var ativa = SceneManager.GetActiveScene();
            SceneAsset inicio = null;
            if (usar && ativa.path == GeradorCidade.Fonte) inicio = AssetDatabase.LoadAssetAtPath<SceneAsset>(GeradorCidade.Nucleo);
            EditorSceneManager.playModeStartScene = inicio;
            if (entrando)
            {
                string como = usar ? (inicio != null ? "Play pelo núcleo gerado (cidade em pedaços)" : "Play pela cena aberta; a cidade virá em pedaços pelo Addressables")
                                   : "Play com a cidade inteira (como antes)";
                if (!usar && Atual == Modo.Automatico && GeradorCidade.Existem) Debug.LogWarning("[Cidade] " + porque + " — " + como + ". Gerar: Pipa Verse › Cidade › Gerar derivados; ou Pipa Verse › Cidade › Play: sempre setores.");
                else Debug.Log("[Cidade] " + como + " — " + porque);
            }
        }

        const string M = "Pipa Verse/Cidade/";
        [MenuItem(M + "Play: automático (setores se em dia)", false, 1)] static void MAuto() => Atual = Modo.Automatico;
        [MenuItem(M + "Play: automático (setores se em dia)", true)] static bool VAuto() { Menu.SetChecked(M + "Play: automático (setores se em dia)", Atual == Modo.Automatico); return !EditorApplication.isPlaying; }
        [MenuItem(M + "Play: sempre setores (mesmo desatualizados)", false, 2)] static void MSempre() => Atual = Modo.SempreSetores;
        [MenuItem(M + "Play: sempre setores (mesmo desatualizados)", true)] static bool VSempre() { Menu.SetChecked(M + "Play: sempre setores (mesmo desatualizados)", Atual == Modo.SempreSetores); return !EditorApplication.isPlaying; }
        [MenuItem(M + "Play com a cidade inteira (como antes)", false, 3)] static void MInteira() => Atual = Modo.CidadeInteira;
        [MenuItem(M + "Play com a cidade inteira (como antes)", true)] static bool VInteira() { Menu.SetChecked(M + "Play com a cidade inteira (como antes)", Atual == Modo.CidadeInteira); return !EditorApplication.isPlaying; }
    }
}
#endif
