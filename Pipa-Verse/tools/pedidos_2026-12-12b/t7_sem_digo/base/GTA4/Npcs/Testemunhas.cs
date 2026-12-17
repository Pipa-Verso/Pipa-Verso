using System;
using System.Collections.Generic;
using UnityEngine;

namespace PipaVerse.GTA4
{
    // POL-03: testemunhas. Um crime só vira "procurado" se alguém (morador ou policial) estiver no raio do evento e o perceber
    // (briga 20 m de vista / 10 m de som; tiro/rojão 45 m de vista / 100 m de som — TabelaEventos).
    // O morador denuncia ao terminar a ligação (TLigar); o policial que vê já conta na hora.
    // A frente de polícia assina AoTestemunhar / AoDenunciar e soma os pontos (EXE-08) no nível de procurado.
    public static class Testemunhas
    {
        public class Registro
        {
            public EventoUrbano evento;
            public int testemunhas;
            public bool policialViu, denunciado, registradoSozinho;
            public float ultimaVez;
            public readonly HashSet<int> quem = new HashSet<int>();
        }

        // EXE-08 (fila de crimes não vistos): se ninguém confirmar, o GTA registra sozinho em 10 s e apaga em 15 s.
        // No Pipa Verse o padrão é NÃO registrar sem testemunha (POL-03); ligue para ter o comportamento do GTA.
        public static bool RegistrarSemTestemunha = false;
        public static float SegundosParaRegistrarSozinho = 10f, SegundosParaApagar = 15f;

        // Um policial viu (ou um morador viu) o crime: (evento, quem viu).
        public static event Action<EventoUrbano, GameObject> AoTestemunhar;
        // Alguém denunciou (ligação terminou ou policial presenciou): (evento, quem denunciou; null = registro automático).
        public static event Action<EventoUrbano, GameObject> AoDenunciar;

        static readonly Dictionary<int, Registro> registros = new Dictionary<int, Registro>();
        static readonly List<int> apagar = new List<int>();
        static bool ligado;

        // Liga a escuta do barramento (chamado pelo InstaladorIaNpc).
        public static void Ligar()
        {
            if (ligado) return; ligado = true;
            EventosUrbanos.AoAnunciar += e => { if (e.crime) registros[e.id] = new Registro { evento = e, ultimaVez = Time.time }; };
        }

        public static void Viu(in EventoUrbano e, GameObject testemunha, bool policial)
        {
            if (!e.crime || testemunha == null || testemunha == e.autor) return;
            if (!registros.TryGetValue(e.id, out var r)) { r = new Registro { evento = e }; registros[e.id] = r; }
            if (!r.quem.Add(testemunha.GetInstanceID())) return;
            r.testemunhas++; r.ultimaVez = Time.time;
            AoTestemunhar?.Invoke(e, testemunha);
            if (policial && !r.policialViu) { r.policialViu = true; Denunciar(e, testemunha); }
        }

        public static void Denunciar(in EventoUrbano e, GameObject quem)
        {
            if (!e.crime) return;
            if (!registros.TryGetValue(e.id, out var r)) { r = new Registro { evento = e }; registros[e.id] = r; }
            if (r.denunciado) return;
            r.denunciado = true; r.ultimaVez = Time.time;
            AoDenunciar?.Invoke(e, quem);
        }

        public static int QuantasViram(int idEvento) => registros.TryGetValue(idEvento, out var r) ? r.testemunhas : 0;
        public static bool FoiDenunciado(int idEvento) => registros.TryGetValue(idEvento, out var r) && r.denunciado;
        public static IEnumerable<Registro> Registros => registros.Values;

        // Chamado a cada ~0,5 s pelo InstaladorIaNpc: fila de 10 s / 15 s.
        public static void Atualizar()
        {
            float t = Time.time; apagar.Clear();
            foreach (var kv in registros)
            {
                var r = kv.Value; float idade = t - r.evento.criadoEm;
                if (RegistrarSemTestemunha && !r.denunciado && !r.registradoSozinho && r.testemunhas == 0 && idade >= SegundosParaRegistrarSozinho)
                { r.registradoSozinho = true; Denunciar(r.evento, null); }
                if (idade >= Mathf.Max(SegundosParaApagar, r.evento.duracao + 30f)) apagar.Add(kv.Key);
            }
            foreach (int k in apagar) registros.Remove(k);
        }
    }
}
