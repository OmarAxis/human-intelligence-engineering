"""Package the last four stops of the youngest School Fair route."""
import argparse
import json
from pathlib import Path
from ticket_course import write_narrated_pack

CHAPTERS = json.loads(Path(__file__).with_suffix(".json").read_text(encoding="utf-8"))


def station_keys(language):
    return [f"fair-stop-{c['slug']}-{language}/1/{c['slug']}" for c in CHAPTERS]


def material(chapter, language):
    captions = {}
    rounds = []
    for index, item in enumerate(chapter["rounds"], 1):
        prefix = f"{chapter['slug']}-{index}"
        cards = []
        for side, card in enumerate(item["cards"]):
            stage = f"{prefix}-try{side}"
            captions[stage] = card["result"][language]
            cards.append(dict(label=card["action"][language], art=card["art"],
                              count=card["n"], clip=stage))
        for stage in ("prompt", "retry", "done"):
            captions[f"{prefix}-{stage}"] = item[stage][language]
        first, second = (choice[language] for choice in item["choices"])
        options = first + " or " + second[0].lower() + second[1:] + "?" if language == "en" else first + " أَمْ " + second + "؟"
        captions[f"{prefix}-question"] = item["question"][language] + " " + options
        rounds.append(dict(prefix=prefix, cards=cards, question=item["question"][language],
                           choices=[choice[language] for choice in item["choices"]],
                           answer=item["answer"]))
    return captions, dict(rounds=rounds)


def build(content, audio_dir=None):
    for chapter in CHAPTERS:
        for language in ("en", "ar"):
            slug = chapter["slug"]
            title = chapter["title"][language]
            captions, plan = material(chapter, language)
            lesson = dict(id=slug, level="5 to 8", title=title, activities=[
                dict(id="explore", type="station", text=title, source="station-plan")])
            write_narrated_pack(content, audio_dir, language, captions, f"fair-stop-{slug}-{language}",
                                "School Fair" if language == "en" else "معرض المدرسة",
                                chapter["domain"], 5, lesson, {"station-plan": json.dumps(plan, ensure_ascii=False)})


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--audio-dir", type=Path)
    build(Path(__file__).resolve().parents[1] / "Content", parser.parse_args().audio_dir)
