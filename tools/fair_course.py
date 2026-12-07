"""Build the bilingual School Fair Challenge for three age groups."""
import hashlib
import io
import json
from pathlib import Path
from zipfile import ZIP_DEFLATED, ZipFile, ZipInfo
from PIL import Image, ImageDraw, ImageFont
from paint_course import young_routes
from fair_arabic import chapters as arabic_chapters
from fair_teen import chapters as teen_chapters
from fair_senior_arabic import chapters as senior_chapters, final_decision as senior_decision


def reading(text):
    return {"type": "read", "text": text}


def example(text):
    return {"type": "example", "text": text}


def question(text, choices, correct, hint, feedback):
    assert len(set(choices)) == len(choices) and correct in choices
    return dict(type="choice", text=text, choices=choices, answer=choices.index(correct),
                hint=hint, feedback=feedback)


def reflection(text, sample):
    return dict(type="reflect", text=text, feedback=sample)


def lesson(title, objective, *activities):
    assert activities[-1]["type"] == "reflect"
    return dict(title=title, objective=objective,
                activities=[dict(a, id=f"a-{i}") for i, a in enumerate(activities, 1)])


# Each pair explores the same problem with a different independent task.
chapters = [
("evidence", "Thinking Sciences", "What evidence would change your mind?",
 lesson("Give an idea a fair test", "Choose a comparison that separates two possible causes.",
    reading("At the school fair, Lina shows two seedlings. The taller one grew beside a window and got an extra spoonful of water each day. Lina thinks the light made it taller. Sami thinks it was the water. Can one pair of plants settle their argument?"),
    question("What can you say from these two plants?", ["Extra light caused the difference.", "Either change could have mattered.", "Extra water caused the difference."], "Either change could have mattered.", "Count how many things changed together.", "Both explanations fit the observation. The taller plant had both extra light and extra water. A new comparison could separate them."),
    example("Lina starts several similar seedlings in matching pots. She gives all of them the same amount of water. Some get more light. She measures each plant at the start and again a week later. Now she can compare how much each grew."),
    question("The two groups grow about the same amount. What should Lina do?", ["Report the result and reconsider her light explanation.", "Only show the tallest plant.", "Say water must be the cause."], "Report the result and reconsider her light explanation.", "Which claim did this comparison actually test?", "Similar growth gives Lina a reason to lower her confidence in this explanation under these conditions. The test did not compare different amounts of water."),
    reflection("At the games table, a bigger sign and a new helper arrive together. More visitors stop. Draw or describe one fair test of the sign.", "Keep the helper and game the same. Try each sign during comparable periods and count how many passing visitors stop. Write down one result that would make you change your guess.")),
 lesson("Separate the effect from the crowd", "Use comparison groups to challenge a causal claim and propose a stronger test.",
    reading("The fair team says a new sign draws more visitors. With the old sign, 30 of 100 passersby stopped. With the new sign, 50 of 100 stopped. A class on a guided tour visited much more often during the new-sign period. Could the crowd explain the difference?"),
    question("Which record would help distinguish the sign effect from a change in the crowd?", ["The price of each sign.", "A longer description of the new sign.", "Stops and passersby by sign and visitor group."], "Stops and passersby by sign and visitor group.", "Ask what might differ between the groups before anyone sees the sign.", "Rates within comparable groups can expose a change in the mix of visitors. Total stops alone cannot separate the two explanations."),
    example("Old sign: 12 of 20 tour visitors and 18 of 80 walk-ins stopped. New sign: 42 of 70 tour visitors and 8 of 30 walk-ins stopped. Tour visitors stopped at 60% under either sign. Walk-ins went from 22.5% to about 26.7%."),
    question("If the new sign had reached 20 tour visitors and 80 walk-ins at its observed group rates, approximately how many stops would you expect?", ["33", "50", "60"], "33", "Multiply each new-sign rate by its group size in the old crowd.", "20 × 0.60 + 80 × (8/30) is about 33.3 stops. The comparable-mix gap from 30 is much smaller than the original gap of 20. Other changes over time could still matter."),
    reflection("Write a test plan for two announcements at the next fair. Include the unit of assignment, the outcome and a result that would weaken your claim.", "Randomly assign announcements to comparable time slots, record visitor mix and count stops per passerby. Repeat across busy and quiet periods. A similar stop rate across conditions would weaken a claim of a large effect."))),
("systems", "Systems Sciences", "Where does a queue come from?",
 lesson("Count the people who are waiting", "Predict a queue by tracking who enters and who leaves.",
    reading("Four people are waiting for a fair ticket. During the next minute, five more join and three receive tickets. The ticket seller has worked the whole minute. Is the line shorter?"),
    question("How many people are waiting now?", ["2", "6", "9"], "6", "Start with four, add the arrivals, then take away those served.", "4 + 5 − 3 = 6. A busy seller can still have a growing queue."),
    example("If five keep arriving and three keep leaving each minute, the line grows by two. Starting with four, the counts after one, two and three minutes are six, eight and ten."),
    question("The line now has ten people. For the next two minutes, two join and four are served each minute. How many remain?", ["4", "6", "10"], "6", "Find the change in a single minute first.", "Two more leave than join each minute. Over two minutes the queue falls by four, from ten to six."),
    reflection("A box holds borrowed pencils. Name the two flows you would count to predict how many pencils will be in the box tomorrow.", "Start with the pencils in the box. Add returns and subtract new loans. If some pencils are lost or replaced, record those changes too.")),
 lesson("Trace a bottleneck across two desks", "Locate a bottleneck and predict where waiting moves after an intervention.",
    reading("Visitors check in, then pick up a badge. For five minutes, eight visitors arrive each minute. Check-in can serve six per minute and badges can serve four. Start with both queues empty. In this model each desk can use arrivals from the current minute."),
    question("After five minutes, how many people are waiting at each desk?", ["10 at check-in and 10 at badges", "20 at check-in and none at badges", "None at check-in and 20 at badges"], "10 at check-in and 10 at badges", "Check-in receives eight and passes six onward each minute.", "Check-in builds by two per minute. The badge desk receives six and serves four, so it also builds by two. Twenty people have completed both desks."),
    example("Consider a fresh five-minute run with badge capacity raised to six. Both desks now complete six per minute. Ten people still wait at check-in, and the badge queue ends empty. Throughput rises from 20 to 30."),
    question("Instead, raise only check-in capacity to eight while badges stay at four. What changes in a fresh run?", ["Forty visitors get badges.", "Twenty visitors get badges and twenty wait at the badge desk.", "Both queues shrink to zero."], "Twenty visitors get badges and twenty wait at the badge desk.", "Trace completed badges as well as the visible line at check-in.", "The front desk looks faster, yet the system still completes four badges per minute. All twenty waiting visitors are now at the second desk."),
    reflection("A kitchen adds a faster order-taking screen. What measurements would tell you whether it helped diners rather than moved their wait?", "Record arrival, order and pickup times, plus completed meals per interval and both queue lengths. Compare similar demand periods and check whether end-to-end time fell."))),
("decision", "Decision Sciences", "Which decision survives a change in weather?",
 lesson("Choose a stall before it rains", "Explain how a decision depends on the outcome you care about.",
    reading("You must choose a stall before the fair opens. Imagine four equally likely weather cards: three dry and one wet. The courtyard serves 12 visitors on a dry card and 4 on a wet one. The covered stall serves 9 on every card."),
    question("Which stall can serve at least eight visitors on every card?", ["Courtyard", "Covered stall", "Both stalls"], "Covered stall", "Check the rainy card as well as the sunny ones.", "The covered stall serves nine regardless of the card. The courtyard drops to four on the wet card."),
    example("Over one of each card, the courtyard serves 12 + 12 + 12 + 4 = 40 visitors. The covered stall serves 36. A team trying to reach the most visitors on average might choose the courtyard."),
    question("Suppose the deck changes to one dry card and three wet cards. Which stall now serves more across all four cards?", ["Courtyard, with 40", "Covered, with 36", "They tie"], "Covered, with 36", "Rebuild the four outcomes for the courtyard.", "The courtyard now serves 12 + 4 + 4 + 4 = 24. The covered stall still serves 36."),
    reflection("Choose a picnic spot for a group with one important promise. Say what your promise is and which weather outcome could change your choice.", "If everyone must have a dry place to sit, I would choose the shelter. If we can move indoors easily and the aim is space to play, I might choose the field.")),
 lesson("Find the break-even forecast", "Derive a decision threshold and separate expected reach from a minimum service requirement.",
    reading("For planning, the outdoor stall reaches 120 visitors if dry and 40 if wet. The covered stall reaches 90 either way. Let p be the probability of wet weather. Start with the objective of maximizing expected visitors."),
    question("Which expression gives expected outdoor reach?", ["40 + 80p", "120 − 80p", "90 − 40p"], "120 − 80p", "Check the expression at p = 0 and p = 1.", "Weight each possible reach by its probability: 120(1 − p) + 40p = 120 − 80p."),
    example("At p = 0.25 the outdoor expectation is 100. Set 120 − 80p equal to 90 to find the switching point: p = 30/80 = 0.375. Above that probability the covered stall has higher expected reach."),
    question("At p = 0.25 a sponsor requires at least 70 visitors with at least 90% probability. Which plan qualifies?", ["Outdoor only", "Both plans", "Covered only"], "Covered only", "Calculate the probability of clearing 70, separately from the mean.", "Outdoor clears 70 only when dry, with probability 75%. Covered clears 70 with probability 100% under these assumptions."),
    reflection("A forecast gives a plausible wet-weather range of 30% to 45%. Write a recommendation for each objective and identify a useful next observation.", "Expected-reach preference changes inside this range, so a better weather estimate could alter that choice. For the sponsor constraint the covered stall qualifies throughout. Verify its capacity before promising the minimum."))),
("fundamental", "Fundamental Sciences", "Can a model predict a shadow?",
 lesson("Measure a moving shadow", "Make a prediction from a simple model and test it fairly.",
    reading("The fair has a shadow theatre. Put a lamp, a cardboard star and a screen in a straight line. Keep the lamp and the screen still. What happens to the shadow if the star moves closer to the lamp?"),
    question("Which trial changes just the star's position?", ["Move the lamp and the star together.", "Keep the star facing the same way and slide it toward the lamp.", "Swap in a bigger star."], "Keep the star facing the same way and slide it toward the lamp.", "What else could change the size of the shadow?", "Keeping the same star, angle, screen and lamp lets you investigate position."),
    example("In our practice measurements the star casts a 12 cm shadow when it is 30 cm from the lamp and a 6 cm shadow when it is 60 cm away. Rays spread as they travel. Close to the lamp, the star blocks a wider fan of rays."),
    question("Which prediction fits those observations for a star 40 cm from the lamp?", ["A shadow between 6 and 12 cm", "A shadow larger than 12 cm", "No shadow"], "A shadow between 6 and 12 cm", "Forty centimetres sits between the two tested positions.", "With the same arrangement, the shadow should shrink as the star moves away from the lamp. Measure it to test the prediction."),
    reflection("How would you help another group repeat your shadow test?", "Mark the lamp, screen and star positions. Measure from the same point each time, keep the star facing the screen and agree on where the shadow edge is.")),
 lesson("Test the limits of a point-source model", "Use similar triangles to predict a shadow and interpret a discrepancy.",
    reading("Approximate a lamp as one point. A flat 4 cm card is parallel to a screen 90 cm from the light. Let d be the distance from the light to the card. Similar triangles give shadow width W = 4 × 90 / d. Use centimetres throughout."),
    question("At d = 24 cm, what width does the model predict?", ["9 cm", "15 cm", "24 cm"], "15 cm", "The ratio of shadow width to card width is 90/24.", "4 × 90 / 24 = 15 cm. The model predicts an inverse relation between distance to the card and shadow width."),
    example("At d = 30 cm the prediction is 12 cm. A wide lamp produces a fuzzy edge: observers report an inner width of 11 cm and an outer width of 13 cm. The edge definition now matters as much as the ruler reading."),
    question("Which follow-up best tests whether source size explains the fuzzy edge?", ["Use a wider card and move the screen.", "Keep geometry fixed and compare a small opening in front of the lamp with a wider opening.", "Discard the outer measurement."], "Keep geometry fixed and compare a small opening in front of the lamp with a wider opening.", "Change the suspected cause while keeping distances and edge rules fixed.", "Compare the inner-to-outer width difference with each opening. A narrower transition for the smaller opening supports the source-size explanation."),
    reflection("Design a check at three card positions. State the prediction, what you will record and an observation that would make you revise the model.", "For d = 20, 30 and 45 cm predict widths of 18, 12 and 8 cm. Record inner and outer edges on repeat trials. Consistent departures beyond measurement variation would justify checking alignment and the point-source assumption."))),
("human", "Human Sciences", "Who gets heard at the fair?",
 lesson("Listen beyond the voting table", "Spot who might be missing from a group decision.",
    reading("The games team asks visitors beside the football stall to choose next year's activity. Eighteen pick football and two pick puzzles. Maya says almost everyone at the fair wants football. Whose voice might be missing?"),
    question("Which group was easiest for the team to hear?", ["People already near football", "Everyone who stayed home", "Everyone who visited the fair"], "People already near football", "Where was the question asked?", "Being beside football made those visitors easier to ask. People at the craft or puzzle stalls might answer differently."),
    example("Maya takes the same question to three places, including the entrance, at different times. She records how many people were asked and how many answered. She also gives people a way to suggest a missing option."),
    question("One visitor says the games area was too loud to enter. What does that tell the team?", ["Everyone dislikes loud games.", "That visitor faced a barrier worth investigating.", "The original twenty votes should be erased."], "That visitor faced a barrier worth investigating.", "Separate one person's experience from a claim about everyone.", "One account can reveal a problem the team missed. Ask other visitors about it and observe which spaces people can use comfortably."),
    reflection("Your class is choosing a reading corner. Say where you would ask for views and one way someone could answer quietly.", "Ask across the class, including people who rarely speak in a group. Offer anonymous paper slips with space for a reason or another idea.")),
 lesson("Audit a popular vote", "Estimate how sampling affects a group result and distinguish representation from fairness.",
    reading("A survey of 100 stall visitors finds 70 votes for a late closing time. Eighty respondents are stall hosts, of whom 64 support closing late. Twenty are visitors only, of whom 6 support it. At the fair as a whole, hosts make up one quarter of the people."),
    question("What are the two observed support rates?", ["64% for hosts and 6% for visitors", "80% for hosts and 30% for visitors", "70% in both groups"], "80% for hosts and 30% for visitors", "Divide supporters in each group by respondents from that group.", "64/80 = 80% and 6/20 = 30%. The survey contains a much larger share of hosts than the event does."),
    example("If those within-group rates applied to the whole fair, the weighted estimate would be 0.25 × 0.80 + 0.75 × 0.30 = 42.5%. That calculation assumes respondents within each group represent their peers."),
    question("Which concern survives that adjustment?", ["The original survey had exactly 100 responses.", "Percentages must always be whole numbers.", "People unable to stay late might be less likely to respond even within each group."], "People unable to stay late might be less likely to respond even within each group.", "Reweighting changes the group mix. What happens inside each group?", "Within-group nonresponse can still bias the estimate. A majority estimate also leaves open how to handle burdens on a smaller group."),
    reflection("Recommend a fairer closing-time decision. Distinguish one missing fact from one value judgment.", "Ask people who leave early about transport and care duties. Then decide how to weigh access against hosts' extra sales. The survey can inform that trade-off, but it cannot choose the values for the team."))),
("innovation", "Innovation and Futures", "What would you try before launch?",
 lesson("Build the smallest useful trial", "Design a reversible test and choose what success would look like.",
    reading("On fair day, people miss the refill table. Your team could paint a permanent sign or try a paper arrow. Before making either, decide what you want visitors to be able to do."),
    question("Which observation best tests whether people can find water?", ["How many colours are on the sign", "How many first-time visitors find the table without asking", "How long the team spent drawing"], "How many first-time visitors find the table without asking", "Imagine watching someone who has never been here.", "Finding the table unaided is the behaviour the sign is meant to help. Count how many first-time visitors try, too."),
    example("In one practice round, 3 of 8 visitors find the table without help. With a paper arrow, 6 of 8 do. That is promising. The second group might also have had a clearer view, so try another comparable round."),
    question("Visitors now reach the table but cannot tell which queue to join. What is the smallest useful next trial?", ["Buy a new refill table.", "Make fifty copies of the first arrow.", "Try one removable queue marker and watch where people hesitate."], "Try one removable queue marker and watch where people hesitate.", "Which problem is stopping the visitor now?", "The first sign addressed finding the table. A removable marker tests the newly observed queue problem."),
    reflection("Make your fair plan. Name a problem, draw or describe one small change, predict what you will see, and say what would make you change the design.", "I would try one arrow at the turn visitors miss. I would count unaided arrivals out of all first-time visitors and watch for a longer line. If people still turn back, I would move the arrow and try again.")),
 lesson("Decide whether a pilot should scale", "Combine an outcome, a capacity limit and a reversal condition into a release decision.",
    reading("A proposed refill sign costs little to copy. In two comparable practice periods, 12 of 30 first-time visitors find water unaided without it, and 21 of 30 do so with it. Peak queue length rises from 4 to 11. The team agreed to keep the peak at or below 8."),
    question("What is the increase in the observed unaided-arrival rate?", ["9 percentage points", "30 percentage points", "70 percentage points"], "30 percentage points", "Use 30 as the denominator for both groups.", "12/30 is 40% and 21/30 is 70%. The difference is 30 percentage points. The change in the count is nine visitors."),
    example("A higher arrival rate helps wayfinding and can expose a service bottleneck. The sign cleared the access objective in these trials, but the peak queue exceeded the agreed limit. Two short periods also leave the sign's causal effect uncertain."),
    question("Which next decision respects the evidence and the queue limit?", ["Roll out immediately because arrivals improved.", "Abandon signs forever.", "Test the sign with a queue intervention in comparable periods before scaling."], "Test the sign with a queue intervention in comparable periods before scaling.", "Keep both outcomes visible when choosing the next trial.", "Try matched or randomized periods and record peak queue alongside unaided arrivals. Where possible, vary the sign and the queue intervention separately to learn which caused each change."),
    reflection("Write a four-sentence decision memo for the fair team: objective, evidence, next action and reversal condition. Include one group whose experience you should check separately.", "Our objective is accessible water with a manageable wait. Unaided arrivals rose from 40% to 70%, but the queue peaked at 11. I would pilot a second service point during matched periods and check accessibility for visitors with limited mobility. I would pause expansion if the peak exceeds eight again or their access worsens."))),
]


def shadow_figure(arabic=False):
    """Similar triangles with the screen three times as far from the light as the card."""
    image = Image.new("RGB", (840, 310), "#f1f6f2")
    pen = ImageDraw.Draw(image)
    font = ImageFont.truetype("segoeui.ttf", 22)
    small = ImageFont.truetype("segoeui.ttf", 19)
    lamp, card, screen, mid = 75, 285, 705, 145
    pen.polygon([(lamp, mid), (screen, mid-99), (screen, mid+99)], fill="#d7e9e2")
    for direction in [-1, 1]:
        pen.line([(lamp, mid), (screen, mid + direction*99)], fill="#217269", width=3)
    pen.line([(card, mid-33), (card, mid+33)], fill="#173f41", width=12)
    pen.line([(screen, 24), (screen, 264)], fill="#8a9b93", width=4)
    pen.line([(screen, mid-99), (screen, mid+99)], fill="#173f41", width=8)
    pen.ellipse((lamp-7, mid-7, lamp+7, mid+7), fill="#a4511f")
    if arabic:
        # Dimensions in cm, described in the Arabic passage. Distance is measured from the lamp.
        pen.line([(lamp, 260), (screen, 260)], fill="#51807b", width=2)
        for x, distance in [(lamp, "٠"), (card, "٣٠"), (screen, "٩٠")]:
            pen.line([(x, 254), (x, 266)], fill="#51807b", width=2)
            pen.text((x, 272), distance, anchor="mt", font=small, fill="#173f41")
        pen.text((card, 69), "٤", anchor="mt", font=font, fill="#173f41")
        pen.text((screen+14, mid-12), "١٢", font=font, fill="#173f41")
    else:
        pen.text((25, 171), "Light", font=font, fill="#173f41")
        pen.text((232, 60), "4 cm card", font=font, fill="#173f41")
        pen.text((712, 109), "12 cm", font=small, fill="#173f41")
        pen.text((712, 135), "shadow", font=small, fill="#173f41")
        pen.text((218, 265), "Card at 30 cm", font=small, fill="#173f41")
        pen.text((607, 265), "Screen at 90 cm", font=small, fill="#173f41")
    buffer = io.BytesIO()
    image.save(buffer, format="PNG")
    return buffer.getvalue()


def write_pack(folder, pack_id, domain, title, language, age, lessons, files):
    files["lessons.json"] = json.dumps(lessons, ensure_ascii=False, indent=2).encode()
    meta = dict(format=1, minimumReader=1, edition=1, id=pack_id, domain=domain, title=title,
                age=age, language=language, hashes={name: hashlib.sha256(data).hexdigest() for name, data in files.items()})
    with ZipFile(folder / (pack_id + ".hiepack"), "w") as archive:
        for name, data in [("manifest.json", json.dumps(meta).encode()), *files.items()]:
            archive.writestr(ZipInfo(name), data, compress_type=ZIP_DEFLATED)


def build(content):
    folder = content / "Packs"
    folder.mkdir(parents=True, exist_ok=True)
    routes = [{"label": "Ages 9 to 12", "keys": []}, {"label": "Ages 16 to 18", "keys": []}]
    junior_ar = dict(label="من ٩ إلى ١٢ سنة", keys=[], title="تحدّي معرض المدرسة",
                     summary="خطّط لمعرض المدرسة في ستة فصول. اختبر فكرة، وتابع طابورًا، واستخدم ما تعلّمته لتختار ما ستجرّبه يوم الافتتاح.")
    arabic = arabic_chapters(lesson, reading, question, example, reflection)
    for slug, domain, title, younger, older in chapters:
        pack_id = "fair-" + slug
        lessons = []
        for route, item, lesson_id in zip(routes, [younger, older], ["explore", "investigate"]):
            lessons.append(dict(item, id=lesson_id, level=route["label"]))
            route["keys"].append(f"{pack_id}/1/{lesson_id}")
        files = {}
        if slug == "fundamental":
            asset = "assets/shadow-rays.png"
            lessons[1]["activities"][2]["asset"] = asset
            files[asset] = shadow_figure()
        write_pack(folder, pack_id, domain, title, "en", "All learners", lessons, files)
        ar_title, ar_lesson = arabic[slug]
        ar_id = pack_id + "-ar"
        translated = dict(ar_lesson, id="explore", level="9 to 12")
        for original, translation in zip(younger["activities"], translated["activities"]):
            assert (original["type"], original.get("answer")) == (translation["type"], translation.get("answer"))
        write_pack(folder, ar_id, domain, ar_title, "ar", "9 to 12", [translated], {})
        junior_ar["keys"].append(f"{ar_id}/1/explore")
    routes[0]["decision"] = dict(
        id="fair-junior-en-v1", title="Your opening-day decision",
        scenario="During two practice rounds, 8 first-time visitors in each round looked for water. Without an arrow, 3 found the table without asking. With an arrow, 6 did. The longest queue went from 2 people to 5. The team wants visitors to find water and the queue to stay at 4 people or fewer.",
        action="What would you try on opening day?",
        evidence="Which numbers support your plan? What are you still unsure about?",
        reconsider="What would you watch, and what result would make you change your plan?")
    junior_ar["decision"] = dict(
        id="fair-junior-ar-v1", title="قرارك ليوم الافتتاح",
        scenario="في كل جولة من جولتين تجريبيتين بحث ٨ زوار جدد عن الماء. من دون السهم وجد ٣ منهم الطاولة من دون سؤال، ومع السهم وجدها ٦. لكن أكبر عدد من المنتظرين في الطابور ارتفع من شخصين إلى ٥ أشخاص. يريد الفريق أن يجد الزوار الماء وألّا يزيد عدد المنتظرين على ٤.",
        action="ماذا ستجرّب يوم الافتتاح؟",
        evidence="ما الأعداد التي تدعم خطتك؟ وما الذي ما زلت غير متأكّد منه؟",
        reconsider="ماذا ستراقب؟ وأيّ نتيجة ستجعلك تعدّل خطتك؟")
    senior_route = routes.pop()
    routes.append(junior_ar)
    for language in ("en", "ar"):
        translated = language == "ar"
        route = dict(label="من ١٣ إلى ١٥ سنة" if translated else "Ages 13 to 15", keys=[])
        if translated:
            route.update(title=junior_ar["title"], summary=junior_ar["summary"])
        units = teen_chapters(language, lesson, reading, question, example, reflection)
        for slug, domain, *_ in chapters:
            pack_id = f"fair-teen-{slug}-{language}"
            item = dict(units[slug], id="map-desk", level="13 to 15")
            topic = {
                "evidence": ("Comparing map designs", "مقارنة تصميم الخرائط"),
                "systems": ("Queues at the map desk", "طوابير مكتب الخرائط"),
                "decision": ("Print planning", "تخطيط الطباعة"),
                "fundamental": ("Reading map scales", "قراءة مقياس الرسم"),
                "human": ("Surveying visitors", "استطلاع آراء الزوار"),
                "innovation": ("Testing a pocket map", "اختبار خريطة الجيب"),
            }[slug]
            write_pack(folder, pack_id, domain, topic[1 if translated else 0], language, "13 to 15", [item], {})
            route["keys"].append(f"{pack_id}/1/map-desk")
        if translated:
            route["decision"] = dict(
                id="fair-teen-ar-v1", title="هل نوسّع توزيع خريطة الجيب؟",
                scenario="أراد الفريق أن يصل ٧٠٪ على الأقل من الزوار الجدد إلى المسرح بلا مساعدة، وألّا يبقى أكثر من ٤ منتظرين في نهاية أيّ دقيقة. في تجربة الصباح مع لوحة كبيرة وحدها وصل ١١ من ٢٠، وبلغ أكبر طابور في نهاية دقيقة ٣ أشخاص. بعد الظهر، ومع إضافة خريطة جيب، وصل ١٥ من ٢٠ وبلغ أكبر طابور ٦. وصلت مجموعة كبيرة دفعة واحدة بعد الظهر. تستطيع طباعة ٣٠ أو ٥٠ نسخة للجولة المقبلة، أو تأجيل الطباعة.",
                action="ما خطّتك للجولة المقبلة؟ اختر عدد النسخ وأين سيحصل الزوار على الإرشادات.",
                evidence="احسب نسبتي الوصول، وقارن الطابور بالحدّ. ما الذي يصعب عزوه إلى الخريطة وحدها؟",
                reconsider="ما المقارنة التي ستجريها؟ حدّد نتيجة قابلة للقياس تجعلك تواصل التوزيع أو تغيّر خطّتك.")
        else:
            route["decision"] = dict(
                id="fair-teen-en-v1", title="Should we expand the pocket map trial?",
                scenario="The team wants at least 70% of newcomers to reach the theatre unaided and at most 4 people still waiting at any minute's end. In a morning trial with only a wall map, 11 of 20 succeeded and the largest end-of-minute queue was 3. In the afternoon, adding a pocket map, 15 of 20 succeeded and the largest queue was 6. A large group arrived together that afternoon. For the next round you can print 30 or 50 copies, or postpone printing.",
                action="What is your plan for the next round? Choose a print quantity and where visitors will get directions.",
                evidence="Calculate both success rates and check the queue limit. What is hard to attribute to the map alone?",
                reconsider="What comparison will you run? Give a measurable result that would make you continue or change your plan.")
        routes.append(route)
    senior_route["decision"] = senior_decision("en")
    senior_ar = dict(label="من ١٦ إلى ١٨ سنة", keys=[], title=junior_ar["title"],
                     summary=junior_ar["summary"], decision=senior_decision("ar"))
    units = senior_chapters(lesson, reading, question, example, reflection)
    for slug, domain, _, _, english in chapters:
        title, translated = units[slug]
        pack_id = f"fair-senior-{slug}-ar"
        item = dict(translated, id="investigate", level="16 to 18")
        signature = lambda blocks: [(b["id"], b["type"], b.get("answer")) for b in blocks]
        assert signature(item["activities"]) == signature(english["activities"])
        assets = {}
        if slug == "fundamental":
            asset = "assets/shadow-rays-ar.png"
            item["activities"][2]["asset"] = asset
            assets[asset] = shadow_figure(arabic=True)
        write_pack(folder, pack_id, domain, title, "ar", "16 to 18", [item], assets)
        senior_ar["keys"].append(f"{pack_id}/1/investigate")
    routes.extend([senior_route, senior_ar])
    routes.extend(young_routes())
    index = dict(title="The School Fair Challenge",
                 summary="Plan a school fair in six chapters. Use the practice data to test an idea, manage a queue and decide what to try on opening day.",
                 routes=routes)
    (content / "pathways.json").write_text(json.dumps(index, indent=2), encoding="utf-8")


if __name__ == "__main__":
    build(Path(__file__).resolve().parents[1] / "Content")
