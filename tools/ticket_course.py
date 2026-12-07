"""Package the two 5 to 8 ticket booths. Reuse checked-in recordings on ordinary rebuilds."""
import argparse
import hashlib
import json
from pathlib import Path
from zipfile import ZIP_DEFLATED, ZipFile, ZipInfo

SCRIPTS = {
    "en": {
        "intro": "Three friends wait at the star. Four wait at the moon. Each turn, the star lets one friend in. The moon lets two in. Which line will empty first? Pick the star or the moon.",
        "ready": "Let's try your guess! Press Move the visitors. Both gates open for one turn.",
        "one": "Two friends are waiting at each gate. Move the visitors again.",
        "two": "The moon line is empty! One friend is still at the star. Move the last visitor.",
        "why": "Everyone is inside. Why did the moon line empty first? Did it start shorter, or did two friends go in each turn?",
        "retry": "Count the friends at the start. Four at the moon. Three at the star. Think about how many went in each turn. Try again.",
        "done": "Yes! Two friends went in at the moon each turn. What if both gates let just one friend in? Tell someone your guess. You can play again or finish.",
    },
    "ar": {
        "intro": "عِنْدَ النَّجْمَةِ ثَلاثَةُ أَصْدِقاء. وَعِنْدَ الْقَمَرِ أَرْبَعَة. في كُلِّ دَوْرٍ يَدْخُلُ واحِدٌ عِنْدَ النَّجْمَةِ، وَاثْنانِ عِنْدَ الْقَمَر. أَيُّ الطّابورَيْنِ سَيَفْرَغُ أَوَّلًا؟ اِخْتَرِ النَّجْمَةَ أَوِ الْقَمَر.",
        "ready": "هَيّا نُجَرِّب! اِضْغَطْ عَلى زِرِّ تَحْريكِ الزُّوّار. تُفْتَحُ الْبَوّابَتانِ في الدَّوْرِ نَفْسِه.",
        "one": "يَنْتَظِرُ الآنَ صَديقانِ عِنْدَ كُلِّ بَوّابَة. حَرِّكِ الزُّوّارَ مَرَّةً أُخْرى.",
        "two": "فَرَغَ طابورُ الْقَمَر! بَقِيَ صَديقٌ واحِدٌ عِنْدَ النَّجْمَة. حَرِّكِ الزّائِرَ الْأَخير.",
        "why": "دَخَلَ الْجَميع. لِماذا فَرَغَ طابورُ الْقَمَرِ أَوَّلًا؟ هَلْ كانَ أَقْصَرَ في الْبِدايَةِ، أَمْ كانَ يَدْخُلُ اثْنانِ في كُلِّ دَوْر؟",
        "retry": "لِنَعُدَّ الْأَصْدِقاءَ في الْبِدايَة. أَرْبَعَةٌ عِنْدَ الْقَمَرِ، وَثَلاثَةٌ عِنْدَ النَّجْمَة. فَكِّرْ في عَدَدِ مَنْ دَخَلوا في كُلِّ دَوْر. حاوِلْ مَرَّةً أُخْرى.",
        "done": "صَحيح! كانَ يَدْخُلُ اثْنانِ عِنْدَ الْقَمَرِ في كُلِّ دَوْر. ماذا لَوْ دَخَلَ واحِدٌ فَقَطْ عِنْدَ كُلِّ بَوّابَة؟ أَخْبِرْ أَحَدًا بِتَوَقُّعِك. يُمْكِنُكَ أَنْ تَلْعَبَ مِنْ جَديدٍ أَوْ تُنْهِيَ الدَّرْس.",
    },
}


def build(content, audio_dir=None):
    for language, captions in SCRIPTS.items():
        en = language == "en"
        pack_id = "ticket-lines-" + language
        title = "Which line will empty first?" if en else "أيّ طابور سيفرغ أولًا؟"
        lesson = dict(id="at-the-gates", level="5 to 8", title=title, activities=[
            dict(id="move-visitors", type="tickets", text=title)])
        write_narrated_pack(content, audio_dir, language, captions, pack_id,
                            "Tickets to the fair" if en else "تذاكر المعرض", "Systems Sciences", 3, lesson)


def write_narrated_pack(content, audio_dir, language, captions, pack_id, pack_title, domain, minimum_reader, lesson, extra_sources=None):
    path = content / "Packs" / (pack_id + ".hiepack")
    sources = dict(captions, **(extra_sources or {}))
    files = {}
    if audio_dir:
        for stage in captions:
            files[f"assets/{stage}.wav"] = (audio_dir / language / (stage + ".wav")).read_bytes()
    else:
        with ZipFile(path) as existing:
            if json.loads(existing.read("sources.json")) != sources:
                raise ValueError("Record the revised script before rebuilding " + pack_id)
            for stage in captions:
                files[f"assets/{stage}.wav"] = existing.read(f"assets/{stage}.wav")
    files["sources.json"] = json.dumps(sources, ensure_ascii=False).encode()
    files["lessons.json"] = json.dumps([lesson], ensure_ascii=False).encode()
    manifest = dict(format=1, minimumReader=minimum_reader, edition=1, id=pack_id, domain=domain,
                    age="5 to 8", language=language, title=pack_title,
                    hashes={name: hashlib.sha256(data).hexdigest() for name, data in files.items()})
    files["manifest.json"] = json.dumps(manifest, ensure_ascii=False).encode()
    tmp = path.with_suffix(".pending")
    with ZipFile(tmp, "w") as output:
        for name, data in files.items():
            output.writestr(ZipInfo(name), data, compress_type=ZIP_DEFLATED)
    tmp.replace(path)


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--audio-dir", type=Path)
    build(Path(__file__).resolve().parents[1] / "Content", parser.parse_args().audio_dir)

