"""Render original project scripts to WAV files for public distribution.

Run with Python 3 and eSpeak NG on PATH. This maintainer operation rewrites
the shipped WAV assets and their pack checksums. It never plays audio.
"""
import hashlib
import io
import json
from pathlib import Path
import subprocess
import tempfile
import wave
from zipfile import ZIP_DEFLATED, ZipFile, ZipInfo

ROOT = Path(__file__).resolve().parents[1]
CONTENT = ROOT / "Content"


def render(text, language, scratch):
    destination = scratch / "voice.wav"
    voice = {"en": "en-us", "ar": "sem/ar"}[language]
    subprocess.run(
        ["espeak-ng", "-v", voice, "-b", "1", "-s", "145", "-w", str(destination), "--stdin"],
        input=text.encode("utf-8"), check=True,
    )
    with wave.open(str(destination), "rb") as sound:
        assert sound.getnchannels() == 1 and sound.getsampwidth() == 2
        params = sound.getparams()
        assert params.nframes > 1000
        frames = sound.readframes(params.nframes)
    buffer = io.BytesIO()
    with wave.open(buffer, "wb") as canonical:
        canonical.setparams(params)
        canonical.writeframes(frames)
    return buffer.getvalue()


def render_pack(path, scratch):
    with ZipFile(path) as pack:
        files = {name: pack.read(name) for name in pack.namelist()}
    names = [name for name in files if name.endswith(".wav")]
    if not names:
        return 0
    manifest = json.loads(files["manifest.json"])
    captions = json.loads(files["sources.json"])
    for name in names:
        files[name] = render(captions[Path(name).stem], manifest["language"], scratch)
        manifest["hashes"][name] = hashlib.sha256(files[name]).hexdigest()
    files["manifest.json"] = json.dumps(manifest, ensure_ascii=False).encode()
    pending = path.with_suffix(".pending")
    with ZipFile(pending, "w") as archive:
        for name, data in files.items():
            archive.writestr(ZipInfo(name), data, compress_type=ZIP_DEFLATED)
    pending.replace(path)
    return len(names)


if __name__ == "__main__":
    with tempfile.TemporaryDirectory() as directory:
        scratch = Path(directory)
        total = sum(render_pack(path, scratch) for path in sorted((CONTENT / "Packs").glob("*.hiepack")))
        scripts = json.loads((ROOT / "tools" / "starting-narration.json").read_text(encoding="utf-8-sig"))
        for language, clips in scripts.items():
            for name, text in clips.items():
                path = CONTENT / "StartAudio" / language / (name + ".wav")
                path.write_bytes(render(text, language, scratch))
                total += 1
    print(f"Rendered {total} narration clips.")
