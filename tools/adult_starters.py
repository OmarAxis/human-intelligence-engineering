"""Build the bilingual applied decision cases used by the starting test."""
from pathlib import Path
from fair_course import write_pack

# Title, setting, worked comparison, question, answers, key, explanation, transfer, model.
CASES = {
    "evidence": {
        "en": ["Did training shorten response time?",
               "Twelve volunteers took a new course. Their requests took 18 minutes on average. Other staff averaged 24. The volunteers already handled more routine requests.",
               "The six-minute gap combines training, case mix and possibly prior experience. For the next trial, invite eligible staff and randomly assign volunteers to train this week or next. Compare the groups during the same week on comparable requests.",
               "What does random assignment among volunteers help you estimate?", ["The training effect for similar volunteers", "The training effect for everyone who might decline to participate"], 0,
               "Random assignment helps balance pre-existing differences between the trial groups. The result still describes the population that volunteered.",
               "Name one measurement you would collect before training and one reason the result might differ in another team.",
               "Record typical handling time by request type before training. A team with more complex cases may see a different effect."],
        "ar": ["هل قلّل التدريب زمن الاستجابة؟",
               "تطوّع اثنا عشر موظفًا لحضور دورة جديدة. بلغ متوسط إنجاز الطلب لديهم ١٨ دقيقة مقابل ٢٤ لدى زملائهم. وكان المتطوّعون يتولّون أصلًا عددًا أكبر من الطلبات الروتينية.",
               "قد يعكس فرق الدقائق الستّ أثر التدريب ونوع الطلبات والخبرة السابقة. في التجربة التالية وزّع المتطوّعين المؤهّلين عشوائيًّا بين تدريب هذا الأسبوع وتدريب الأسبوع التالي. قارن أداءهما في الأسبوع نفسه على طلبات متشابهة.",
               "ما الذي يساعد التوزيع العشوائي بين المتطوّعين على تقديره؟", ["أثر التدريب لدى متطوّعين مشابهين", "أثر التدريب لدى كلّ من قد يرفض المشاركة"], 0,
               "يساعد التوزيع العشوائي على موازنة الفروق السابقة بين مجموعتي التجربة. وتظلّ النتيجة مرتبطة بمن تطوّعوا.",
               "اذكر قياسًا تجمعه قبل التدريب وسببًا قد يجعل النتيجة مختلفة في فريق آخر.",
               "أسجّل زمن الإنجاز المعتاد بحسب نوع الطلب. وقد تختلف النتيجة لدى فريق يتولّى حالات أعقد."]},
    "systems": {
        "en": ["Where are the open cases going?",
               "A service desk starts with 30 open cases. Each hour 18 arrive and 15 close. Managers can shift one person to help for a limited period.",
               "After four hours, the team has received 72 and closed 60. The open count is 30 + 72 − 60 = 42. If the extra person raises closures to 20 per hour, the backlog then shrinks by two per hour while arrivals stay at 18.",
               "At the higher closure rate, how long will it take to return from 42 open cases to 30?", ["Two hours", "Six hours"], 1,
               "The team needs to clear 12 extra cases. Net clearance is two per hour, so the return takes six hours.",
               "What two rates would you monitor before moving the extra person back?",
               "Check how quickly cases arrive and close by hour. The backlog will grow again if arrivals exceed the remaining team's closure rate."],
        "ar": ["كيف يتغيّر عدد الحالات المفتوحة؟",
               "يبدأ مكتب خدمة بثلاثين حالة مفتوحة. تصل كلّ ساعة ١٨ حالة وتُغلق ١٥. يستطيع المدير نقل موظّف واحد للمساعدة مدّة محدودة.",
               "خلال أربع ساعات وصلت ٧٢ حالة وأُغلقت ٦٠، فأصبح المجموع ٤٢ حالة مفتوحة. إذا رفع الموظف الإضافي الإغلاق إلى ٢٠ حالة في الساعة وبقي الوصول ١٨، يتناقص التراكم بحالتين في الساعة.",
               "بمعدّل الإغلاق الأعلى، كم يستغرق الرجوع من ٤٢ حالة مفتوحة إلى ٣٠؟", ["ساعتين", "ستّ ساعات"], 1,
               "يجب إغلاق ١٢ حالة إضافية. وصافي الإغلاق حالتان في الساعة، لذلك يستغرق الرجوع ستّ ساعات.",
               "أيّ معدّلين تتابع قبل إعادة الموظف إلى موقعه السابق؟",
               "أتابع وصول الحالات وإغلاقها بالساعة. إذا تجاوز الوصول قدرة الفريق المتبقّي على الإغلاق، سيعود التراكم إلى الارتفاع."]},
    "decision": {
        "en": ["Does the pilot earn a wider rollout?",
               "A library is trying a new booking desk. Before the trial it required a gain of at least five percentage points in completed bookings and a median wait below ten minutes.",
               "Bookings rose from 60% to 68%. The gain of eight percentage points meets the first condition. The median wait rose to twelve minutes, which misses the second condition.",
               "A revised pilot reaches 66% completion with a nine-minute median wait. Using the same 60% baseline, what does the rule say?", ["Both conditions are met", "The completion gain is too small"], 0,
               "The gain is six percentage points and the median wait is under ten minutes. Both conditions are met for this pilot.",
               "What would you monitor during the first week of expansion?",
               "Track completion and wait together. Agree who will narrow or pause expansion if either crosses its limit."],
        "ar": ["هل تستحق التجربة التوسّع؟",
               "تجرّب مكتبة مكتب حجز جديدًا. قبل التجربة اشترطت ارتفاع نسبة الحجوزات المكتملة خمس نقاط مئوية على الأقلّ، وبقاء وسيط الانتظار دون عشر دقائق.",
               "ارتفع الإتمام من ٦٠٪ إلى ٦٨٪، فتحقّق شرط الزيادة بثماني نقاط مئوية. وبلغ وسيط الانتظار اثنتي عشرة دقيقة، فتجاوز الحدّ.",
               "حقّقت تجربة معدّلة إتمامًا بنسبة ٦٦٪ ووسيط انتظار تسع دقائق. ماذا تقول القاعدة إذا ظلّ خطّ الأساس ٦٠٪؟", ["تحقّق الشرطان", "الزيادة في الإتمام أصغر من المطلوب"], 0,
               "الزيادة ستّ نقاط مئوية ووسيط الانتظار أقلّ من عشر دقائق. تحقّق الشرطان في هذه التجربة.",
               "ماذا تراقب خلال الأسبوع الأوّل من التوسّع؟",
               "أتابع الإتمام والانتظار معًا، وأتّفق مسبقًا على من يحدّ من التوسّع أو يوقفه إذا تجاوز أحد القياسين الحدّ."]},
    "innovation": {
        "en": ["Design a pilot with one spare afternoon",
               "A repair team can test one change for one afternoon. It suspects a shorter intake form will increase completed requests while protecting the detail technicians need.",
               "During comparable time slots, randomly offer the current or shorter form. Count completed requests out of all attempts. Also count submissions returned for missing details.",
               "Which rule is most useful before the pilot starts?", ["Keep the version that gets more praise", "Try the shorter form again if completion improves and returns for missing detail stay within a stated limit"], 1,
               "A rule that measures both the intended benefit and its cost makes the result actionable. Set the numerical limit and minimum number of attempts before the test.",
               "Set a threshold for returning submissions and say what you would do if there were too few attempts to decide.",
               "For example, allow at most two returned submissions per 20 completed forms. Repeat the pilot in another comparable slot if there are too few attempts."],
        "ar": ["صمّم تجربة في فترة عمل واحدة",
               "يستطيع فريق صيانة اختبار تغيير واحد خلال فترة عمل واحدة. يتوقّع أن يزيد نموذج استقبال أقصر إتمام الطلبات مع الحفاظ على التفاصيل التي يحتاجها الفنّيّون.",
               "خلال فترات متقاربة وزّع النموذج الحالي أو الأقصر عشوائيًّا. احسب نسبة الطلبات المكتملة من المحاولات كلّها، واحسب أيضًا ما أُعيد لنقص التفاصيل.",
               "أيّ قاعدة تفيد أكثر قبل بدء التجربة؟", ["نحتفظ بالنموذج الذي ينال مديحًا أكبر", "نجرّب النموذج الأقصر مجدّدًا إذا تحسّن الإتمام وبقيت الإعادات بسبب نقص التفاصيل ضمن حدّ محدّد"], 1,
               "قياس الفائدة المقصودة وتكلفتها معًا يجعل النتيجة قابلة للاستخدام. حدّد الحدّ العددي وأقلّ عدد من المحاولات قبل الاختبار.",
               "حدّد سقفًا للطلبات المعادة وما ستفعله إذا لم تكفِ المحاولات لاتخاذ قرار.",
               "مثلًا أسمح بإعادة طلبين على الأكثر لكلّ عشرين نموذجًا مكتملًا، وأكرّر التجربة في فترة مشابهة إذا لم تكفِ المحاولات."]},
}


def build(content):
    for lang, title in [("en", "Decisions at work"), ("ar", "قرارات في العمل")]:
        lessons = []
        for key, translations in CASES.items():
            name, setting, example, question, choices, answer, feedback, transfer, model = translations[lang]
            lessons.append(dict(id=key, title=name, level="University and adult", activities=[
                dict(id="case", type="read", text=setting),
                dict(id="comparison", type="example", text=example),
                dict(id="choose", type="choice", text=question, choices=choices, answer=answer, feedback=feedback),
                dict(id="apply", type="reflect", text=transfer, feedback=model)]))
        write_pack(content / "Packs", "adult-starters-" + lang, "Decision Sciences", title, lang,
                   "University and adult", lessons, {})


if __name__ == "__main__":
    build(Path(__file__).resolve().parents[1] / "Content")
