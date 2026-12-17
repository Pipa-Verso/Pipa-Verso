using System;
using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.GTA4
{
    /// <summary>ARM-01..04: catálogo de armas com os números do WeaponInfo.xml (criado em código se não houver asset).</summary>
    [CreateAssetMenu(menuName = "PipaVerse/GTA4/Tabela de Armas", fileName = "TabelaArmas")]
    public class TabelaArmas : ScriptableObject
    {
        public List<DadosArma> armas = new List<DadosArma>();

        public DadosArma Por(string nome)
        {
            foreach (var a in armas) if (a != null && string.Equals(a.nome, nome, StringComparison.OrdinalIgnoreCase)) return a;
            return null;
        }

        static TabelaArmas padrao;
        public static TabelaArmas Padrao
        {
            get
            {
                if (padrao == null) { padrao = CreateInstance<TabelaArmas>(); padrao.hideFlags = HideFlags.DontSave; Preencher(padrao); }
                return padrao;
            }
        }

        static DadosArma N(string nome, ClasseArma c, float dano, float mira, float alcance, float intervalo, float forca, int pente, int max,
                           float recarga, float precisao, float vibMs, float vibF)
        {
            var a = CreateInstance<DadosArma>(); a.hideFlags = HideFlags.DontSave;
            a.name = a.nome = nome; a.classe = c; a.dano = dano; a.alcanceMira = mira; a.alcanceArma = alcance; a.intervaloMs = intervalo;
            a.forcaFisica = forca; a.pente = pente; a.municaoMax = max; a.recargaMs = recarga; a.precisao = precisao; a.vibracaoMs = vibMs; a.vibracaoForca = vibF;
            return a;
        }

        public static void Preencher(TabelaArmas t)
        {
            t.armas.Clear();
            // ARM-01 brancas (damage base 1; targetrange 10; weaponrange 1,6; ARMOUR_PENETRATING); rumble punho/taco 60 ms 0,23, faca 60 ms 0,1
            t.armas.Add(N("Punhos", ClasseArma.Punhos, 1, 10, 1.6f, 0, 0, 0, 0, 0, 1, 60, 0.23f));
            var taco = N("Taco", ClasseArma.Taco, 1, 10, 1.6f, 0, 0, 0, 0, 0, 1, 60, 0.23f); taco.atravessaColete = true; t.armas.Add(taco);
            var sinuca = N("TacoDeSinuca", ClasseArma.Taco, 1, 10, 1.6f, 0, 0, 0, 0, 0, 1, 60, 0.23f); sinuca.atravessaColete = true; t.armas.Add(sinuca);
            var pau = N("PedacoDePau", ClasseArma.Taco, 0.8f, 10, 1.6f, 0, 0, 0, 0, 0, 1, 60, 0.23f); t.armas.Add(pau);   // Pipa Verse (usa a lógica do taco)
            var faca = N("Faca", ClasseArma.Faca, 1, 10, 1.6f, 0, 0, 0, 0, 0, 1, 60, 0.1f); faca.atravessaColete = true; faca.permitida = false; t.armas.Add(faca);   // 16/10 (Eduardo): faca e garrafa NÃO entram em briga
            var garrafa = N("GarrafaQuebrada", ClasseArma.Faca, 0.6f, 10, 1.4f, 0, 0, 0, 0, 0, 1, 60, 0.1f); garrafa.permitida = false; t.armas.Add(garrafa);
            // ARM-03 fogo (dano, intervalo ms, força, pente/máx, recarga ms, alcance mira/arma, precisão); vibração pistola 110/0,02, deagle 150/0,1, escopeta 200/1,0
            t.armas.Add(N("Pistola", ClasseArma.ArmaDeFogo, 25, 45, 50, 333, 50, 17, 1500, 2000, 0.5f, 110, 0.02f));
            t.armas.Add(N("Deagle", ClasseArma.ArmaDeFogo, 40, 45, 50, 333, 75, 9, 1500, 2000, 0.5f, 150, 0.1f));
            var esc = N("Escopeta", ClasseArma.ArmaDeFogo, 20, 35, 35, 1233, 15, 8, 80, 2933, 0.08f, 200, 1.0f); esc.quebraMais = true; esc.chumbos = 8; t.armas.Add(esc);
            var bar = N("Baretta", ClasseArma.ArmaDeFogo, 10, 35, 40, 433, 12, 10, 80, 2933, 0.05f, 200, 1.0f); bar.quebraMais = true; bar.chumbos = 8; t.armas.Add(bar);
            t.armas.Add(N("MicroUzi", ClasseArma.ArmaDeFogo, 20, 45, 50, 66, 40, 50, 1200, 2266, 0.55f, 110, 0.02f));
            t.armas.Add(N("MP5", ClasseArma.ArmaDeFogo, 20, 55, 60, 66, 50, 30, 1200, 1666, 0.55f, 110, 0.02f));
            var ak = N("AK47", ClasseArma.ArmaDeFogo, 30, 55, 65, 133, 75, 30, 600, 2066, 0.5f, 110, 0.05f); ak.recargaRapidaMs = 1166; t.armas.Add(ak);
            var m4 = N("M4", ClasseArma.ArmaDeFogo, 30, 65, 70, 133, 75, 30, 600, 2066, 0.5f, 110, 0.05f); m4.recargaRapidaMs = 1166; t.armas.Add(m4);
            t.armas.Add(N("Sniper", ClasseArma.ArmaDeFogo, 20, 50, 1500, 400, 100, 10, 5, 2066, 10, 150, 0.1f));
            t.armas.Add(N("M40a1", ClasseArma.ArmaDeFogo, 20, 50, 1500, 333, 100, 5, 5, 1300, 10, 150, 0.1f));
            t.armas.Add(N("RPG", ClasseArma.ArmaDeFogo, 0, 50, 100, 800, 0, 1, 8, 2066, 1, 200, 1.0f));
            foreach (var a in t.armas) if (a.classe == ClasseArma.ArmaDeFogo) a.permitida = false;   // fora do escopo da briga de mão
            // ARM-04 arma "OBJECT": COLLISION, dano 5, targetrange 30, physics force 20, reaparece em 75 ms
            var obj = N("Objeto", ClasseArma.Objeto, 5, 30, 30, 75, 20, 1, 1, 0, 1, 60, 0.1f); t.armas.Add(obj);
            var gran = N("Granada", ClasseArma.Objeto, 0, 30, 30, 0, 33, 1, 1, 0, 1, 200, 1.0f); gran.espoletaMs = 5000; gran.herdaVelocidade = 5; gran.permitida = false; t.armas.Add(gran);
            var molo = N("Molotov", ClasseArma.Objeto, 0, 30, 30, 0, 20, 1, 1, 0, 1, 200, 1.0f); molo.explodeNoImpacto = true; molo.herdaVelocidade = 8; molo.permitida = false; t.armas.Add(molo);
        }
    }
}
