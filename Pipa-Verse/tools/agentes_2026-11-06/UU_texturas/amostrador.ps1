# Amostrador externo de memória do PipaVerse.exe (agente RR, 06/11/2026).
# Mede pelo Windows, sem depender do código do jogo: RAM do processo (working set, commit privado, picos) e memória de vídeo
# do processo (contadores "GPU Process Memory": Dedicated/Local = na placa, Shared/Non Local = RAM usada pela placa), e o
# orçamento de vídeo que o driver dá (DXGI QueryVideoMemoryInfo do próprio amostrador; é por processo mas igual para todos).
# Segue o processo pelo caminho do .exe (acompanha o reinício do percurso, que abre um processo novo).
# Uso: powershell -File amostrador.ps1 -Exe "D:\...\PipaVerse.exe" -Saida "...\amostras.csv" [-Intervalo 2] [-Fim 1800]
param([string]$Exe, [string]$Saida, [double]$Intervalo = 2, [int]$Fim = 1800, [string]$Marca = "")

$cs = @"
using System; using System.Runtime.InteropServices;
public static class Dxgi {
  [DllImport("dxgi.dll")] static extern int CreateDXGIFactory1(ref Guid iid, out IntPtr f);
  [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int Enum1(IntPtr s, uint i, out IntPtr a);
  [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int Desc1(IntPtr s, IntPtr d);
  [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int QI(IntPtr s, ref Guid iid, out IntPtr o);
  [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int QVMI(IntPtr s, uint node, int grupo, IntPtr info);
  [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate uint Rel(IntPtr s);
  static T F<T>(IntPtr o, int i) { return (T)(object)Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(Marshal.ReadIntPtr(o), i * IntPtr.Size), typeof(T)); }
  // devolve "nome|dedicada|orcLocal|usoLocal|orcNaoLocal|usoNaoLocal" do adaptador com mais memória dedicada
  public static string Ler() {
    Guid gF = new Guid("770aae78-f26f-4dba-a829-253c83d1b387"), gA3 = new Guid("645967A4-1392-4310-A798-8053CE3E93FD");
    IntPtr f; if (CreateDXGIFactory1(ref gF, out f) < 0) return "erro";
    string melhor = "sem"; long maior = -1; IntPtr d = Marshal.AllocHGlobal(512), info = Marshal.AllocHGlobal(64);
    for (uint i = 0; ; i++) {
      IntPtr a; if (F<Enum1>(f, 12)(f, i, out a) < 0) break;
      F<Desc1>(a, 10)(a, d);
      string nome = Marshal.PtrToStringUni(d); long ded = Marshal.ReadInt64(d, 272); int flags = Marshal.ReadInt32(d, 304);
      IntPtr a3; if ((flags & 2) == 0 && ded > maior && F<QI>(a, 0)(a, ref gA3, out a3) >= 0) {
        F<QVMI>(a3, 14)(a3, 0, 0, info); long ob = Marshal.ReadInt64(info, 0), ou = Marshal.ReadInt64(info, 8);
        F<QVMI>(a3, 14)(a3, 0, 1, info); long nb = Marshal.ReadInt64(info, 0), nu = Marshal.ReadInt64(info, 8);
        melhor = nome + "|" + ded + "|" + ob + "|" + ou + "|" + nb + "|" + nu; maior = ded; F<Rel>(a3, 2)(a3);
      }
      F<Rel>(a, 2)(a);
    }
    Marshal.FreeHGlobal(d); Marshal.FreeHGlobal(info); F<Rel>(f, 2)(f); return melhor;
  }
}
"@
Add-Type -TypeDefinition $cs
$MB = 1MB
"t_s,hora,pid,ws_MB,ws_pico_MB,commit_MB,commit_pico_MB,vid_dedicada_MB,vid_compartilhada_MB,orc_local_MB,orc_naolocal_MB,adaptador_dedicada_MB,cena_log,marca" | Out-File -Encoding utf8 $Saida
$log = Join-Path $env:USERPROFILE "AppData\LocalLow\Pipa Verse\Pipa Verse\Player.log"
$t0 = Get-Date; $semProc = 0
while (((Get-Date) - $t0).TotalSeconds -lt $Fim) {
  $p = Get-Process PipaVerse -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $Exe } | Select-Object -First 1
  if ($null -eq $p) { $semProc++; if ($semProc -gt 40) { break }; Start-Sleep -Milliseconds 500; continue }
  $semProc = 0
  $ded = 0; $sha = 0
  try {
    $c = Get-Counter -Counter "\GPU Process Memory(pid_$($p.Id)_*)\Dedicated Usage","\GPU Process Memory(pid_$($p.Id)_*)\Shared Usage" -ErrorAction SilentlyContinue
    foreach ($s in $c.CounterSamples) { if ($s.Path -like "*dedicated usage") { $ded += $s.CookedValue } else { $sha += $s.CookedValue } }
  } catch {}
  $dx = ([Dxgi]::Ler()).Split('|')
  $cena = ""
  try { $l = Get-Content $log -Tail 400 -ErrorAction SilentlyContinue | Select-String -Pattern '\[Memoria\] (\S+)|\[MemVideo\] cena (\S+)|Prologo|prologo|\[Percurso\]' | Select-Object -Last 1; if ($l) { $cena = ($l.Line -replace '[,"]', ' ').Substring(0, [Math]::Min(70, $l.Line.Length)) } } catch {}
  $p.Refresh()
  $linha = "{0:F0},{1},{2},{3:F0},{4:F0},{5:F0},{6:F0},{7:F0},{8:F0},{9:F0},{10:F0},{11:F0},{12},{13}" -f ((Get-Date) - $t0).TotalSeconds, (Get-Date -Format HH:mm:ss), $p.Id,
    ($p.WorkingSet64 / $MB), ($p.PeakWorkingSet64 / $MB), ($p.PrivateMemorySize64 / $MB), ($p.PeakPagedMemorySize64 / $MB), ($ded / $MB), ($sha / $MB),
    ([double]$dx[2] / $MB), ([double]$dx[4] / $MB), ([double]$dx[1] / $MB), $cena, $Marca
  Add-Content -Encoding utf8 $Saida $linha
  Start-Sleep -Milliseconds ([int]($Intervalo * 1000))
}
