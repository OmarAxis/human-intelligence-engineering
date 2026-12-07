"""Narration and curriculum for the School Fair art tent."""
import argparse
from pathlib import Path
from fair_stations import station_keys
from ticket_course import write_narrated_pack

SCRIPTS = {
    "en": {
        "paint-start": "Welcome to the art tent! Two painters sit at the sun table. Four sit at the moon table. Give each painter one brush. Then press Check.",
        "paint-tray": "Look in the tray. There are still brushes to give out. Find a painter with an empty hand.",
        "paint-extra": "Look for a brush beside an empty seat. Put it back in the tray. Give it to a painter who needs one.",
        "paint-switch": "Everyone has a brush! Now one painter moves from the moon table to the sun table. The brushes stay where they are. Can you fix the tables?",
        "paint-again": "Look at the two tables. Give each painter one brush, then press Check.",
        "paint-done": "Everyone can paint again! You moved a brush to the table where it was needed. What else could you share this way?",
    },
    "ar": {
        "paint-start": "أَهْلًا بِكَ في خَيْمَةِ الرَّسْم! عِنْدَ طاوِلَةِ الشَّمْسِ رَسّامانِ، وَعِنْدَ طاوِلَةِ الْقَمَرِ أَرْبَعَةُ رَسّامين. أَعْطِ كُلَّ رَسّامٍ فُرْشاةً واحِدَةً، ثُمَّ اضْغَطْ عَلى زِرِّ تَحَقَّقْ.",
        "paint-tray": "اُنْظُرْ إِلى الصِّينِيَّة. ما زالَتْ فيها فُرَش. اِبْحَثْ عَنْ رَسّامٍ يَدُهُ فارِغَة.",
        "paint-extra": "اِبْحَثْ عَنْ فُرْشاةٍ بِجانِبِ مَقْعَدٍ فارِغ. أَعِدْها إِلى الصِّينِيَّة، ثُمَّ أَعْطِها لِرَسّامٍ يَحْتاجُ إِلَيْها.",
        "paint-switch": "صارَ لِكُلِّ رَسّامٍ فُرْشاة! الآنَ يَنْتَقِلُ رَسّامٌ مِنْ طاوِلَةِ الْقَمَرِ إِلى طاوِلَةِ الشَّمْس. بَقِيَتِ الْفُرَشُ في مَكانِها. هَلْ يُمْكِنُكَ تَوْزيعُها مِنْ جَديد؟",
        "paint-again": "اُنْظُرْ إِلى الطّاوِلَتَيْن. أَعْطِ كُلَّ رَسّامٍ فُرْشاةً واحِدَةً، ثُمَّ اضْغَطْ عَلى زِرِّ تَحَقَّقْ.",
        "paint-done": "الآنَ يَسْتَطيعُ الْجَميعُ الرَّسْمَ مِنْ جَديد! نَقَلْتَ فُرْشاةً إِلى الطّاوِلَةِ الَّتي احْتاجَتْ إِلَيْها. ماذا يُمْكِنُكَ أَنْ تُوَزِّعَ بِهذِهِ الطَّريقَةِ أَيْضًا؟",
    },
}


def young_routes():
    return [
        dict(label="Ages 5 to 8" if lang == "en" else "من ٥ إلى ٨ سنوات",
             title="A day at the school fair" if lang == "en" else "يوم في معرض المدرسة",
             summary="Explore six fair booths. Try each idea, look for clues, and design a sign for opening day."
             if lang == "en" else "اكتشف ستّ محطّات في المعرض. جرّب الأفكار وابحث عن الأدلّة وصمّم لافتة ليوم الافتتاح.",
             keys=[f"ticket-lines-{lang}/1/at-the-gates", f"paint-tent-{lang}/1/share-brushes"] + station_keys(lang))
        for lang in SCRIPTS
    ]


def build(content, audio_dir=None):
    for language, captions in SCRIPTS.items():
        english = language == "en"
        title = "A brush for every painter" if english else "فرشاة لكلّ رسّام"
        lesson = dict(id="share-brushes", level="5 to 8", title=title,
                      activities=[dict(id="at-the-tables", type="brushes", text=title)])
        write_narrated_pack(content, audio_dir, language, captions, "paint-tent-" + language,
                            "School Fair art tent" if english else "خيمة الرسم في معرض المدرسة",
                            "Decision Sciences", 4, lesson)


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--audio-dir", type=Path)
    build(Path(__file__).resolve().parents[1] / "Content", parser.parse_args().audio_dir)
