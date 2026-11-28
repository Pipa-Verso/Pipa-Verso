using System.Collections.Generic;
using PipaVerse.Demo;
using UnityEngine;

namespace PipaVerse
{
    /// <summary>
    /// Executa uma manobra de pipa comprada (17/10/2026): toca o roteiro de <see cref="PipaManobras.Roteiros"/> no lugar dos
    /// botões do jogador — puxada, dar linha, recolher e virar o bico — e a física da <see cref="Pipa"/> faz o resto. Nada é
    /// teleportado: a manobra é o mesmo comando que a mão de um pipeiro daria.
    /// </summary>
    public class ManobraPipa
    {
        /// <summary>
        /// Velocidade do bico nas curvas fechadas (rad/s): 3 = uma volta em ~2,1 s. A estabilidade da pipa puxa o bico de volta
        /// para cima mais forte que a virada normal (parava em ~130°); na manobra a mão do pipeiro conduz o bico pela volta toda
        /// e a força do vento leva a pipa para onde ele aponta (medido em Play 17/10: círculo de ~19 m de percurso a 40 m de linha).
        /// </summary>
        const float GIRO_BICO = 3f;
        List<PassoManobra> roteiro;
        int passo;
        float t, giroFeito, lado = 1f, alvoBico = float.NaN;
        public string Atual { get; private set; }
        public bool Ativa => roteiro != null;
        /// <summary>0..1 do roteiro inteiro (o HUD enche o aro do botão).</summary>
        public float Progresso { get; private set; }

        /// <summary>Começa a manobra (lado: +1/−1, para onde a mão da linha está; 0 = direita).</summary>
        public bool Iniciar(string id, float ladoMao)
        {
            if (!PipaManobras.Roteiros.TryGetValue(id, out var r)) return false;
            roteiro = r; passo = 0; t = 0f; giroFeito = 0f; Progresso = 0f; alvoBico = float.NaN;
            lado = ladoMao < -0.1f ? -1f : 1f;
            Atual = id;
            return true;
        }

        public void Parar() { roteiro = null; Atual = null; Progresso = 0f; }

        /// <summary>Um passo fixo: escreve os comandos da manobra em <paramref name="c"/>. Para sozinha se a pipa sair do voo.</summary>
        public void Aplicar(float dt, Pipa pipa, ControlesPipa c)
        {
            if (roteiro == null) return;
            if (pipa.state != EstadoPipa.Voando) { Parar(); return; }
            var p = roteiro[passo];
            c.steer = Mathf.Clamp(p.steer * lado, -1f, 1f);
            c.baixar = p.baixar && pipa.AlturaAcimaDaMao() > p.alturaMin;
            c.release = p.soltar;
            c.pull = p.recolher;
            t += dt;
            bool fim;
            if (p.giro > 0f)
            {
                // curva fechada: o bico é conduzido pela volta inteira (a física leva a pipa para onde ele aponta)
                if (float.IsNaN(alvoBico)) alvoBico = pipa.heading;
                float w = Mathf.Sign(p.steer) * lado * GIRO_BICO;
                alvoBico += w * dt; giroFeito += Mathf.Abs(w) * dt;
                pipa.heading = Mathf.Repeat(alvoBico + Mathf.PI, 2f * Mathf.PI) - Mathf.PI;
                c.steer = 0f;
                fim = giroFeito >= p.giro;
            }
            else fim = t >= p.s || (p.baixar && !c.baixar && t > 0.05f);   // mergulho cortado pela altura: segue o roteiro
            Progresso = (passo + (p.giro > 0f ? Mathf.Clamp01(giroFeito / p.giro) : Mathf.Clamp01(t / Mathf.Max(p.s, 1e-3f)))) / roteiro.Count;
            if (!fim) return;
            passo++; t = 0f; giroFeito = 0f; alvoBico = float.NaN;
            if (passo >= roteiro.Count) Parar();
        }
    }
}
