"""Build the offline starter library, editable template, and deterministic document fixtures."""
from pathlib import Path
import hashlib
import json
from zipfile import ZipFile, ZIP_DEFLATED
from docx import Document
from docx.shared import Pt, RGBColor
from reportlab.pdfgen.canvas import Canvas
from fair_course import build as build_fair_course
from shadow_course import build as build_shadow_course
from fair_stations import build as build_fair_stations
from adult_starters import build as build_adult_starters
from paint_course import build as build_paint_course
from ticket_course import build as build_ticket_course

root = Path(__file__).resolve().parents[1]
packs = root / "Content" / "Packs"
packs.mkdir(exist_ok=True)
build_fair_course(root / "Content")
build_shadow_course(root / "Content")
build_ticket_course(root / "Content")
build_paint_course(root / "Content")
build_fair_stations(root / "Content")
build_adult_starters(root / "Content")
fixtures = root / "tests" / "fixtures"
fixtures.mkdir(exist_ok=True)

def unit(pack_id, domain, title, paths):
    lessons = []
    for i, (name, goal, reading, example, ask, options, answer, reason, transfer, model) in enumerate(paths):
        blocks = [
            dict(type="read", text=reading),
            dict(type="example", text=example),
            dict(type="choice", text=ask, choices=options, answer=answer, feedback=reason),
            dict(type="reflect", text=transfer, feedback=model),
        ]
        for n, block in enumerate(blocks, 1):
            block["id"] = "a-" + str(n)
        lessons.append(dict(id="lesson-"+str(i+1), title=name, objective=goal,
                            level=["Introduction", "Deeper challenge"][i], activities=blocks))
    raw = json.dumps(lessons, ensure_ascii=False).encode()
    meta = dict(format=1, minimumReader=1, id=pack_id, edition=1, title=title, domain=domain,
                age="All learners", language="en", hashes={"lessons.json":hashlib.sha256(raw).hexdigest()})
    with ZipFile(packs / (pack_id+".hiepack"), "w", ZIP_DEFLATED) as z:
        z.writestr("manifest.json", json.dumps(meta))
        z.writestr("lessons.json", raw)

unit("thinking-evidence", "Thinking Sciences", "What evidence would change your mind?", [
("The two seedlings", "Design a comparison that isolates one possible cause.",
 "Two seedlings of the same age grow to different heights. The taller one sat by a sunny window and received more water. Which observation would help you discover why?",
 "Change just the light while keeping water, plant type and starting conditions alike. Repeat with several plants. Measuring both groups gives you evidence about light under those conditions.",
 "Which comparison best tests the effect of light?", ["Different light, the same water", "More light and more water for one group", "Measure the tallest plant again"], 0,
 "Varying light while holding water steady makes the difference easier to interpret. Repetition helps you see normal variation.",
 "A new study desk and a quieter room arrive together. You finish homework faster. How could you investigate the role of noise?",
 "Try comparable tasks at the same desk in quieter and noisier conditions. Record time and errors. Alternate the order to reduce practice effects."),
("A claim with a rival", "Choose observations that could separate competing explanations.",
 "Visitors who use a library reading room borrow more books. The room might encourage reading. People who already read more might also choose the room.",
 "Ask what each explanation predicts. A comparison of volunteers with people who stay home mixes the room effect with the choice to attend.",
 "Which design most directly reduces self-selection?", ["Count books on the room shelves", "Randomly offer access among interested volunteers and compare groups", "Interview only frequent visitors"], 1,
 "Random assignment makes initial group differences less systematic. Track actual use, missing data and borrowing over the same period.",
 "Does a study group improve reasoning? State one rival explanation and one result that would weaken your preferred explanation.",
 "Motivated learners might join first. Offer invitations at random and compare a later unfamiliar task. Similar outcomes with good attendance would weaken the claim of a large benefit.")])

unit("decision-risk", "Decision Sciences", "Which route should you take?", [
("A rainy delivery", "Use outcomes and their chances to explain a decision.",
 "You can take a bridge in 10 minutes or a sheltered route in 16. Rain adds 20 minutes to the bridge trip. Imagine rain on one of four similar trips.",
 "Across four representative bridge trips the times are 10, 10, 10 and 30 minutes. Their average is 15 minutes. The sheltered route always takes 16 in this example.",
 "You must arrive within 18 minutes. Which route meets that limit on every described trip?", ["Bridge", "Sheltered route", "Both"], 1,
 "The sheltered route takes 16 every time. The bridge wins on average here but misses the deadline in rain.",
 "A friend only cares about average time over many trips. Explain which route they would choose and what might change their mind.",
 "They could choose the bridge at an average of 15. A higher rain frequency or a larger rain delay could reverse the decision."),
("Find the switching point", "Find the probability at which two decisions have equal expected time.",
 "Let p be the probability of rain. The bridge takes 10 + 20p minutes on average. The sheltered route takes 16. What evidence would make the preferred route change?",
 "Set 10 + 20p equal to 16. Dividing the six-minute gap by 20 gives p = 0.30. This rule assumes average time is the only objective.",
 "At p = 0.40, what is the bridge's expected time?", ["14 minutes", "16 minutes", "18 minutes"], 2,
 "Ten plus 20 times 0.40 equals 18. The sheltered route is two minutes faster on average.",
 "Choose a decision where a rare delay is costly. What measure would you track alongside average time?",
 "For a medical supply delivery I would track the probability of missing the appointment and the cost of doing so, alongside mean travel time.")])

unit("fundamental-heat", "Fundamental Sciences", "Where did the warmth go?", [
("Two cups, one comparison", "Design a fair comparison of heat loss.",
 "Two covered cups hold equally warm water in a cooler room. One cup has an insulating sleeve. What would you measure to test whether the sleeve slows cooling?",
 "Use matching cups, equal water masses and the same starting temperature. Record temperature every minute with the same measurement procedure.",
 "Which change would make the comparison hardest to interpret?", ["Recording at the same times", "Giving the wrapped cup twice as much water", "Keeping the cups in the same room"], 1,
 "A larger mass can cool at a different rate even with identical insulation. It mixes the effects of mass and sleeve.",
 "Plan a comparison of two lunch bags. What will you keep the same, and what will you measure?",
 "Use equal contents at the same starting temperature and place both bags together. Compare temperatures over a fixed time."),
("Account for stored energy", "Use an energy balance and state its assumptions.",
 "In a simplified model the energy change of water equals mass times its specific heat capacity times its temperature change. Treat the water as well mixed and ignore evaporation.",
 "For 0.20 kg of water, a 5 degree Celsius drop corresponds to about 0.20 times 4200 times 5 = 4200 joules of thermal energy lost by the water.",
 "Under the same assumptions, what energy leaves 0.40 kg during a 5 degree drop?", ["2100 J", "4200 J", "8400 J"], 2,
 "Doubling the water mass doubles the calculated energy change for the same temperature drop.",
 "The measured air warming seems too small to account for the water cooling. Name another place energy could go and a way to investigate.",
 "The cup and table can warm too. Measure the cup temperature and estimate its heat capacity before comparing the energy terms.")])

unit("human-cooperation", "Human Sciences", "Why did cooperation break down?", [
("The shared markers", "Explain a decision from two stakeholders' perspectives.",
 "A club keeps markers in a shared box. By Friday several are missing. One learner wants a sign-out sheet, another wants more boxes close to the desks.",
 "Ask each what happens during a session. One person saw markers taken home. Another saw a rushed group leave markers on a shelf. Both reports can be true.",
 "Which observation best helps choose between the proposed fixes?", ["Who speaks most confidently", "Where the markers actually end up after each session", "The colour of the box"], 1,
 "Following the markers distinguishes loss at checkout from loss at cleanup. A short trial can show which change helps.",
 "A shared shelf is often empty. Describe two different explanations and one observation that could distinguish them.",
 "Supplies might be exhausted or misplaced. Count items at opening, after use and at cleanup, including items stored elsewhere."),
("When a measure changes behaviour", "Predict a response to an incentive and test for an unintended effect.",
 "A team rewards the number of support tickets closed. Closures rise. Are customers receiving better help? A team can also close easy tickets first or close issues prematurely.",
 "Track later reopenings and unresolved cases alongside closure counts. Compare similar cases across periods and ask staff how they respond to the rule.",
 "Which result most strongly calls the headline improvement into question?", ["More closures and fewer repeat requests", "More closures, many more reopenings and a growing old backlog", "A brighter dashboard"], 1,
 "Reopenings and an ageing backlog suggest that the count may reward speed while hiding unresolved work. Check case mix before assigning a cause.",
 "Design a measure for a repair workshop that values both speed and quality. How might people adapt to it?",
 "Track time to repair and return visits for the same fault. Monitor difficult cases declined or delayed to keep both figures looking good.")])

unit("innovation-prototype", "Innovation and Futures", "What is the cheapest useful test?", [
("The missing labels", "Turn a need into a small observable test.",
 "Visitors keep asking where to return books. You could buy a new kiosk or try a paper sign. First decide what change would count as an improvement.",
 "Place a temporary sign beside the return point. During comparable periods count visitors who find it without asking. Record where people still hesitate.",
 "Which result best tests the sign's purpose?", ["The number of colours printed", "Whether a friend likes the font", "The share of visitors who return a book unaided"], 2,
 "Unaided returns measure the behaviour the sign aims to change. Compare similar visitor groups and note other changes in the room.",
 "A lunch queue splits in the wrong place. Propose a reversible test and one observation that would make you redesign it.",
 "Try a removable floor marker. Count people joining each branch correctly and watch where they hesitate before moving the marker."),
("Choose evidence before building", "Separate demand, feasibility and delivery risk.",
 "A club proposes a reminder app. People say they would use it. The riskiest assumption is whether reminders actually change attendance enough to justify the effort.",
 "Try a small opt-in manual reminder with two comparable sessions. Choose a success measure before viewing results and record the time needed to deliver each reminder.",
 "Which question should this test answer first?", ["Which animation should play on launch?", "Do reminders improve attendance under the pilot conditions?", "What is the final icon?"], 1,
 "The pilot targets the assumption that determines whether building the app is worthwhile. Differences in session timing can still confound the result.",
 "Imagine that sending reminders becomes free but attention becomes scarce. How would you change the test?",
 "Compare frequency and timing, measure opt-outs and attendance, and ask whether people can recall the message. Define a stopping rule for excessive interruptions.")])

doc=Document()
doc.styles["Normal"].font.name="Georgia"
doc.styles["Normal"].font.size=Pt(12)
doc.core_properties.title="What evidence would change your mind?"
for text,style in [
    ("Lesson: What evidence would change your mind?","Heading 1"),
    ("Objective: Identify a comparison that isolates one possible cause.","Normal"),
    ("Read: Two seedlings grew to different heights. The taller one received more water and sunlight. Which difference could explain its growth?","Normal"),
    ("Example: Give two groups equal water and vary only their light. Measure height on the same days.","Normal"),
    ("Ask: Which comparison would help you test the effect of light?","Heading 2"),
    ("Option: Compare different light with equal water.","Normal"),
    ("Option: Change both water and light.","Normal"),
    ("Answer: 1","Normal"),
    ("Feedback: Equal water makes the effect of light easier to interpret.","Normal"),
    ("Reflect: Design a fair comparison for a different everyday question.","Heading 2"),
    ("Feedback: Name the variable you will change, what stays the same and how you will measure the result.","Normal")]:
    doc.add_paragraph(text,style)
doc.save(root/"Content"/"Curriculum template.docx")
pdf=Canvas(str(fixtures/"two-pages.pdf"))
for words in ["One comparison can test a rival explanation.","Compare the same outcome under two conditions."]:
    pdf.drawString(72,720,words);pdf.showPage()
pdf.save()
pdf=Canvas(str(fixtures/"no-text.pdf"));pdf.rect(72,600,100,80,fill=1);pdf.showPage();pdf.save()
ordinary=Document()
ordinary.add_heading("Observe a queue",level=1)
ordinary.add_paragraph("Count arrivals and departures in the same minute.")
ordinary.add_heading("Test your explanation",level=1)
ordinary.add_paragraph("Measure both rates again when the queue changes.")
ordinary.save(fixtures/"ordinary.docx")
