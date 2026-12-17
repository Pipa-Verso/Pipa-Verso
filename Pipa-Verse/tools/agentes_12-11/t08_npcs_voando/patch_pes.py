# t08: edição mínima no PesNoChaoNpc.cs (relê do disco; idempotente)
import sys, io
P = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/PipaVerse/Scripts/Avatar/PesNoChaoNpc.cs"
s = io.open(P, encoding="utf-8-sig", newline="").read()
if "LimitarSentado" in s: print("ja aplicado"); sys.exit(0)
nl = "\r\n" if "\r\n" in s else "\n"
a1 = "                congelado = ajuste; soltando = SOLTAR_S;" + nl + "                Elevar();" + nl + "                return;"
assert s.count(a1) == 1, "ancora 1"
s = s.replace(a1, "                congelado = ajuste; soltando = SOLTAR_S;" + nl + "                Elevar();" + nl +
    "                LimitarSentado();   // t08 12/11/2026: sentado nunca sobe acima da cadeira (\"o cara voando\")" + nl + "                return;")
a2 = "        /// <summary>03/11/2026: sobe o corpo inteiro (raiz da pose = quadril)"
assert s.count(a2) == 1, "ancora 2"
novo = [
"        /// <summary>",
"        /// t08 12/11/2026 (Eduardo, vídeo \"Npcs voando\": \"O cara voando. Normal a pipa, né?\" — pai do piquenique 2 da Praça do Vento",
"        /// sentado no céu, entre as pipas): sentado na cadeira, o ajuste congelado e a elevação são SOMADOS ao quadril sem olhar o chão.",
"        /// Quadro em que o Animator não reescreve o quadril e escapa da marca de cima (build b8, mesmo com ela: 2,9 → 4,2 → 5,6 m) soma",
"        /// de novo e o corpo sobe sem parar. Aqui a sola mede o chão de verdade: o pé mais baixo do sentado nunca fica mais que",
"        /// <see cref=\"elevacao\"/> + <see cref=\"SENTADO_FOLGA_MAX\"/> acima do chão; se ficar, o corpo desce até esse limite.",
"        /// No quadro certo a sola está exatamente na elevação (o congelado pôs o pé da pose sentada no chão) e nada muda.",
"        /// </summary>",
"        void LimitarSentado()",
"        {",
"            float f = Mathf.Min(Folga(peE, solaPe, 0), Folga(peD, solaPe, 1), Folga(dedoE, solaDedo, 2), Folga(dedoD, solaDedo, 3));",
"            if (f == float.MaxValue) return;",
"            float max = Mathf.Max(0f, elevacao) + SENTADO_FOLGA_MAX;",
"            if (f <= max) return;",
"            quadril.position += Vector3.up * (max - f);",
"            CorrecaoSentado = f - max; SentadosCorrigidos++;",
"        }",
"",
"        /// <summary>t08: m acima da elevação da cadeira que a sola do sentado pode ficar (balanço do pé pendurado na pose).</summary>",
"        public static float SENTADO_FOLGA_MAX = 0.05f;",
"        /// <summary>t08: quadros em que algum sentado estava subindo sozinho e foi trazido de volta (para a prova).</summary>",
"        public static int SentadosCorrigidos;",
"        /// <summary>t08: última descida (m) aplicada neste morador pelo <see cref=\"LimitarSentado\"/>.</summary>",
"        public float CorrecaoSentado { get; private set; }",
"",
]
s = s.replace(a2, nl.join(novo) + nl + a2)
io.open(P, "w", encoding="utf-8-sig", newline="").write(s)
print("aplicado")
