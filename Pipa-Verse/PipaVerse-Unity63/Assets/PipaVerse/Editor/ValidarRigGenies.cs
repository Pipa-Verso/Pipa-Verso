using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using PipaVerse.Avatares;

namespace PipaVerse.Editor
{
    public static class ValidarRigGenies
    {
        public static string Executar(Jogador jogador, AvatarJogador avatar)
        {
            if (!Application.isPlaying || avatar == null || !avatar.Pronto) throw new Exception("Genies não carregado em Play Mode");
            var p = jogador.personagem;
            var a = avatar.AnimatorVisivel;
            if (p.Animator != a) throw new Exception("Player usa Animator diferente do Genies");
            if (jogador.GetComponentsInChildren<EspelhoHumanoide>(true).Length != 0) throw new Exception("Espelho ainda presente no player");
            var animadores = jogador.GetComponentsInChildren<Animator>(true);
            if (animadores.Length != 1 || animadores[0] != a) throw new Exception("Player tem " + animadores.Length + " Animators");
            foreach (var r in jogador.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                foreach (var b in r.bones)
                    if (b != null && !b.IsChildOf(avatar.Raiz)) throw new Exception("Malha usa osso externo: " + b.name);
            var pares = new[] {
                (HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm), (HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand),
                (HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm), (HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand),
                (HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg), (HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot),
                (HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg), (HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot) };
            var comprimentos = pares.Select(par => Vector3.Distance(a.GetBoneTransform(par.Item1).position, a.GetBoneTransform(par.Item2).position)).ToArray();
            string original = p.Animacao;
            int amostras = 0; float erro = 0f;
            try
            {
                foreach (var clipe in p.clipes)
                {
                    if (!clipe.humanMotion) throw new Exception("Clipe genérico no player: " + clipe.name);
                    p.Tocar(clipe.name, 0f);
                    foreach (var fase in new[] { 0.05f, 0.3f, 0.6f, 0.9f })
                    {
                        p.DefinirTempo(clipe.length * fase); p.Avancar(0f); amostras++;
                        for (int i = 0; i < pares.Length; i++)
                        {
                            var x = a.GetBoneTransform(pares[i].Item1); var y = a.GetBoneTransform(pares[i].Item2);
                            float e = Mathf.Abs(Vector3.Distance(x.position, y.position) - comprimentos[i]);
                            if (float.IsNaN(e) || e > 0.008f) throw new Exception("Comprimento alterado " + clipe.name + " / " + pares[i] + " / " + e);
                            erro = Mathf.Max(erro, e);
                        }
                    }
                }
                p.Tocar("andar", 0f); p.DefinirTempo(0f); p.Avancar(0f);
                var perna = a.GetBoneTransform(HumanBodyBones.LeftUpperLeg); var antes = perna.localRotation;
                p.DefinirTempo(p.Duracao("andar") * 0.35f); p.Avancar(0f);
                if (Quaternion.Angle(antes, perna.localRotation) < 2f) throw new Exception("Clipe andar não anima o rig Genies");
            }
            finally { p.TocarAgora(original ?? "idle_peso"); }
            var report = "GENIES_RIG_OK animators=1 espelhos=0 clipes=" + p.clipes.Length + " amostras=" + amostras + " erroMaxOssos=" + erro.ToString("F6") + "m";
            File.WriteAllText("../production/revisao-2026-09-27/genies_rig_validacao.txt", report);
            Debug.Log(report);
            return report;
        }
    }
}
