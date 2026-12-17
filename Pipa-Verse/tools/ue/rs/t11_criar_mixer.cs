// 18/11/2026 (T11, sons da cidade): cria Assets/PipaVerse/Resources/Audio/MixerPipaVerse.mixer (o projeto não tinha AudioMixer).
// Grupos filhos do Master: Ambiente, Animais, Vozes, Efeitos, Dialogo, UI, Musica (T9), Veiculos (T13). No Master, um Compressor
// rápido (cola a mistura); o teto duro (−1,5 dBFS) é o LimitadorSaida no ouvinte. A API de criação de mixer do editor é interna:
// vai por reflexão (UnityEditor.Audio.AudioMixerController). Idempotente: se o mixer existe, só cria os grupos que faltam.
using System; using System.Linq; using System.Reflection; using System.Text; using UnityEditor; using UnityEngine;
public static class Script
{
    const string PASTA = "Assets/PipaVerse/Resources/Audio", CAMINHO = PASTA + "/MixerPipaVerse.mixer";
    static readonly string[] GRUPOS = { "Ambiente", "Animais", "Vozes", "Efeitos", "Dialogo", "UI", "Musica", "Veiculos" };
    const BindingFlags F = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

    static Type Tipo(string nome) => AppDomain.CurrentDomain.GetAssemblies().Select(a => { try { return a.GetType(nome); } catch { return null; } }).FirstOrDefault(t => t != null);

    public static string Run()
    {
        var sb = new StringBuilder();
        var tC = Tipo("UnityEditor.Audio.AudioMixerController");
        var tG = Tipo("UnityEditor.Audio.AudioMixerGroupController");
        var tE = Tipo("UnityEditor.Audio.AudioMixerEffectController");
        if (tC == null || tG == null || tE == null) return $"tipos não achados C={tC} G={tG} E={tE}";
        if (!AssetDatabase.IsValidFolder(PASTA)) AssetDatabase.CreateFolder("Assets/PipaVerse/Resources", "Audio");
        var ctrl = AssetDatabase.LoadAssetAtPath(CAMINHO, tC);
        if (ctrl == null)
        {
            var criar = tC.GetMethod("CreateMixerControllerAtPath", F);
            if (criar == null) return "sem CreateMixerControllerAtPath; métodos: " + string.Join(",", tC.GetMethods(F).Select(m => m.Name).Distinct());
            ctrl = (UnityEngine.Object)criar.Invoke(null, new object[] { CAMINHO });
            sb.AppendLine("mixer criado: " + CAMINHO);
        }
        else sb.AppendLine("mixer já existia");
        var master = tC.GetProperty("masterGroup", F).GetValue(ctrl);
        var filhos = ((Array)tG.GetProperty("children", F).GetValue(master)).Cast<UnityEngine.Object>().ToList();
        var novoGrupo = tC.GetMethod("CreateNewGroup", F);
        var addFilho = tC.GetMethod("AddChildToParent", F);
        var addVista = tC.GetMethod("AddGroupToCurrentView", F);
        foreach (var nome in GRUPOS)
        {
            if (filhos.Any(c => c.name == nome)) { sb.AppendLine("  grupo já existe: " + nome); continue; }
            object g = null; string passo = "criar";
            try { g = novoGrupo.Invoke(ctrl, new object[] { nome, false }); passo = "filho"; addFilho.Invoke(ctrl, new object[] { g, master }); passo = "vista"; try { addVista?.Invoke(ctrl, new object[] { g }); } catch (Exception e) { sb.AppendLine("  (vista: " + (e.InnerException ?? e).Message + ")"); } }
            catch (Exception e) { sb.AppendLine($"  ERRO {nome} no passo {passo}: {(e.InnerException ?? e).GetType().Name} {(e.InnerException ?? e).Message} {(e.InnerException ?? e).StackTrace}"); return sb.ToString(); }
            sb.AppendLine("  grupo criado: Master/" + nome);
        }
        // Compressor no Master (se ainda não tem)
        var efeitos = ((Array)tG.GetProperty("effects", F).GetValue(master)).Cast<object>().ToList();
        string NomeEf(object e) => (string)tE.GetProperty("effectName", F).GetValue(e);
        sb.AppendLine("  efeitos do Master: " + string.Join(",", efeitos.Select(NomeEf)));
        tC.GetMethod("SanitizeGroupViews", F)?.Invoke(ctrl, null);
        if (!efeitos.Any(e => NomeEf(e) == "Compressor"))
        {
            try
            {
                var ef = Activator.CreateInstance(tE, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, new object[] { "Compressor" }, null);
                tE.GetMethod("PreallocateGUIDs", F)?.Invoke(ef, null);
                AssetDatabase.AddObjectToAsset((UnityEngine.Object)ef, ctrl);
                tG.GetMethod("InsertEffect", F).Invoke(master, new object[] { ef, efeitos.Count });
                var setar = tE.GetMethods(F).FirstOrDefault(m => m.Name == "SetValueForParameter");
                var snap = tC.GetProperty("TargetSnapshot", F)?.GetValue(ctrl) ?? tC.GetProperty("startSnapshot", F)?.GetValue(ctrl) ?? ((Array)tC.GetProperty("snapshots", F)?.GetValue(ctrl))?.GetValue(0);
                sb.AppendLine("  snapshot: " + snap + " setar=" + (setar != null));
                                var tDef = Tipo("UnityEditor.Audio.MixerEffectDefinitions");
                var pars = tDef?.GetMethod("GetEffectParameters", F)?.Invoke(null, new object[] { "Compressor" }) as Array;
                var nomes = pars == null ? new string[0] : pars.Cast<object>().Select(p => (string)p.GetType().GetField("parameterName", F).GetValue(p)).ToArray();
                sb.AppendLine("  parâmetros do Compressor: " + string.Join(", ", nomes));
                void Por(string n, float v) { if (nomes.Contains(n)) { setar.Invoke(ef, new object[] { ctrl, snap, n, v }); sb.AppendLine($"    {n} = {v}"); } }
                Por("Threshold", -6f); Por("Attack", 1f); Por("Release", 80f); Por("Make up gain", 0f);
            }
            catch (Exception e) { sb.AppendLine("  Compressor NÃO criado: " + (e.InnerException ?? e).Message); }
        }
        EditorUtility.SetDirty(ctrl);
        AssetDatabase.SaveAssets();
        AssetDatabase.ImportAsset(CAMINHO, ImportAssetOptions.ForceUpdate);
        var m = AssetDatabase.LoadAssetAtPath<UnityEngine.Audio.AudioMixer>(CAMINHO);
        sb.AppendLine("conferência: " + (m == null ? "MIXER NÃO CARREGA" : string.Join(", ", m.FindMatchingGroups("Master").Select(g => g.name))));
        return sb.ToString();
    }
}
