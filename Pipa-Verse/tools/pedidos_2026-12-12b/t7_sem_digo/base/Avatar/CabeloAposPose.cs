using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PipaVerse
{
    /// <summary>
    /// Cabelo dos avatares Genies SEM a física das mechas (09/10/2026, ordem do Eduardo: "remova o que tá quebrado e deixe só o
    /// que funciona"). A física das mechas do Genies (DynamicsStructure) separava o cabelo em duas partes — uma seguindo a física
    /// e outra travada na pose —, abria buraco na parte de trás ao correr e quebrava nas animações. Sem ela, o cabelo fica na forma
    /// desenhada pelo Genies, preso na cabeça, em qualquer animação (medido: 0 cm fora do lugar, nenhum buraco correndo).
    /// A cada 2 s procura avatares novos: mechas de volta ao lugar (ResetParticlesToHomeTransforms) e a física desligada.
    /// </summary>
    public class CabeloAposPose : MonoBehaviour
    {
        static Type tipo; static MethodInfo mReset;
        float proximaBusca;
        public static int Desligadas;                              // para teste

        // 04/11/2026: uma vez em CADA carga da ReeloCity (1ª entrada vinda do menu e recarga), sem duplicar — ver CargaCidade
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Criar() => CargaCidade.Sempre("CabeloAposPose.Criar", CriarNaCarga);
        static void CriarNaCarga()
        {
            if (SceneManager.GetActiveScene().name != "ReeloCity") return;
            if (FindFirstObjectByType<CabeloAposPose>() != null) return;   // fica de uma carga para a outra (DontDestroyOnLoad): um só
            foreach (var a in AppDomain.CurrentDomain.GetAssemblies())
            {
                try { tipo = a.GetType("Genies.Components.Dynamics.DynamicsStructure"); } catch { tipo = null; }
                if (tipo != null) break;
            }
            if (tipo == null) return;
            mReset = tipo.GetMethod("ResetParticlesToHomeTransforms", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance, null, Type.EmptyTypes, null);
            var go = new GameObject("CabeloSemFisica");
            DontDestroyOnLoad(go);
            go.AddComponent<CabeloAposPose>();
        }

        void Update()
        {
            if (Time.unscaledTime < proximaBusca) return;
            proximaBusca = Time.unscaledTime + 2f;
            foreach (var o in FindObjectsByType(tipo, FindObjectsSortMode.None))
            {
                if (!(o is Behaviour b) || !b.enabled) continue;
                try { mReset?.Invoke(b, null); } catch (Exception) { }
                b.enabled = false;
                Desligadas++;
            }
        }
    }
}
