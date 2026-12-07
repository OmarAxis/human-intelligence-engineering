"""Build both language editions of the Evidence Lab from the same activity structure."""
from pathlib import Path
import hashlib
import json
from zipfile import ZipFile, ZipInfo, ZIP_DEFLATED

COURSE = {
    "en": ("Evidence Lab: the shadow studio", [
        ("Which change makes a shadow taller?",
         "Plan a fair test, then use two measurements to explain what changed.",
         "A small lamp shines past a card onto a screen. Maya moves the card closer to the lamp and also swaps it for a taller card. The shadow grows. Can she tell which change did it?",
         "Which comparison would let Maya test the card's height?",
         ["Change the height and move the screen.", "Swap the card for a taller one in the same spot.", "Move the lamp and keep the same card."], 1,
         "Keeping the lamp, screen and card position still helps you see what changing the card's height does.",
         "Ask your own question about card height or distance. Choose a comparison and predict what you will see.",
         "A friend says a toy car rolled farther because its ramp was higher. They also used a different car. How could they test their idea?",
         "I would use the same car and floor, release it without pushing, and compare two ramp heights. I would measure from the ramp's end."),
        ("Can two changes hide an effect?",
         "Use a ratio to predict a shadow, then decide which causal claim the measurements support.",
         "In this point-light model the lamp and screen are 60 cm apart. Similar triangles give the shadow height as card height multiplied by 60 and divided by the distance from lamp to card. A 3 cm card at 15 cm casts a 12 cm shadow. All distances are measured along the same straight line.",
         "If you double both card height and distance from the lamp, what will the model show?",
         ["Twice the shadow height.", "Half the shadow height.", "The same shadow height."], 2,
         "Multiplying the numerator and denominator by two keeps their ratio constant. An unchanged shadow can hide two effects.",
         "Design a comparison. Predict the two heights or their ratio. After observing them, say which change you can isolate and propose one more trial.",
         "Two study groups have the same mean quiz score. One had more practice time and a harder quiz. Design one follow-up comparison and name one limitation.",
         "Give both groups the same quiz and randomly assign practice time. Compare the means and their spread. A small group could still give a noisy estimate.")
    ]),
    "ar": ("مختبر الأدلة: استوديو الظلال", [
        ("ما الذي يجعل الظل أطول؟",
         "خطّط لاختبار عادل، ثم استخدم قياسين لتشرح ما تغيّر.",
         "يضيء مصباح صغير بطاقةً فيظهر ظلها على شاشة. قرّبت مريم البطاقة من المصباح واستبدلت بها بطاقة أطول في الوقت نفسه. كبر الظل. هل تستطيع مريم أن تعرف أيّ التغييرين سبّب ذلك؟",
         "أيّ مقارنة تساعد مريم على اختبار أثر طول البطاقة؟",
         ["تغيّر طول البطاقة وتحرّك الشاشة.", "تضع بطاقة أطول في الموضع نفسه.", "تحرّك المصباح وتستخدم البطاقة نفسها."], 1,
         "عندما تثبّت مريم المصباح والشاشة وموضع البطاقة، يمكنها أن ترى أثر تغيير طول البطاقة وحده.",
         "اكتب سؤالك عن طول البطاقة أو بُعدها عن المصباح. اختر مقارنة وتوقّع ما ستراه.",
         "قال صديق إن سيارة لعبته قطعت مسافة أطول لأنه رفع المنحدر. لكنه استخدم سيارة أخرى أيضًا. كيف يمكنه اختبار فكرته؟",
         "أستخدم السيارة نفسها وعلى الأرضية نفسها. أُطلقها من دون دفع وأقارن بين ارتفاعين للمنحدر. أقيس المسافة من نهاية المنحدر."),
        ("هل يمكن لتغييرين أن يُخفي أحدهما أثر الآخر؟",
         "استخدم النسب لتتوقّع طول الظل، ثم حدّد أيّ تفسير سببي تدعمه القياسات.",
         "في نموذج المصدر الضوئي النقطي هذا، تبعد الشاشة ٦٠ سم عن المصباح. من تشابه المثلثات نحسب طول الظل بضرب طول البطاقة في ٦٠ ثم قسمة الناتج على بُعد البطاقة عن المصباح. بطاقة طولها ٣ سم وتبعد ١٥ سم تُلقي ظلًا طوله ١٢ سم. تُقاس المسافات بين المصباح والبطاقة والشاشة على خط مستقيم واحد.",
         "ماذا يحدث لطول الظل في النموذج إذا ضاعفت طول البطاقة وبُعدها عن المصباح معًا؟",
         ["يتضاعف طول الظل.", "يصبح طول الظل نصف ما كان عليه.", "يبقى طول الظل كما هو."], 2,
         "عند مضاعفة البسط والمقام تبقى النسبة ثابتة. قد يخفي ثبات طول الظل أثر تغييرين.",
         "صمّم مقارنة وتوقّع طول كل ظل أو النسبة بين الطولين. بعد القياس، حدّد الأثر الذي يمكنك عزله واقترح تجربة إضافية.",
         "حصلت مجموعتان على متوسط الدرجات نفسه. تدرّبت إحداهما مدة أطول وأدّت اختبارًا أصعب. اقترح مقارنة لاحقة واذكر أحد حدودها.",
         "أستخدم الاختبار نفسه وأوزّع أوقات التدريب عشوائيًا على المشاركين. أقارن بين متوسطات الدرجات وتشتّتها. قد تتأثر النتيجة بالمصادفة إذا كان عدد المشاركين صغيرًا.")
    ])
}


def build(content):
    for language, (title, rows) in COURSE.items():
        lessons = []
        for (age, lesson_id), row in zip([("9 to 12", "explore"), ("13 to 15", "investigate")], rows):
            name, goal, read, question, options, answer, feedback, lab, transfer, sample = row
            lessons.append(dict(id=lesson_id, level=age, title=name, objective=goal, activities=[
                dict(id="story", type="read", text=read),
                dict(id="comparison", type="choice", text=question, choices=options, answer=answer, feedback=feedback),
                dict(id="trial", type="shadow", text=lab),
                dict(id="transfer", type="reflect", text=transfer, feedback=sample)]))
        data = json.dumps(lessons, ensure_ascii=False, indent=2).encode()
        pack_id = "shadow-lab-" + language
        manifest = dict(format=1, minimumReader=2, edition=1, id=pack_id, domain="Thinking Sciences",
                        language=language, age="All learners", title=title,
                        hashes={"lessons.json": hashlib.sha256(data).hexdigest()})
        with ZipFile(content / "Packs" / (pack_id + ".hiepack"), "w") as archive:
            for key, value in [("manifest.json", json.dumps(manifest, ensure_ascii=False).encode()), ("lessons.json", data)]:
                archive.writestr(ZipInfo(key), value, compress_type=ZIP_DEFLATED)


if __name__ == "__main__":
    build(Path(__file__).resolve().parents[1] / "Content")

