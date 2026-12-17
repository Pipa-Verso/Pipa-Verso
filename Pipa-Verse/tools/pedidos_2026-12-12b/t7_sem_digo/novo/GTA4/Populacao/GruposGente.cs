using System;
using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.GTA4
{
    // POP-05: BlockModel(...) dos cenários do GTA IV (sem executiva no degrau, sem idoso na roda de basquete).
    [Flags] public enum BloqueioGente { Nenhum = 0, Crianca = 1, Idoso = 2, Adulto = 4, Jovem = 8 }

    public enum IdadeGente { Crianca, Jovem, Adulto, Idoso }

    /// <summary>
    /// POP-04 / POP-05: cada morador ganha um "tipo de gente" (o grupo do popcycle) e uma faixa de idade, pela ficha (VidaNpc) e
    /// pelo avatar. A mistura de tipos da hora (PopCiclo.pesos) decide quem fica na rua e quem é recolhido primeiro
    /// (ReguladorPedestres), e os bloqueios dizem quem pode ocupar cada cenário.
    /// Proporção-alvo do pedgrp.dat: ~1/3 jovem, ~1/3 adulto, ~1/6 idoso, metade mulheres (a montagem dos looks é do catálogo Genies).
    /// </summary>
    public static class GruposGente
    {
        /// <summary>Correções à mão: slug da ficha → tipo (tem prioridade sobre a dedução).</summary>
        public static readonly Dictionary<string, TipoGente> porSlug = new Dictionary<string, TipoGente>();
        static readonly Dictionary<int, TipoGente> cacheTipo = new Dictionary<int, TipoGente>();

        public static IdadeGente Idade(Component c)
        {
            var av = c.GetComponent<Avatares.AvatarJogador>();
            if (av != null && av.alturaAlvo > 0.5f && av.alturaAlvo < 1.5f) return IdadeGente.Crianca;   // mesmo teste do AgendaNpc
            var vida = c.GetComponent<VidaNpc>();
            if (vida != null && vida.ficha != null)
            {
                if (vida.ficha.ene <= 0.3f) return IdadeGente.Idoso;                                     // mesmo teste do AgendaNpc
                if (vida.ficha.ene >= 0.7f) return IdadeGente.Jovem;
            }
            return IdadeGente.Adulto;
        }

        public static bool Bloqueado(Component c, BloqueioGente b)
        {
            if (b == BloqueioGente.Nenhum) return false;
            var i = Idade(c);
            return (i == IdadeGente.Crianca && (b & BloqueioGente.Crianca) != 0) || (i == IdadeGente.Idoso && (b & BloqueioGente.Idoso) != 0)
                || (i == IdadeGente.Adulto && (b & BloqueioGente.Adulto) != 0) || (i == IdadeGente.Jovem && (b & BloqueioGente.Jovem) != 0);
        }

        public static TipoGente Tipo(Component c)
        {
            int id = c.gameObject.GetInstanceID();
            if (cacheTipo.TryGetValue(id, out var t)) return t;
            var vida = c.GetComponent<VidaNpc>();
            var f = vida != null ? vida.ficha : null;
            if (f != null && f.slug != null && porSlug.TryGetValue(f.slug, out t)) { cacheTipo[id] = t; return t; }
            var info = c.GetComponent<MoradorInfo>();
            var idade = Idade(c);
            if (info != null && info.props.Contains("vassoura")) t = TipoGente.Gari;
            else if (idade == IdadeGente.Crianca) t = TipoGente.Estudante;
            else if (idade == IdadeGente.Idoso) t = TipoGente.Idoso;
            else if (f != null && f.soc >= 0.65f && f.pav >= 0.55f) t = TipoGente.Rapaziada;
            else if (f != null && f.ene >= 0.75f) t = TipoGente.Esportista;
            else
            {
                // resto: sorteio fixo pela ficha (sempre o mesmo para a mesma pessoa)
                var resto = new[] { TipoGente.Morador, TipoGente.Morador, TipoGente.Trabalhador, TipoGente.Trabalhador, TipoGente.Ambulante, TipoGente.Entregador, TipoGente.MaeComCrianca, TipoGente.PessoalDoBar };
                int h = f != null && f.slug != null ? Hash(f.slug) : id;
                t = resto[(h & 0x7fffffff) % resto.Length];
            }
            cacheTipo[id] = t;
            return t;
        }

        static int Hash(string s) { unchecked { int h = 23; foreach (char ch in s) h = h * 31 + ch; return h; } }

        /// <summary>Peso normalizado (0–1) do tipo na mistura da hora: 1 = o tipo mais pedido agora.</summary>
        public static float PesoAgora(TipoGente t, LinhaPop l)
        {
            if (l.pesos == null || l.pesos.Length == 0) return 1f;
            float max = 0f; foreach (var w in l.pesos) max = Mathf.Max(max, w);
            return max > 0f ? l.Peso(t) / max : 1f;
        }
    }
}
