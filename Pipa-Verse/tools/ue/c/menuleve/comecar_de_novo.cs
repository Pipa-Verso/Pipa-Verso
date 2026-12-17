if (!PipaVerse.Demo.TelaAbertura.MenuAberto) return "menu leve nao esta aberto";
if (!PipaVerse.Demo.EstadoDemo.SemGravarTeste) return "SEM a trava sem_gravar: nao vou apagar o save";
var m = UnityEngine.Object.FindFirstObjectByType<PipaVerse.Demo.MenuInicial>(); m.aoReiniciar(); return "comecar de novo";
