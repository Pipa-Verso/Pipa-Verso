using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace PipaVerse.Quadras
{
    /// <summary>
    /// Uma das 49 animações de basquete APROVADAS no Blender (quadras_genies.blend, 16/10/2026), exportadas por
    /// tools/animacao/basquete/exportar_basquete_*.py: corpo (Resources/Basquete/pose_bq_*.json, tocado pelo PoseCalculadaGenies),
    /// trilha da bola (bola_bq_*.json, no espaço da origem do Genies, eixo do Unity) e o índice (laço, esteira, mãos na bola, aro, fim).
    /// </summary>
    public class Acao
    {
        public string nome, clipe; public int quadros, periodo; public bool laco, temBola;
        /// <summary>Velocidade do chão na prévia do Blender (m/s): andar com o clipe nessa velocidade = pé sem deslizar.</summary>
        public float estF, estL, fimGiro; public Vector2 fimDesloc; public Vector3 aro;
        public bool[] mao; public Vector3[] bola; public readonly List<int> pegadas = new List<int>();
        /// <summary>Último quadro com a bola na mão (soltura) e primeiro (pegada/toque); −1 = nunca.</summary>
        public int solta = -1, pega = -1;
        public float Duracao => (quadros - 1) / 30f;
        public bool Solta => solta >= 0 && solta < quadros - 1;

        public Vector3 Bola(float q)
        {
            if (bola == null || bola.Length == 0) return Vector3.zero;
            if (laco) q = Mathf.Repeat(q, periodo);
            q = Mathf.Clamp(q, 0f, bola.Length - 1); int a = Mathf.FloorToInt(q), b = Mathf.Min(a + 1, bola.Length - 1);
            return Vector3.Lerp(bola[a], bola[b], q - a);
        }
    }

    public static class Dados
    {
        public const string PASTA = "Basquete/";
        public static Dictionary<string, Acao> A;
        public static float RaioBola = 0.0917f, AltAro = 2.336f, AltAroBaixo = 1.64f;
        [System.Serializable] class Trilha { public float[] pos; }

        public static Acao Pegar(string nome) => A != null && A.TryGetValue(nome, out var a) ? a : null;

        public static bool Carregar()
        {
            if (A != null) return A.Count > 0;
            A = new Dictionary<string, Acao>();
            var ta = Resources.Load<TextAsset>(PASTA + "indice_basquete");
            if (ta == null) { Debug.LogWarning("[Basquete] falta Resources/Basquete/indice_basquete.json"); return false; }
            var raiz = JObject.Parse(ta.text); RaioBola = (float)raiz["raio_bola"];
            foreach (var p in ((JObject)raiz["acoes"]).Properties())
            {
                var o = (JObject)p.Value; var a = new Acao { nome = p.Name, clipe = PASTA + "pose_bq_" + p.Name };
                a.quadros = (int)o["quadros"]; a.laco = (bool)o["laco"]; a.periodo = o["periodo"] != null ? (int)o["periodo"] : a.quadros - 1;
                a.temBola = (bool)o["bola"]; a.estF = (float)(o["esteira_frente"] ?? 0f); a.estL = (float)(o["esteira_lado"] ?? 0f);
                var ar = (JArray)o["aro"]; a.aro = new Vector3((float)ar[0], (float)ar[1], (float)ar[2]);
                var fd = (JArray)o["fim_desloc"]; a.fimDesloc = new Vector2((float)fd[0], (float)fd[1]); a.fimGiro = (float)o["fim_giro"];
                string md = (string)o["mao_d"], me = (string)o["mao_e"]; a.mao = new bool[a.quadros];
                for (int i = 0; i < a.quadros; i++) a.mao[i] = (i < md.Length && md[i] == '1') || (i < me.Length && me[i] == '1');
                for (int i = 0; i < a.quadros; i++) if (a.mao[i]) a.solta = i;
                for (int i = 0; i < a.quadros; i++) if (a.mao[i]) { a.pega = i; break; }
                var tb = Resources.Load<TextAsset>(PASTA + "bola_bq_" + p.Name);
                if (tb != null)
                {
                    var t = JsonUtility.FromJson<Trilha>(tb.text); a.bola = new Vector3[t.pos.Length / 3];
                    for (int i = 0; i < a.bola.Length; i++) a.bola[i] = new Vector3(t.pos[3 * i], t.pos[3 * i + 1], t.pos[3 * i + 2]);
                }
                // pegadas: meio de cada trecho com a bola na mão (no laço dando a volta) — onde dá para trocar de drible sem salto
                int n = a.laco ? a.periodo : a.quadros;
                for (int i = 0; i < n; i++)
                {
                    bool antes = i > 0 && a.mao[i - 1];
                    if (!a.mao[i] || antes) continue;
                    int fim = i; while (a.mao[(fim + 1) % n] && fim - i < n) fim++;
                    a.pegadas.Add(((i + fim) / 2) % n);
                }
                A[p.Name] = a;
            }
            AltAro = A["arremesso"].aro.y; AltAroBaixo = A["enterrada_1mao"].aro.y;
            return true;
        }
    }
}
