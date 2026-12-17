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
        List<PassoManobra> roteiro;
        int passo;
        float t, giroFeito, lado = 1f;
        public string Atual { get; private set; }
        public bool Ativa => roteiro != null;
        /// <summary>0..1 do roteiro inteiro (o HUD enche o aro do botão).</summary>
        public float Progresso { get; private set; }

        /// <summary>Começa a manobra (lado: +1/−1, para onde a mão da linha está; 0 = direita).</summary>
        public bool Iniciar(string id, float ladoMao)
        {
            if (!PipaManobras.Roteiros.TryGetValue(id, out var r)) return false;
            roteiro = r; passo = 0; t = 0f; giroFeito = 0f; Progresso = 0f;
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
                giroFeito += Mathf.Abs(c.steer) * pipa.steerSpeed * dt;
                fim = giroFeito >= p.giro || t > 6f;
            }
            else fim = t >= p.s || (p.baixar && !c.baixar && t > 0.05f);   // mergulho cortado pela altura: segue o roteiro
            Progresso = (passo + (p.giro > 0f ? Mathf.Clamp01(giroFeito / p.giro) : Mathf.Clamp01(t / Mathf.Max(p.s, 1e-3f)))) / roteiro.Count;
            if (!fim) return;
            passo++; t = 0f; giroFeito = 0f;
            if (passo >= roteiro.Count) Parar();
        }
    }
}
