using UnityEngine;

namespace PipaVerse.GTA4
{
    // NPC-13: as 5 reações a choque do ShockingEvents.dat (letras H W G A F do arquivo).
    // H = olhar, W = assistir (321), G = ir ver (323), A = sair apressado (324), F = fugir (322).
    public struct PesosChoque
    {
        public float olhar, assistir, irVer, sairApressado, fugir;
        public PesosChoque(float o, float a, float i, float s, float f) { olhar = o; assistir = a; irVer = i; sairApressado = s; fugir = f; }
        public float Soma => olhar + assistir + irVer + sairApressado + fugir;
    }

    // Uma linha do ShockingEvents.dat (NPC-12) — colunas confirmadas pelo cabeçalho do arquivo.
    public struct ChoqueGta
    {
        public string nomeGta;         // nome do tipo no exe (EXE-07)
        public int prioridadeChoque;   // 0–3
        public float vida;             // s ("Vida" do .dat; 0 = instantâneo)
        public float raioVisual, raioSom;
        public float assistirMin, assistirMax;  // s
        public float chancePed;        // % (0–1) de o pedestre comum reagir
        public PesosChoque ped;        // pesos O A I S F do pedestre comum
        public float chanceNoCarro;    // % (0–1) de quem está no carro reagir (só olha)
        public float chanceJogadorAutor; // % quando o autor é o jogador
        public PesosChoque jogadorAutor;
    }

    // Raios/duração/prioridade padrão por tipo de evento (ShockingEvents.dat do GTA IV + prioridades dos CEvent do exe).
    // NPC-03 (prioridade do exe), NPC-12 (ShockingEvents.dat), EXE-08 (pontos de crime). Números do relatório 03_ia_npcs.md.
    public static class TabelaEventos
    {
        static ChoqueGta C(string nome, int pr, float vida, float vis, float aud, float wmin, float wmax,
                           float pct, PesosChoque p, float pctCarro, float pctJog, PesosChoque pj)
            => new ChoqueGta { nomeGta = nome, prioridadeChoque = pr, vida = vida, raioVisual = vis, raioSom = aud, assistirMin = wmin, assistirMax = wmax,
                               chancePed = pct / 100f, ped = p, chanceNoCarro = pctCarro / 100f, chanceJogadorAutor = pctJog / 100f, jogadorAutor = pj };
        static PesosChoque P(float o, float a, float i, float s, float f) => new PesosChoque(o, a, i, s, f);

        // NPC-12: linha do ShockingEvents.dat usada por cada tipo. [confirmado] salvo onde diz [inferido].
        public static ChoqueGta Choque(TipoEvento t)
        {
            switch (t)
            {
                case TipoEvento.Exibicao:              return C("SexyCar", 0, 0, 25, 0, 2, 4, 20, P(9,1,0,0,0), 20, 20, P(9,1,0,0,0));
                case TipoEvento.PedestreCorrendo:      return C("RunningPed", 0, 0, 20, 5, 2, 4, 80, P(9,2,0,0,0), 5, 80, P(9,1,0,0,0));
                case TipoEvento.CorrendoArmado:        return C("VisibleWeapon HANDGUN", 1, 0, 10, 0, 2, 4, 60, P(5,1,0,0,0), 30, 60, P(5,1,0,0,0));
                case TipoEvento.ArmaApontada:          return C("VisibleWeapon HANDGUN", 1, 0, 10, 0, 2, 4, 60, P(5,1,0,0,0), 30, 60, P(5,1,0,0,0));
                case TipoEvento.BuzinaLonga:           return C("HornSounded", 1, 1, 10, 10, 2, 4, 100, P(8,1,0,0,0), 40, 100, P(8,1,0,0,0));
                case TipoEvento.PassagemAerea:         return C("PlaneFlyby", 1, 0, 30, 25, 5, 10, 100, P(6,4,0,0,0), 10, 100, P(6,4,0,0,0));
                case TipoEvento.VeiculoRoubado:        return C("SeenCarStolen", 2, 10, 25, 20, 2, 10, 100, P(0,5,0,0,0), 10, 100, P(0,5,0,0,0));
                case TipoEvento.SireneLigada:          return C("HelicopterOverhead", 2, 0, 30, 25, 2, 4, 100, P(0,0,0,5,0), 10, 100, P(0,0,0,5,0)); // [inferido] sirene ≈ helicóptero em cima
                case TipoEvento.Briga:
                case TipoEvento.GolpeVisto:
                case TipoEvento.PolicialAgredido:      return C("SeenMeleeAction", 2, 3, 20, 10, 5, 10, 100, P(0,4,4,4,0), 80, 100, P(0,4,4,4,0));
                case TipoEvento.BrigaDeGangue:         return C("SeenGangFight", 2, 6, 20, 10, 5, 10, 100, P(0,4,4,4,0), 90, 100, P(0,4,4,4,0));
                case TipoEvento.Atropelamento:         return C("PedRunOver", 2, 3, 10, 10, 5, 10, 95, P(1,1,6,2,0), 10, 95, P(1,1,6,2,0));
                case TipoEvento.Ferido:                return C("InjuredPed", 2, 4, 20, 20, 5, 10, 95, P(1,1,6,2,0), 10, 95, P(1,1,6,2,0));
                case TipoEvento.CorpoNoChao:           return C("DeadBody", 2, 0, 10, 0, 5, 10, 95, P(1,0,6,2,0), 10, 95, P(1,0,6,2,0));
                case TipoEvento.CarroNaCalcada:        return C("DrivingOnPavement", 3, 1, 10, 5, 4, 8, 100, P(4,5,0,0,0), 60, 100, P(4,6,0,0,0));
                case TipoEvento.CarroEmAltaVelocidade: return C("MadDriver", 3, 1, 10, 5, 2, 4, 100, P(0,4,0,1,0), 80, 100, P(0,4,0,1,0));
                case TipoEvento.BatidaCarro:           return C("CarCrash", 3, 2, 10, 10, 5, 10, 100, P(3,6,0,0,0), 90, 100, P(0,2,2,8,0));
                case TipoEvento.Fogo:                  return C("Fire", 3, 2, 20, 10, 5, 10, 100, P(0,3,0,3,0), 60, 100, P(0,3,0,3,0));
                case TipoEvento.Tiro:                  return C("GunshotFired", 3, 7, 45, 100, 2, 10, 100, P(0,0,0,0,8), 60, 100, P(0,0,0,0,8));
                case TipoEvento.LevouTiro:             return C("PedShot", 3, 2, 30, 30, 10, 10, 100, P(0,0,0,0,8), 50, 100, P(0,0,0,0,7));
                case TipoEvento.Explosao:              return C("Explosion", 3, 15, 100, 100, 5, 10, 100, P(0,4,0,2,4), 100, 100, P(0,4,0,2,4));
                // Pipa Verse (NPC-12 "No Pipa Verse"): rojão = som de tiro, mas sair apressado no lugar de fugir
                case TipoEvento.Rojao:                 return C("GunshotFired (rojão)", 3, 3, 45, 100, 2, 6, 100, P(4,2,0,4,0), 60, 100, P(4,2,0,4,0));
                // [inferido] não há linha no .dat: Grito/Pânico usam a linha do pedestre correndo com raio sonoro de pânico
                case TipoEvento.Grito:
                case TipoEvento.Panico:                return C("PanickedPed", 1, 2, 20, 15, 2, 4, 80, P(9,2,0,0,0), 5, 80, P(9,1,0,0,0));
                case TipoEvento.ObjetoQuebrado:        return C("(dano a propriedade)", 1, 1, 10, 10, 2, 4, 100, P(8,1,0,0,0), 40, 100, P(8,1,0,0,0)); // [inferido] = buzina
                case TipoEvento.ViuPolicial:           return C("SeenCop", 0, 1, 25, 0, 2, 4, 30, P(9,1,0,0,0), 10, 30, P(9,1,0,0,0)); // [inferido]
                default:                               return C("-", 0, 0.5f, 0, 0, 0, 0, 0, P(0,0,0,0,0), 0, 0, P(0,0,0,0,0));
            }
        }

        // NPC-03: prioridade do CEvent no exe (função virtual 2). [confirmado pela tabela] salvo [inferido].
        public static int PrioridadeExe(TipoEvento t)
        {
            switch (t)
            {
                case TipoEvento.LevouTiro:             return 92;  // vida baixa 92/93 [inferido: dano de tiro]
                case TipoEvento.Fogo:                  return 19;  // ev 59 fogo por perto (pegando fogo = 90)
                case TipoEvento.Empurrado:             return 80;  // colisões 80–83
                case TipoEvento.LevouGolpe:            return 70;  // ev 9 Damage: classe sem número fixo [inferido: acima de 68]
                case TipoEvento.Explosao:              return 69;  // ev 139 perigo iminente
                case TipoEvento.QuaseAtropelado:       return 68;  // ev 12
                case TipoEvento.ArmaApontada:          return 67;  // ev 31
                case TipoEvento.VeiculoRoubado:        return 52;  // ev 7
                case TipoEvento.Tiro:                  return 46;  // ev 15
                case TipoEvento.Rojao:                 return 46;  // ouvido como tiro
                case TipoEvento.Briga:
                case TipoEvento.BrigaDeGangue:
                case TipoEvento.PolicialAgredido:      return 44;  // ev 125 MeleeAction
                case TipoEvento.GolpeVisto:
                case TipoEvento.Ameacado:              return 43;  // ev 43 viu agressão/ameaça [inferido]
                case TipoEvento.CorrendoArmado:        return 31;  // ev 36 viu alguém que odeia (arma à mostra) [inferido]
                case TipoEvento.Ferido:                return 34;  // ev 119
                case TipoEvento.Atropelamento:         return 34;  // ev 134 RanOverPed [inferido = ferido]
                case TipoEvento.ViuPolicial:           return 24;  // ev 72
                case TipoEvento.CorpoNoChao:           return 18;  // ev 11
                case TipoEvento.Panico:
                case TipoEvento.Grito:                 return 13;  // ev 65
                default:                               return 23;  // ev 132 evento chocante genérico
            }
        }

        // EXE-08: pontos de procurado por crime (CWanted::ReportCrime, multiplicador 1).
        public static int PontosCrime(TipoEvento t)
        {
            switch (t)
            {
                case TipoEvento.Briga: case TipoEvento.GolpeVisto: case TipoEvento.LevouGolpe: return 5;   // HIT_PED
                case TipoEvento.PolicialAgredido: return 20;               // HIT_COP
                case TipoEvento.LevouTiro: return 30;                      // SHOOT_PED
                case TipoEvento.Atropelamento: return 18;                  // RUNOVER_PED
                case TipoEvento.Explosao: return 25;                       // CAUSE_EXPLOSION
                case TipoEvento.Fogo: return 20;                           // PED/CAR_SET_ON_FIRE
                case TipoEvento.VeiculoRoubado: return 15;                 // STEAL_VEHICLE
                case TipoEvento.CarroNaCalcada: case TipoEvento.CarroEmAltaVelocidade: return 5; // RECKLESS_DRIVING
                case TipoEvento.ObjetoQuebrado: case TipoEvento.BatidaCarro: return 2; // DAMAGE_TO_PROPERTY
                default: return 0;                                          // ARMA à mostra, tiro sem acerto: só aviso (0)
            }
        }

        public static bool EhCrime(TipoEvento t) => PontosCrime(t) > 0 || t == TipoEvento.Tiro || t == TipoEvento.ArmaApontada || t == TipoEvento.CorrendoArmado;

        // Eventos que acontecem COM o NPC (só a vítima recebe pela via direta).
        public static bool EhDireto(TipoEvento t) =>
            t == TipoEvento.LevouGolpe || t == TipoEvento.LevouTiro || t == TipoEvento.Empurrado ||
            t == TipoEvento.QuaseAtropelado || t == TipoEvento.Ameacado;

        public static EventoUrbano Padrao(TipoEvento tipo)
        {
            var c = Choque(tipo);
            float vis = c.raioVisual, som = c.raioSom, vida = c.vida;
            if (EhDireto(tipo)) { vis = Mathf.Max(vis, 3f); som = Mathf.Max(som, 3f); vida = Mathf.Max(vida, 1f); }
            // "Vida 0" no .dat = vale enquanto a causa existe; quem anuncia de novo renova. Aqui: 2 s para alguém notar.
            if (vida <= 0f) vida = 2f;
            return new EventoUrbano
            {
                tipo = tipo, raioVisual = vis, raioSom = som, duracao = vida,
                prioridade = PrioridadeExe(tipo), prioridadeChoque = c.prioridadeChoque,
                crime = EhCrime(tipo), pontosCrime = PontosCrime(tipo)
            };
        }
    }
}
