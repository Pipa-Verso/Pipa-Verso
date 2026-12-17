using System;
using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.GTA4
{
    // NPC-10: tickboxes de hábito do pedpersonality.dat (versão favela).
    [Flags]
    public enum Habitos
    {
        Nenhum = 0,
        AndaAPe = 1 << 0,          // onfoot
        Celular = 1 << 1,          // phoneuser (148/350)
        Fuma = 1 << 2,             // smoker (131/350)
        EntregaSemBrigar = 1 << 3, // softjack (101/350, 99 com coragem 1)
        XingaBebum = 1 << 4,       // insultbum (97/350)
        AssisteBriga = 1 << 5,     // watchfight (88/350, moda coragem 3)
        CompraNaBarraca = 1 << 6,  // buysdrugs → barraca (64/350)
        Discute = 1 << 7,          // argue (60/350)
        DaTrocado = 1 << 8,        // givebummoney (56/350)
        RespondeCantada = 1 << 9,  // replytoho (41/350)
        FicaTarde = 1 << 10,       // late (39/350)
        PegaMototaxi = 1 << 11,    // taketaxi (107/350)
        Jardinagem = 1 << 12,      // gardening (94/350)
    }

    // NPC-11: estilos de reação a crime violento (murder*).
    [Flags]
    public enum ReacaoCrime
    {
        Nenhuma = 0,
        XingarDeLonge = 1 << 0,    // murdershakefist
        Fugir = 1 << 1,            // murderrunaway
        PartirPraCima = 1 << 2,    // murderattack
        LigarPraAlguem = 1 << 3,   // murdercallpolice
    }

    // NPC-09: faixas do pedpersonality (prefixo do modelo).
    public enum FaixaPed { MulherIdosa, MulherAdulta, MulherJovem, HomemIdoso, HomemJovem, HomemAdulto, Gangue, Crianca }

    // NPC-22: postura de combate (.cmb): Coward / Hide / NO / FI.
    public enum PosturaCombate { Covarde, Esquiva, Normal, Brigao }

    // NPC-23: famílias de andar (animgrp.dat) — só o rótulo; as animações precisam ser feitas à mão no Blender.
    public enum JeitoAndar { Tranquilo, Apressado, Malandro, Idoso, Crianca, Gordinho, Estilosa }

    // Arquétipo do decisor (NPC-02/05/06/07/08).
    public enum ArquetipoNpc { Morador, Comerciante, Gangue, Policial, Crianca }

    // Personalidade de um NPC (NPC-09/10/11/22/23/29). Montada da ficha do VidaNpc (cor/pav/cur/soc/ene) + médias do GTA IV por faixa.
    [Serializable]
    public class Personalidade
    {
        public string slug;
        public ArquetipoNpc arquetipo = ArquetipoNpc.Morador;
        public GrupoPed grupo = GrupoPed.Morador;
        public FaixaPed faixa = FaixaPed.HomemAdulto;
        [Range(1, 5)] public float bravura = 2.76f;    // Bravery (1–5)
        [Range(0.3f, 1.4f)] public float ataque = 0.88f;  // Attack: multiplica o dano que causa
        [Range(0.4f, 3f)] public float defesa = 1.27f;    // Defend: multiplica o dano que RECEBE (frágil = alto)
        [Range(1, 5)] public float agilidade = 3.32f;   // Agility: pressa, esquiva, velocidade de fuga
        public Habitos habitos;
        public ReacaoCrime reacaoCrime;
        public PosturaCombate postura = PosturaCombate.Normal;
        public Vector2 precisao = new Vector2(40f, 60f);  // NPC-22: números 11–12 do cabeçalho .cmb (CR 35/40, NO 40/60, PR 45/70)
        public JeitoAndar jeitoAndar = JeitoAndar.Tranquilo;
        // traços da ficha (0–1)
        public float cor = 0.5f, pav = 0.5f, cur = 0.5f, soc = 0.5f, sim = 0.5f, ene = 0.5f;

        public bool Tem(Habitos h) => (habitos & h) != 0;
        public bool Tem(ReacaoCrime r) => (reacaoCrime & r) != 0;
        public bool Crianca => faixa == FaixaPed.Crianca;
        public bool Idoso => faixa == FaixaPed.HomemIdoso || faixa == FaixaPed.MulherIdosa;
        // NPC-09: velocidade de fuga/pressa pela agilidade (1 → ×0,8; 5 → ×1,2) [inferido: o .dat não tem velocidade]
        public float MultVelocidade => Mathf.Lerp(0.8f, 1.2f, (agilidade - 1f) / 4f);

        // Médias do pedpersonality por faixa (NPC-09) [confirmado]: coragem, ataque, recebe dano, agilidade.
        static readonly Dictionary<FaixaPed, Vector4> medias = new Dictionary<FaixaPed, Vector4>
        {
            { FaixaPed.MulherIdosa,  new Vector4(1.00f, 0.31f, 2.86f, 1.12f) },
            { FaixaPed.MulherAdulta, new Vector4(1.36f, 0.64f, 1.59f, 2.36f) },
            { FaixaPed.MulherJovem,  new Vector4(1.35f, 0.78f, 1.26f, 3.13f) },
            { FaixaPed.HomemIdoso,   new Vector4(1.91f, 0.48f, 2.24f, 2.36f) },
            { FaixaPed.HomemJovem,   new Vector4(2.35f, 0.96f, 1.18f, 3.84f) },
            { FaixaPed.HomemAdulto,  new Vector4(2.76f, 0.88f, 1.27f, 3.32f) },
            { FaixaPed.Gangue,       new Vector4(4.40f, 0.99f, 1.03f, 4.79f) },
            { FaixaPed.Crianca,      new Vector4(1.35f, 0.30f, 2.00f, 4.00f) },   // [inferido] não há criança no GTA IV
        };
        public static Vector4 MediaDa(FaixaPed f) => medias[f];

        static readonly string[] femininas = { "moradora", "vendedora", "moca", "menina", "dona_", "senhora", "tia_", "empinadora", "mulher", "mae_" };
        static readonly string[] comerciantes = { "vendedor", "dono_", "gari", "barbeiro", "barraca", "pastel", "mototaxi", "feirante", "comerciante" };

        // Monta a personalidade da ficha do VidaNpc. 'altura' = AvatarJogador.alturaAlvo (0 = desconhecida).
        public static Personalidade DaFicha(VidaNpc.Ficha f, float altura)
        {
            var p = new Personalidade();
            if (f == null) return p;
            string s = (f.slug ?? "").ToLowerInvariant();
            p.slug = f.slug; p.cor = f.cor; p.pav = f.pav; p.cur = f.cur; p.soc = f.soc; p.sim = f.sim; p.ene = f.ene;
            uint h = Hash(s);
            float r(int k) => ((h >> (k % 24)) & 0xFF) / 255f * 0.5f + Frac(h * (uint)(k * 2654435761u)) * 0.5f;

            bool fem = Contem(s, femininas) || (s.StartsWith("morador_da_cidade") && (h & 1) == 1);
            bool crianca = (altura > 0.5f && altura < 1.5f) || s.Contains("crianca");
            bool idoso = s.Contains("idos") || s.Contains("seu_") || s.Contains("velh") || (f.ene <= 0.3f && f.cor <= 0.3f);
            bool jovem = s.Contains("jovem") || s.Contains("adolescente") || s.Contains("rapaz") || s.Contains("moca") || f.ene >= 0.7f;
            p.faixa = crianca ? FaixaPed.Crianca : idoso ? (fem ? FaixaPed.MulherIdosa : FaixaPed.HomemIdoso)
                    : jovem ? (fem ? FaixaPed.MulherJovem : FaixaPed.HomemJovem) : (fem ? FaixaPed.MulherAdulta : FaixaPed.HomemAdulto);

            p.arquetipo = crianca ? ArquetipoNpc.Crianca : Contem(s, comerciantes) ? ArquetipoNpc.Comerciante : ArquetipoNpc.Morador;
            p.grupo = p.arquetipo == ArquetipoNpc.Crianca ? GrupoPed.Crianca : p.arquetipo == ArquetipoNpc.Comerciante ? GrupoPed.Comerciante : GrupoPed.Morador;

            var m = MediaDa(p.faixa);
            p.bravura = 1f + 4f * f.cor;                                   // NPC-09: Bravery = 1 + 4·cor
            p.ataque = m.y;
            p.defesa = m.z;
            p.agilidade = Mathf.Clamp(m.w * Mathf.Lerp(0.75f, 1.25f, f.ene), 1f, 5f);

            // NPC-10: hábitos pelas proporções do pedpersonality, puxados pela coragem como no .dat
            float cor1 = 1f - f.cor;
            if (r(1) < 0.67f) p.habitos |= Habitos.AndaAPe;
            if (r(2) < 0.25f + 0.35f * cor1 + 0.1f * f.soc) p.habitos |= Habitos.Celular;          // 148/350, 78 com coragem 1
            if (r(3) < 0.25f + 0.25f * f.cor && !crianca) p.habitos |= Habitos.Fuma;              // 131/350, 44 com coragem 5
            if (f.cor < 0.25f && r(4) < 0.93f) p.habitos |= Habitos.EntregaSemBrigar;               // 99 de 101 coragem 1
            if (r(5) < 0.15f + 0.3f * f.cor * f.pav) p.habitos |= Habitos.XingaBebum;
            if (r(6) < 0.5f * (1f - Mathf.Abs(f.cor - 0.5f) * 2f) + 0.2f * f.cur) p.habitos |= Habitos.AssisteBriga; // moda coragem 3
            if (r(7) < 0.18f) p.habitos |= Habitos.CompraNaBarraca;
            if (r(8) < 0.1f + 0.25f * f.pav) p.habitos |= Habitos.Discute;
            if (r(9) < 0.08f + 0.2f * f.sim) p.habitos |= Habitos.DaTrocado;
            if (r(10) < 0.12f && !crianca) p.habitos |= Habitos.RespondeCantada;
            if (r(11) < 0.11f) p.habitos |= Habitos.FicaTarde;
            if (r(12) < 0.3f && !crianca) p.habitos |= Habitos.PegaMototaxi;
            if (r(13) < 0.27f && !crianca) p.habitos |= Habitos.Jardinagem;

            // NPC-11: reação a crime — o que já está na ficha ('apanhar') + sorteio nas proporções do .dat
            switch (f.apanhar)
            {
                case "revida": p.reacaoCrime |= ReacaoCrime.PartirPraCima; break;
                case "empurra": p.reacaoCrime |= ReacaoCrime.XingarDeLonge; break;
                case "chama": p.reacaoCrime |= ReacaoCrime.LigarPraAlguem; break;
                case "foge": p.reacaoCrime |= ReacaoCrime.Fugir; break;
            }
            if (r(14) < 0.25f) p.reacaoCrime |= ReacaoCrime.XingarDeLonge;                          // shakefist 114/350
            if (r(15) < 0.5f * f.soc * cor1) p.reacaoCrime |= ReacaoCrime.LigarPraAlguem;          // NPC-29 P(ligar)=soc·(1−cor)·0,5
            if (crianca || p.Idoso) p.reacaoCrime &= ~ReacaoCrime.PartirPraCima;

            // NPC-22: postura
            p.postura = f.cor < 0.25f ? PosturaCombate.Covarde : f.cor < 0.5f ? PosturaCombate.Esquiva
                      : (f.cor >= 0.6f && f.pav >= 0.6f) ? PosturaCombate.Brigao : PosturaCombate.Normal;
            p.precisao = p.postura == PosturaCombate.Brigao ? new Vector2(45f, 70f) : p.postura == PosturaCombate.Normal ? new Vector2(40f, 60f) : new Vector2(35f, 40f);

            // NPC-23: família de andar (rótulo para quando houver as animações)
            p.jeitoAndar = crianca ? JeitoAndar.Crianca : p.Idoso ? JeitoAndar.Idoso
                         : (f.cor >= 0.6f && f.pav >= 0.5f) ? JeitoAndar.Malandro : f.ene >= 0.7f ? JeitoAndar.Apressado
                         : (fem && f.soc >= 0.7f && (h & 2) != 0) ? JeitoAndar.Estilosa : JeitoAndar.Tranquilo;
            return p;
        }

        static bool Contem(string s, string[] l) { foreach (var x in l) if (s.Contains(x)) return true; return false; }
        static uint Hash(string s) { uint h = 2166136261; foreach (char c in s) { h ^= c; h *= 16777619; } return h; }
        static float Frac(uint x) => (x & 0xFFFF) / 65535f;
    }
}
