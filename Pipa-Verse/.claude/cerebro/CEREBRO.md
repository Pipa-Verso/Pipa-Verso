# CÉREBRO DO PIPA VERSE

Gerado em 17/12/2026 09:12. 109 leis/correções, 113 memórias de projeto.

- `LEIS.md`: tudo o que é PROIBIDO ou OBRIGATÓRIO (ler inteiro antes de julgar)
- `PROJETO.md`: índice de cada sistema/asset/ferramenta, com o arquivo da memória completo
- `production/session-state/active.md`: o checkpoint da sessão atual

## O jogo

Pipa Verse is a kite-flying ("empinar pipa") game set in a Brazilian favela-style hillside neighborhood ("Reelo City"): stone stairways, painted plaster houses, lajes with blue water tanks, a campinho. Player avatar "Digo" is a kid; neighbours (moradores/NPCs) walk, sweep, sit, play amarelinha.

- The git repo is the `Pipa-Verse/` subfolder (remote github.com/iMagik367/Pipa-Verse, Git LFS for assets/builds), not the parent `Pipa Verse/` folder.
- **Current project: Unity `PipaVerse-Unity63`, editor 6000.3.25f1**, with the Genies Avatar SDK embedded in Packages. Older versions: `PipaVerse-Unity` (previous Unity, web build) and `jogo-pipa` (Three.js/Vite prototype, `npm run dev` on 5173).
- Player = Genies avatar with its own skeleton/Animator only; Meshy models are reserved for NPCs (explicit user priority, 2026-09-28).
- Uses the Claude Code Game Studios (CCGS) template in `Pipa-Verse/.claude` (49 agents, ~70 skills like /start, /dev-story, /gate-check). CLAUDE.md still says engine "[CHOOSE]" and imports the Godot reference — /setup-engine was never run for Unity.
- Key docs: `design/gdd/locomocao-calculada.md` (procedural IK locomotion spec), `design/referencia_visual_reelo_city.md` (palette + 3D element list), `PipaVerse_Biblia_Mestra_v1(1).html` (master bible).

**Why:** the user wants every session to already know the project context from earlier sessions.
**How to apply:** read `Pipa-Verse/production/session-state/active.md` first for the latest status; see [[pipa-verse-status]] and [[pipa-verse-unity-tooling]].

## O Eduardo

The user (named Eduardo in project docs) directs Pipa Verse: sends visual references, asks for realistic, calculated motion rather than canned animations, and speaks Brazilian Portuguese — reply in pt-BR. 2026-10-02: "nunca fale ingles aqui, sempre em portugues" — EVERY message, including short progress notes between tool calls, must be in Portuguese, never English. Project docs and commit messages are in Portuguese too.

Related: [[pipa-verse-overview]].
