import sys, re
p = sys.argv[1]; s = open(p, encoding='utf-8').read()
a = s.index('        // ------------------------------------------------------------------ fios da rede elétrica (sem colisor na cena)')
b = s.index('        /// <summary>Quantas árvores foram lidas (para a medição).</summary>')
novo = '''        // ------------------------------------------------------------------ postes e fios (sem colisor na cena)
        /// <summary>
        /// 30/10/2026: o segmento a–b (engrossado de <paramref name="raio"/> + 0,3 m de folga) passa num poste ou cabo? Os mesmos
        /// postes e cabos em que a pipa e a linha enroscam (<see cref="ObstaculosPipa"/>: rede elétrica, fios da Vila e da Laje Nova,
        /// ramais das casas). Antes só os cabos legíveis da RedeEletrica entravam aqui, e a molecada da Vila era mandada para um céu
        /// com a linha cruzando o fio: enroscava e, 15 s depois, soltava outra no mesmo lugar.
        /// </summary>
        public static bool FioNoCaminho(Vector3 a, Vector3 b, float raio) => ObstaculosPipa.Toca(a, b, raio + 0.3f, out _, out _);

        /// <summary>Quantos trechos de cabo há (para a medição).</summary>
        public static int FiosLidos() { ObstaculosPipa.Toca(Vector3.zero, Vector3.zero, 0f, out _, out _); return ObstaculosPipa.TrechosFio; }

'''
s = s[:a] + novo + s[b:]
old = "e dos cabos da rede elétrica (malhas de RedeEletrica, que não têm colisor)."
assert s.count(old) == 1; s = s.replace(old, "e dos postes e cabos de <see cref=\"ObstaculosPipa\"/> (os mesmos em que a pipa enrosca).")
open(p, 'w', encoding='utf-8').write(s); print("ok", p)
