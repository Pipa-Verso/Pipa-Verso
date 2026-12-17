import contextlib
import io
import json
from pathlib import Path
from tempfile import TemporaryDirectory
import unittest
import zipfile
from unittest.mock import patch

import conteudo as pipeline


class AndroidTests(unittest.TestCase):
    def setUp(self):
        temp = TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.base = Path(temp.name)
        self.root = self.base / "repo"
        self.project = self.root / "PipaVerse-Unity63"
        self.city = self.project / "Assets/PipaVerse/Cenas/ReeloCity.unity"
        self.city.parent.mkdir(parents=True)
        self.city.write_bytes(b"original")
        old = self.project / "Assets/PipaVerse/Gerado"
        old.mkdir()
        (old / "velho.asset").touch()
        for area in ("ProjectSettings", "Packages"):
            (self.project / area).mkdir()
        self.settings = self.project / "ProjectSettings/ProjectSettings.asset"
        self.settings.write_bytes(b"  scriptingDefineSymbols:\n    Android: KEEP;GENIES_PACOTE\n    Standalone: PC\n")
        mock = patch.multiple(pipeline, PROJECT=self.project, ROOT=self.root, git=lambda *args: "a"*40)
        mock.start()
        self.addCleanup(mock.stop)
        self.work = self.base / "Android" / ("a"*40) / "leve"

    def prepare(self):
        with contextlib.redirect_stdout(io.StringIO()):
            pipeline.prepare(self.base, "leve")

    def test_destino_curto(self):
        destino = self.base / "p7"
        with contextlib.redirect_stdout(io.StringIO()):
            pipeline.prepare(destino, "leve", short=True)
        config = json.loads((destino / "PVAndroid/android.json").read_text())
        self.assertEqual(config["revisao"], "a"*40)
        self.assertEqual(config["perfil"], "leve")
        with self.assertRaises(FileExistsError):
            pipeline.prepare(destino, "leve", short=True)

    def test_copia_independente_sem_reuso(self):
        self.prepare()
        copy = self.work / "PVAndroid"
        flags = (copy / "ProjectSettings/ProjectSettings.asset").read_bytes()
        self.assertIn(b"Android: KEEP;GENIES_SDK;TOOLBOX_FORCE_DEFAULT_LISTS;PV_OTIMIZADO", flags)
        self.assertIn(b"Standalone: PC", flags)
        self.assertNotIn(b"PV_OTIMIZADO", self.settings.read_bytes())
        self.assertFalse((copy / "Assets/PipaVerse/Gerado").exists())
        (copy / self.city.relative_to(self.project)).write_bytes(b"android")
        self.assertEqual(self.city.read_bytes(), b"original")
        with self.assertRaises(FileExistsError):
            self.prepare()
        with self.assertRaises(ValueError):
            pipeline.prepare(self.project, "leve")

    def test_entrada_instavel(self):
        original = pipeline.shutil.copyfile

        def change(src, dst):
            original(src, dst)
            self.city.write_bytes(b"nova revisao")

        with patch.object(pipeline.shutil, "copyfile", change), self.assertRaises(ValueError):
            self.prepare()
        self.assertFalse((self.work / "PVAndroid/android.json").exists())

    def test_auditoria(self):
        self.prepare()
        package = self.work / "pacote"
        (package / "aa").mkdir(parents=True)
        for file in ("aa/catalog.bin", "aa/a.bundle", "inventario.jsonl",
                     "interacoes.json", "layout.json", "ConteudoAndroid.cs"):
            (package / file).write_bytes(b"exemplo")
        with zipfile.ZipFile(package / "PipaVerse.apk", "w") as apk:
            for key in ("aa/catalog.bin", "aa/a.bundle"):
                apk.write(package / key, "assets/" + key)
        pipeline.shutil.copyfile(self.work / "entradas.json", package / "entradas.json")
        pipeline.shutil.copyfile(self.work / "PVAndroid/android.json", package / "android.json")
        manifest = dict(schema=1, plataforma="Android", config=json.loads((package / "android.json").read_bytes()),
                        cenas=[dict(endereco=k) for k in ("ReeloCity", "Abertura", "Quarto", "Perto_1_0",
                                                          "Medio_0_0", "Longe_0_0")],
                        saidas=[dict(arquivo=p.relative_to(package).as_posix(), sha256=pipeline.digest(p))
                                for p in package.rglob("*") if p.is_file()])
        path = package / "manifesto.json"
        pipeline.save(path, manifest)
        self.assertEqual(pipeline.verify(package), pipeline.digest(path))
        manifest["config"]["revisao"] = "b"*40
        path.write_text(json.dumps(manifest))
        with self.assertRaises(ValueError):
            pipeline.verify(package)
        manifest["config"]["revisao"] = "a"*40
        manifest["cenas"].append(dict(endereco="ReeloCity"))
        path.write_text(json.dumps(manifest))
        with self.assertRaises(ValueError):
            pipeline.verify(package)
        manifest["cenas"].pop()
        path.write_text(json.dumps(manifest))
        (package / "aa/a.bundle").write_bytes(b"trocado")
        with self.assertRaises(ValueError):
            pipeline.verify(package)
        for item in manifest["saidas"]:
            if item["arquivo"] == "aa/a.bundle":
                item["sha256"] = pipeline.digest(package / "aa/a.bundle")
        path.write_text(json.dumps(manifest))
        with self.assertRaisesRegex(ValueError, "APK"):
            pipeline.verify(package)


if __name__ == "__main__":
    unittest.main()
