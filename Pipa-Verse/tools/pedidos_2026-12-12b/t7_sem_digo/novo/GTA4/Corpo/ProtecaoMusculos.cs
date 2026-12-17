using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace PipaVerse.GTA4
{
    // LEI DO EDUARDO (CLAUDE.md): nenhum membro torcido/dobrado fora do anatômico em NENHUM quadro.
    // 2ª camada de proteção da pose VISÍVEL, no espaço de MÚSCULOS do Humanoid (15/10, conserto do atropelamento):
    //  • HumanPoseHandler.GetHumanPose → cada músculo dos ossos da lei (coluna, quadril, joelho, tornozelo, cotovelo/antebraço, punho)
    //    é preso na faixa que corresponde à tabela da lei → SetHumanPose. O Humanoid só tem os graus de liberdade anatômicos
    //    (o joelho não tem "lado", o punho não tem torção própria): a pose escrita nunca sai do que o corpo humano faz,
    //    independentemente dos eixos locais dos ossos Genies.
    //  • Conversão graus → valor de músculo MEDIDA no próprio avatar (calibração): com todos os músculos em 0, cada músculo é
    //    posto em −1, −0,5, 0, 0,5, 1 e o ângulo anatômico resultante do osso é medido no referencial F (o mesmo da junta física,
    //    montado pelas POSIÇÕES das juntas e pela frente do corpo — não pelos eixos locais dos ossos). A faixa permitida do músculo
    //    é onde o ângulo fica dentro da lei, dentro de [−1, 1] (que já são os limites do avatar: HumanTrait.GetMuscleDefaultMin/Max
    //    ou os do HumanDescription). A pose original é devolvida no mesmo LateUpdate (nada aparece). Feita em vários quadros
    //    (no máximo 3 músculos por quadro) e guardada por avatar.
    //  • Correção cirúrgica: só os ossos dos músculos presos ficam com a rotação do SetHumanPose; todos os outros voltam à rotação
    //    de antes e TODAS as posições/escalas locais voltam (só rotações mudam; nenhuma escala de osso muda; a raiz não mexe).
    public sealed class ProtecaoMusculos : IDisposable
    {
        public struct ParteInfo
        {
            public Transform osso, ossoPai;     // osso da parte e osso da parte-pai
            public HumanBodyBones humano, humanoPai;
            public Quaternion r0, F;            // zero (pose T) relativo ao pai e referencial anatômico no espaço do pai
            public int indiceTabela;            // índice em LimitesAnatomicos.Tabela (= ParteCorpo)
        }

        static readonly float[] Amostras = { -1f, -0.5f, 0f, 0.5f, 1f };
        const int MUSCULOS_POR_QUADRO = 3;

        class Calibracao { public float[] min, max; public bool[] usar; public int[] comp, parte; public string relatorio; }
        static readonly Dictionary<int, Calibracao> cachePorAvatar = new Dictionary<int, Calibracao>();

        readonly Animator anim;
        readonly ParteInfo[] partes;
        HumanPoseHandler h;
        HumanPose pose;
        readonly Transform[] humanos;          // ossos humanoides presentes
        readonly int[] humanoDe;               // HumanBodyBones de cada entrada de 'humanos'
        readonly Vector3[] posBuf, escBuf; readonly Quaternion[] rotBuf; readonly bool[] manter;
        readonly int[] indiceHumano;           // HumanBodyBones → índice em 'humanos' (−1 = não existe)
        readonly List<int> fila = new List<int>();   // músculos que a lei cobre
        readonly float[] mMin, mMax; readonly bool[] usar; readonly int[] comp, parteDoMusculo;
        readonly float[] valores = new float[5]; readonly Vector3[] amostra = new Vector3[5];
        int prox; string relatorio = "";
        Transform[] todos; Vector3[] tPos, tEsc; Quaternion[] tRot;

        public bool Valido { get; private set; }
        public bool Pronto { get; private set; }
        public int QuadrosCorrigidos { get; private set; }
        public int MusculosCobertos { get { int n = 0; foreach (int m in fila) if (usar[m]) n++; return n; } }

        public ProtecaoMusculos(Animator animator, ParteInfo[] infos)
        {
            anim = animator; partes = infos;
            int nm = HumanTrait.MuscleCount;
            mMin = new float[nm]; mMax = new float[nm]; usar = new bool[nm]; comp = new int[nm]; parteDoMusculo = new int[nm];
            for (int m = 0; m < nm; m++) { mMin[m] = -1f; mMax[m] = 1f; parteDoMusculo[m] = -1; }
            indiceHumano = new int[(int)HumanBodyBones.LastBone];
            var lista = new List<Transform>(); var ids = new List<int>();
            for (int b = 0; b < (int)HumanBodyBones.LastBone; b++)
            {
                indiceHumano[b] = -1;
                var t = anim != null && anim.isHuman ? anim.GetBoneTransform((HumanBodyBones)b) : null;
                if (t != null) { indiceHumano[b] = lista.Count; lista.Add(t); ids.Add(b); }
            }
            humanos = lista.ToArray(); humanoDe = ids.ToArray();
            posBuf = new Vector3[humanos.Length]; escBuf = new Vector3[humanos.Length]; rotBuf = new Quaternion[humanos.Length]; manter = new bool[humanos.Length];
            if (anim == null || !anim.isHuman || anim.avatar == null || !anim.avatar.isValid || !anim.avatar.isHuman) return;
            h = new HumanPoseHandler(anim.avatar, anim.transform);
            pose = new HumanPose { muscles = new float[nm] };
            Valido = true;

            // músculos cobertos: o osso do músculo é o osso de uma parte da lei E o pai humanoide direto dele é o osso da parte-pai
            // (assim o ângulo medido é só daquele músculo). Ombro e pescoço ficam com a 1ª camada (referencial F, cone do ombro).
            for (int m = 0; m < nm; m++)
            {
                int osso = HumanTrait.BoneFromMuscle(m);
                for (int k = 1; k < partes.Length; k++)
                {
                    var P = partes[k]; var L = LimitesAnatomicos.Tabela[P.indiceTabela];
                    if (L.ombro || (int)P.humano != osso || P.osso == null || P.ossoPai == null) continue;
                    if (PaiHumanoPresente(osso) != (int)P.humanoPai) continue;
                    parteDoMusculo[m] = k; fila.Add(m); break;
                }
            }
            if (cachePorAvatar.TryGetValue(anim.avatar.GetInstanceID(), out var c) && c.min.Length == nm)
            {
                Array.Copy(c.min, mMin, nm); Array.Copy(c.max, mMax, nm); Array.Copy(c.usar, usar, nm); Array.Copy(c.comp, comp, nm);
                relatorio = c.relatorio; Pronto = true;
            }
        }

        int PaiHumanoPresente(int osso)
        {
            int p = HumanTrait.GetParentBone(osso);
            while (p >= 0 && (p >= indiceHumano.Length || indiceHumano[p] < 0)) p = HumanTrait.GetParentBone(p);
            return p;
        }

        public void Dispose() { h?.Dispose(); h = null; Valido = false; }

        static Vector3 AngulosParte(in ParteInfo P)
        {
            var D = Quaternion.Inverse(P.ossoPai.rotation) * P.osso.rotation * Quaternion.Inverse(P.r0);
            return LimitesAnatomicos.Angulos(D, P.F, false);
        }

        /// <summary>Um passo da calibração (até 3 músculos). Chamar no LateUpdate, com o corpo dormindo. true = terminou.</summary>
        public bool PassoCalibracao()
        {
            if (!Valido || Pronto) return true;
            if (todos == null)
            {
                todos = anim.transform.GetComponentsInChildren<Transform>(true);
                tPos = new Vector3[todos.Length]; tEsc = new Vector3[todos.Length]; tRot = new Quaternion[todos.Length];
            }
            for (int i = 0; i < todos.Length; i++) { var t = todos[i]; if (t == null) continue; tPos[i] = t.localPosition; tRot[i] = t.localRotation; tEsc[i] = t.localScale; }
            h.GetHumanPose(ref pose);
            var bp = pose.bodyPosition; var br = pose.bodyRotation;
            int feitos = 0;
            while (prox < fila.Count && feitos < MUSCULOS_POR_QUADRO)
            {
                int m = fila[prox++]; feitos++;
                var P = partes[parteDoMusculo[m]];
                for (int s = 0; s < Amostras.Length; s++)
                {
                    Array.Clear(pose.muscles, 0, pose.muscles.Length);
                    pose.muscles[m] = Amostras[s]; pose.bodyPosition = bp; pose.bodyRotation = br;
                    h.SetHumanPose(ref pose);
                    amostra[s] = AngulosParte(P);
                }
                Analisar(m, P);
            }
            for (int i = 0; i < todos.Length; i++) { var t = todos[i]; if (t == null) continue; t.localPosition = tPos[i]; t.localRotation = tRot[i]; t.localScale = tEsc[i]; }
            if (prox < fila.Count) return false;
            Pronto = true; todos = null; tPos = tEsc = null; tRot = null;
            var sb = new StringBuilder();
            foreach (int m in fila)
                sb.AppendLine($"  {HumanTrait.MuscleName[m],-32} {(ParteCorpo)partes[parteDoMusculo[m]].indiceTabela,-11} " +
                              (usar[m] ? $"{"xyz"[comp[m]]} músculo {mMin[m],6:F2}…{mMax[m],5:F2}" : "não preso (sem efeito medido/fora do esperado)"));
            relatorio = sb.ToString();
            cachePorAvatar[anim.avatar.GetInstanceID()] = new Calibracao
            {
                min = (float[])mMin.Clone(), max = (float[])mMax.Clone(), usar = (bool[])usar.Clone(), comp = (int[])comp.Clone(),
                parte = (int[])parteDoMusculo.Clone(), relatorio = relatorio
            };
            return true;
        }

        // escolhe o componente que o músculo move (flex x, torção y, lado z) e acha a faixa de músculo dentro da lei
        void Analisar(int m, in ParteInfo P)
        {
            usar[m] = false;
            float melhor = 0f; int c = 0;
            for (int k = 0; k < 3; k++)
            {
                float lo = float.MaxValue, hi = float.MinValue;
                for (int s = 0; s < 5; s++) { float v = amostra[s][k]; lo = Mathf.Min(lo, v); hi = Mathf.Max(hi, v); }
                if (hi - lo > melhor) { melhor = hi - lo; c = k; }
            }
            if (melhor < 2f) return;                                        // músculo quase não mexe este osso
            for (int s = 0; s < 5; s++) valores[s] = amostra[s][c];
            // tem de ser monotônico (tolerância 0,5°)
            float sinal = Mathf.Sign(valores[4] - valores[0]);
            for (int s = 1; s < 5; s++) if ((valores[s] - valores[s - 1]) * sinal < -0.5f) return;
            var L = LimitesAnatomicos.Tabela[P.indiceTabela];
            float limLo = c == 0 ? L.flexMin : c == 1 ? -L.torcao : -L.lateral;
            float limHi = c == 0 ? L.flexMax : c == 1 ? L.torcao : L.lateral;
            float sMin = float.MaxValue, sMax = float.MinValue;
            for (int i = 0; i <= 200; i++)
            {
                float s = -1f + i * 0.01f;
                float u = (s + 1f) * 2f; int a = Mathf.Min(3, Mathf.FloorToInt(u)); float f = u - a;
                float v = Mathf.Lerp(valores[a], valores[a + 1], f);
                if (v >= limLo && v <= limHi) { sMin = Mathf.Min(sMin, s); sMax = Mathf.Max(sMax, s); }
            }
            if (sMin > sMax) return;                                        // nenhum valor dentro da lei: fica com a 1ª camada
            mMin[m] = sMin; mMax[m] = sMax; comp[m] = c; usar[m] = true;
        }

        /// <summary>Prende os músculos da lei na pose atual dos ossos. Só mexe se algum músculo passou. true = corrigiu.</summary>
        public bool Aplicar()
        {
            if (!Valido || !Pronto) return false;
            h.GetHumanPose(ref pose);
            bool mexeu = false;
            for (int i = 0; i < manter.Length; i++) manter[i] = false;
            for (int k = 0; k < fila.Count; k++)
            {
                int m = fila[k]; if (!usar[m]) continue;
                float v = pose.muscles[m];
                if (v < mMin[m] || v > mMax[m])
                {
                    pose.muscles[m] = Mathf.Clamp(v, mMin[m], mMax[m]); mexeu = true;
                    int idx = indiceHumano[HumanTrait.BoneFromMuscle(m)]; if (idx >= 0) manter[idx] = true;
                }
            }
            if (!mexeu) return false;
            for (int i = 0; i < humanos.Length; i++) { var t = humanos[i]; posBuf[i] = t.localPosition; escBuf[i] = t.localScale; rotBuf[i] = t.localRotation; }
            h.SetHumanPose(ref pose);
            for (int i = 0; i < humanos.Length; i++)
            {
                var t = humanos[i];
                t.localPosition = posBuf[i]; t.localScale = escBuf[i];
                if (!manter[i]) t.localRotation = rotBuf[i];               // só o osso do músculo preso muda (os filhos seguem)
            }
            QuadrosCorrigidos++;
            return true;
        }

        public string Relatorio() => !Valido ? "  proteção por músculos: avatar sem Humanoid válido (só a 1ª camada)"
                                    : !Pronto ? $"  proteção por músculos: calibrando ({prox}/{fila.Count})"
                                    : $"  proteção por músculos: {MusculosCobertos}/{fila.Count} músculos presos na lei, {QuadrosCorrigidos} quadro(s) corrigido(s)\n" + relatorio;
    }
}
