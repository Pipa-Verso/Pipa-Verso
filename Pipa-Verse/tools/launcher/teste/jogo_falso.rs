// "PipaVerse.exe" falso para testes: grava os argumentos recebidos e sai.
#![windows_subsystem = "windows"]
fn main() {
    let args: Vec<String> = std::env::args().skip(1).collect();
    let dir = std::env::current_exe().unwrap().parent().unwrap().to_path_buf();
    let _ = std::fs::write(dir.join("ultima_abertura.txt"), args.join("\n"));
}
