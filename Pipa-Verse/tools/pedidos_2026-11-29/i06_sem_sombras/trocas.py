# -*- coding: utf-8 -*-
# i06 (29/11/2026) — NENHUMA sombra no jogo. Lista de trocas do aplicar.py:
# (arquivo relativo à raiz do projeto Unity, texto antigo, texto novo, quantas vezes o antigo TEM de aparecer).
# MD5_PARTIDA: md5 de cada arquivo quando a correção foi escrita (30/11/2026); o aplicador recusa se mudou.
S = "Assets/PipaVerse/"
TROCAS = []
MD5_PARTIDA = {
    "Assets/PipaVerse/Config/PipaVerse_URP.asset": "1aa84bc347e8c6bc99f7d4e116b0a58b",
    "ProjectSettings/QualitySettings.asset": "ebdf9e2e250ddfa05dd456bd04494d3b",
    "Assets/PipaVerse/Scripts/Mundo/CicloDiaNoite.cs": "95403c2a8178e87f466a8c7d0e1e6ffd",
    "Assets/PipaVerse/Scripts/Mundo/PerfilGrafico.cs": "c582b4b0db3cd26dfd2ba4716596b9dc",
    "Assets/PipaVerse/Scripts/Mundo/SombraConstrucao.cs": "2fdc2dfe0410fb28f8cc39436874952e",
    "Assets/PipaVerse/Scripts/GTA4/Mundo/LuzEstudio.cs": "6c3b2fb479e15c449ab716e1727cebaa",
    "Assets/PipaVerse/Editor/QualidadeVisual.cs": "ed720b7d498b3f8a3a55952771cf075d",
}


def T(rel, velho, novo, n=1): TROCAS.append((rel, velho, novo, n))


# 1) Asset URP (o ÚNICO usado: GraphicsSettings m_CustomRenderPipeline e as 6 qualidades apontam para o guid 81397023...).
#    Sem estes, o URP não cria mapa de sombra do sol nem atlas das luzes e não roda nenhum passe ShadowCaster.
URP = S + "Config/PipaVerse_URP.asset"
T(URP, "  m_MainLightShadowsSupported: 1\n", "  m_MainLightShadowsSupported: 0\n")
T(URP, "  m_AdditionalLightShadowsSupported: 1\n", "  m_AdditionalLightShadowsSupported: 0\n")
T(URP, "  m_AnyShadowsSupported: 1\n", "  m_AnyShadowsSupported: 0\n")
T(URP, "  m_SoftShadowsSupported: 1\n", "  m_SoftShadowsSupported: 0\n")

# 2) QualitySettings: "Shadows" das 6 qualidades = 0 (Disable). Very Low/Low já eram 0.
QS = "ProjectSettings/QualitySettings.asset"
T(QS, "\n    shadows: 1\n", "\n    shadows: 0\n", 1)   # Medium
T(QS, "\n    shadows: 2\n", "\n    shadows: 0\n", 3)   # High, Very High, Ultra

# 3) CicloDiaNoite: sol/lua sem sombra; luzes de poste nunca ganham sombra
CDN = S + "Scripts/Mundo/CicloDiaNoite.cs"
T(CDN, "        public static int SombrasPostesMax { get; set; } = SOMBRAS_PERTO;\n",
       "        // i06 (29/11/2026, Eduardo: \"não precisa mais de sombra nesse jogo\"): sempre 0 — nenhum poste faz sombra; o PerfilGrafico\n"
       "        // ainda escreve 4/0 aqui e é ignorado. Com 0 vale a regra que já existia: lâmpada que alcança uma sala de dentro não acende\n"
       "        // com a câmera na sala (a luz não vaza pelo teto).\n"
       "        public static int SombrasPostesMax { get => 0; set { } }\n")
T(CDN, "            if (sol != null) { solCor0 = sol.color; solForca0 = sol.intensity; solYaw0 = sol.transform.eulerAngles.y; }\n",
       "            if (sol != null) { solCor0 = sol.color; solForca0 = sol.intensity; solYaw0 = sol.transform.eulerAngles.y; }\n"
       "            if (sol != null) sol.shadows = LightShadows.None;   // i06 (29/11/2026): sol e lua (a mesma luz) sem sombra\n")
T(CDN, "                if (luzSombra[k] > 0f) { if (l.shadows != LightShadows.Soft) l.shadows = LightShadows.Soft; l.shadowStrength = Mathf.SmoothStep(0f, 1f, luzSombra[k]); }\n"
       "                else if (l.shadows != LightShadows.None) l.shadows = LightShadows.None;\n",
       "                if (l.shadows != LightShadows.None) l.shadows = LightShadows.None;   // i06 (29/11/2026): poste nunca faz sombra (era Soft)\n")

# 4) PerfilGrafico: distância de sombra 0 em todo nível (era 35/50/70 m) — segunda trava em runtime, mesmo se alguém religar o asset
PG = S + "Scripts/Mundo/PerfilGrafico.cs"
T(PG, "            urp.shadowDistance = q == 0 ? 35f : q == 1 ? 50f : 70f;\n",
      "            urp.shadowDistance = 0f;   // i06 (29/11/2026): nenhuma sombra no jogo (era 35/50/70 m por nível)\n")

# 5) SombraConstrucao (T04 de 26/11): a varredura a cada 2 s não tem mais função (não existe sombra) — não sobe mais
SC = S + "Scripts/Mundo/SombraConstrucao.cs"
T(SC, "        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]\n        static void Subir()\n        {\n            if (inst != null) return;\n",
      "        /// <summary>i06 (29/11/2026): sem sombra no jogo, a varredura periódica não sobe (só gastava CPU). EhConstrucao continua.</summary>\n"
      "        public static bool VarreduraLigada = false;\n\n"
      "        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]\n        static void Subir()\n        {\n            if (inst != null || !VarreduraLigada) return;\n")

# 6) LuzEstudio: a luz principal do estúdio não faz mais sombra Soft
LE = S + "Scripts/GTA4/Mundo/LuzEstudio.cs"
T(LE, "                l.shadows = i == 0 && sombraPrincipal ? LightShadows.Soft : LightShadows.None;\n",
      "                l.shadows = LightShadows.None;   // i06 (29/11/2026): nenhuma sombra (era Soft na principal com sombraPrincipal)\n")

# 7) QualidadeVisual (menu do editor, chamado também por MontarTudo): não religa mais as sombras do asset URP nem do sol
QV = S + "Editor/QualidadeVisual.cs"
T(QV, "            Set(\"m_SoftShadowsSupported\", p => p.boolValue = true);",
      "            Set(\"m_SoftShadowsSupported\", p => p.boolValue = false);   // i06 (29/11/2026): sem sombra no jogo")
T(QV, "            Set(\"m_MainLightShadowsSupported\", p => p.boolValue = true);",
      "            Set(\"m_MainLightShadowsSupported\", p => p.boolValue = false);   // i06 (29/11/2026): sem sombra no jogo")
T(QV, "            if (sol != null) sol.shadows = LightShadows.Soft;",
      "            if (sol != null) sol.shadows = LightShadows.None;   // i06 (29/11/2026)")
