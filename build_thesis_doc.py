from pathlib import Path
from datetime import date

from docx import Document
from docx.enum.section import WD_SECTION
from docx.enum.table import WD_CELL_VERTICAL_ALIGNMENT, WD_TABLE_ALIGNMENT
from docx.enum.text import WD_ALIGN_PARAGRAPH, WD_BREAK, WD_LINE_SPACING
from docx.oxml import OxmlElement
from docx.oxml.ns import qn
from docx.shared import Inches, Pt, RGBColor


ROOT = Path(r"C:\Users\Admin\Desktop\Thesis\Project\ProvaThesis")
OUTPUT = ROOT / "Yll_Krasniqi_ProvaThesis_Thesis_Documentation.docx"
LOGO = ROOT / "tmp_thesis_media" / "image1.PNG"
SCREENSHOT_DIR = ROOT / "thesis_screenshots"
CAPTURED_IMAGES = {
    "Authentication user interface": SCREENSHOT_DIR / "login.png",
    "Registration user interface": SCREENSHOT_DIR / "register.png",
}


def set_cell_shading(cell, fill):
    tc_pr = cell._tc.get_or_add_tcPr()
    shd = tc_pr.find(qn("w:shd"))
    if shd is None:
        shd = OxmlElement("w:shd")
        tc_pr.append(shd)
    shd.set(qn("w:fill"), fill)
    shd.set(qn("w:val"), "clear")


def set_cell_border(cell, **kwargs):
    tc = cell._tc
    tc_pr = tc.get_or_add_tcPr()
    tc_borders = tc_pr.first_child_found_in("w:tcBorders")
    if tc_borders is None:
        tc_borders = OxmlElement("w:tcBorders")
        tc_pr.append(tc_borders)
    for edge in ("top", "left", "bottom", "right", "insideH", "insideV"):
        if edge in kwargs:
            edge_data = kwargs.get(edge)
            tag = "w:{}".format(edge)
            element = tc_borders.find(qn(tag))
            if element is None:
                element = OxmlElement(tag)
                tc_borders.append(element)
            for key in ["val", "sz", "space", "color"]:
                if key in edge_data:
                    element.set(qn("w:{}".format(key)), str(edge_data[key]))


def set_cell_margins(cell, top=100, start=120, bottom=100, end=120):
    tc = cell._tc
    tc_pr = tc.get_or_add_tcPr()
    tc_mar = tc_pr.first_child_found_in("w:tcMar")
    if tc_mar is None:
        tc_mar = OxmlElement("w:tcMar")
        tc_pr.append(tc_mar)
    for margin, value in (("top", top), ("start", start), ("bottom", bottom), ("end", end)):
        node = tc_mar.find(qn("w:" + margin))
        if node is None:
            node = OxmlElement("w:" + margin)
            tc_mar.append(node)
        node.set(qn("w:w"), str(value))
        node.set(qn("w:type"), "dxa")


def set_repeat_table_header(row):
    tr_pr = row._tr.get_or_add_trPr()
    tbl_header = OxmlElement("w:tblHeader")
    tbl_header.set(qn("w:val"), "true")
    tr_pr.append(tbl_header)


def set_keep_with_next(paragraph, value=True):
    paragraph.paragraph_format.keep_with_next = value


def add_field(paragraph, instruction, result=""):
    run = paragraph.add_run()
    fld_char1 = OxmlElement("w:fldChar")
    fld_char1.set(qn("w:fldCharType"), "begin")
    instr = OxmlElement("w:instrText")
    instr.set(qn("xml:space"), "preserve")
    instr.text = " " + instruction + " "
    fld_char2 = OxmlElement("w:fldChar")
    fld_char2.set(qn("w:fldCharType"), "separate")
    text = OxmlElement("w:t")
    text.text = result
    fld_char3 = OxmlElement("w:fldChar")
    fld_char3.set(qn("w:fldCharType"), "end")
    run._r.append(fld_char1)
    run._r.append(instr)
    run._r.append(fld_char2)
    run._r.append(text)
    run._r.append(fld_char3)
    return run


def add_page_number(paragraph):
    paragraph.alignment = WD_ALIGN_PARAGRAPH.CENTER
    run = paragraph.add_run()
    run.font.name = "Times New Roman"
    run.font.size = Pt(10)
    add_field(paragraph, "PAGE")


def add_header_footer(section, header_text=True):
    section.different_first_page_header_footer = True
    if header_text:
        header = section.header
        p = header.paragraphs[0]
        p.alignment = WD_ALIGN_PARAGRAPH.RIGHT
        p.text = "ProvaThesis: Intelligent Code Review System"
        for run in p.runs:
            run.font.name = "Times New Roman"
            run.font.size = Pt(9)
            run.font.color.rgb = RGBColor(100, 100, 100)
    footer = section.footer
    add_page_number(footer.paragraphs[0])


def configure_document(doc):
    styles = doc.styles
    normal = styles["Normal"]
    normal.font.name = "Times New Roman"
    normal._element.rPr.rFonts.set(qn("w:eastAsia"), "Times New Roman")
    normal.font.size = Pt(12)
    normal.paragraph_format.line_spacing = 1.5
    normal.paragraph_format.space_after = Pt(6)

    for name, size, color in (("Heading 1", 16, "000000"), ("Heading 2", 14, "000000"), ("Heading 3", 12, "000000")):
        style = styles[name]
        style.font.name = "Times New Roman"
        style._element.rPr.rFonts.set(qn("w:eastAsia"), "Times New Roman")
        style.font.size = Pt(size)
        style.font.bold = True
        style.font.color.rgb = RGBColor.from_string(color)
        style.paragraph_format.space_before = Pt(12 if name == "Heading 1" else 8)
        style.paragraph_format.space_after = Pt(6)
        style.paragraph_format.keep_with_next = True
    styles["Heading 3"].font.italic = True

    if "Caption" in styles:
        styles["Caption"].font.name = "Times New Roman"
        styles["Caption"].font.size = Pt(10)
        styles["Caption"].font.italic = True
        styles["Caption"].paragraph_format.space_before = Pt(3)
        styles["Caption"].paragraph_format.space_after = Pt(8)
        styles["Caption"].paragraph_format.keep_with_next = True

    for section in doc.sections:
        section.page_width = Inches(8.5)
        section.page_height = Inches(11)
        section.top_margin = Inches(0.9)
        section.bottom_margin = Inches(0.8)
        section.left_margin = Inches(1.0)
        section.right_margin = Inches(0.85)


def add_body_paragraph(doc, text, bold_prefix=None):
    p = doc.add_paragraph(style="Normal")
    p.paragraph_format.first_line_indent = Inches(0.3)
    if bold_prefix and text.startswith(bold_prefix):
        r = p.add_run(bold_prefix)
        r.bold = True
        p.add_run(text[len(bold_prefix):])
    else:
        p.add_run(text)
    return p


def add_paragraphs(doc, text):
    for block in text.strip().split("\n\n"):
        block = " ".join(line.strip() for line in block.splitlines()).strip()
        if block:
            add_body_paragraph(doc, block)


def add_bullets(doc, items, numbered=False):
    style = "List Number" if numbered else "List Bullet"
    for item in items:
        p = doc.add_paragraph(style=style)
        p.paragraph_format.line_spacing = 1.35
        p.paragraph_format.space_after = Pt(3)
        p.add_run(item)


def add_caption(doc, label, title):
    p = doc.add_paragraph(style="Caption")
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    add_field(p, f'SEQ {label}', "1")
    p.add_run(f". {title}")
    return p


def add_figure_placeholder(doc, title, instructions, height=1.8):
    captured_image = CAPTURED_IMAGES.get(title)
    if captured_image and captured_image.exists():
        p = doc.add_paragraph()
        p.alignment = WD_ALIGN_PARAGRAPH.CENTER
        p.paragraph_format.space_after = Pt(2)
        p.add_run().add_picture(str(captured_image), width=Inches(6.35))
        add_caption(doc, "Figure", title)
        return

    table = doc.add_table(rows=1, cols=1)
    table.alignment = WD_TABLE_ALIGNMENT.CENTER
    table.autofit = False
    cell = table.cell(0, 0)
    cell.width = Inches(6.35)
    cell.vertical_alignment = WD_CELL_VERTICAL_ALIGNMENT.CENTER
    set_cell_shading(cell, "F3F5F7")
    set_cell_border(cell, top={"val": "single", "sz": 8, "color": "A7B0BA"},
                    bottom={"val": "single", "sz": 8, "color": "A7B0BA"},
                    left={"val": "single", "sz": 8, "color": "A7B0BA"},
                    right={"val": "single", "sz": 8, "color": "A7B0BA"})
    set_cell_margins(cell, top=180, start=180, bottom=180, end=180)
    cell_p = cell.paragraphs[0]
    cell_p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    cell_p.paragraph_format.space_after = Pt(3)
    run = cell_p.add_run("SCREENSHOT OR DIAGRAM PLACEHOLDER")
    run.bold = True
    run.font.name = "Times New Roman"
    run.font.size = Pt(11)
    run.font.color.rgb = RGBColor(70, 80, 90)
    p2 = cell.add_paragraph()
    p2.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p2.paragraph_format.space_after = Pt(2)
    r2 = p2.add_run(title)
    r2.font.name = "Times New Roman"
    r2.font.size = Pt(10)
    r2.bold = True
    p3 = cell.add_paragraph()
    p3.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p3.paragraph_format.space_after = Pt(0)
    r3 = p3.add_run(instructions)
    r3.font.name = "Times New Roman"
    r3.font.size = Pt(9)
    r3.italic = True
    r3.font.color.rgb = RGBColor(90, 90, 90)
    for p in cell.paragraphs:
        p.paragraph_format.line_spacing = 1.0
    tr_height = OxmlElement("w:trHeight")
    tr_height.set(qn("w:val"), str(int(height * 1440)))
    tr_height.set(qn("w:hRule"), "atLeast")
    table.rows[0]._tr.get_or_add_trPr().append(tr_height)
    doc.add_paragraph().paragraph_format.space_after = Pt(2)
    add_caption(doc, "Figure", title)


def add_table(doc, title, headers, rows, widths=None):
    add_caption(doc, "Table", title)
    table = doc.add_table(rows=1, cols=len(headers))
    table.alignment = WD_TABLE_ALIGNMENT.CENTER
    table.autofit = True
    header = table.rows[0]
    set_repeat_table_header(header)
    for i, text in enumerate(headers):
        cell = header.cells[i]
        set_cell_shading(cell, "243B53")
        set_cell_margins(cell)
        cell.vertical_alignment = WD_CELL_VERTICAL_ALIGNMENT.CENTER
        p = cell.paragraphs[0]
        p.alignment = WD_ALIGN_PARAGRAPH.LEFT
        p.paragraph_format.space_after = Pt(0)
        r = p.add_run(str(text))
        r.bold = True
        r.font.name = "Times New Roman"
        r.font.size = Pt(10)
        r.font.color.rgb = RGBColor(255, 255, 255)
    for ri, row in enumerate(rows):
        cells = table.add_row().cells
        for ci, value in enumerate(row):
            cell = cells[ci]
            set_cell_margins(cell)
            if ri % 2 == 1:
                set_cell_shading(cell, "F3F6F8")
            cell.vertical_alignment = WD_CELL_VERTICAL_ALIGNMENT.TOP
            p = cell.paragraphs[0]
            p.paragraph_format.space_after = Pt(0)
            p.paragraph_format.line_spacing = 1.15
            r = p.add_run(str(value))
            r.font.name = "Times New Roman"
            r.font.size = Pt(9.5)
    if widths:
        for row in table.rows:
            for i, width in enumerate(widths):
                row.cells[i].width = Inches(width)
    return table


def add_toc_field(doc, instruction):
    p = doc.add_paragraph()
    p.paragraph_format.space_after = Pt(12)
    add_field(p, instruction, "Update this field in Word")
    for run in p.runs:
        run.font.name = "Times New Roman"
        run.font.size = Pt(11)
    return p


def add_chapter(doc, title):
    if len(doc.paragraphs) > 1:
        doc.add_page_break()
    p = doc.add_heading(title, level=1)
    p.paragraph_format.page_break_before = False
    return p


def add_subheading(doc, title, level=2):
    return doc.add_heading(title, level=level)


def add_source_note(doc):
    p = doc.add_paragraph()
    p.paragraph_format.first_line_indent = Inches(0.3)
    r = p.add_run("Source note. ")
    r.bold = True
    p.add_run("Descriptions of implemented behavior are based on the ProvaThesis source tree inspected on 5 December 2026. Where the repository does not contain an executed benchmark, a production deployment, or a screenshot, the thesis labels the item as a limitation or placeholder rather than presenting it as measured evidence.")


def build_document():
    doc = Document()
    configure_document(doc)

    # Cover page
    section = doc.sections[0]
    section.top_margin = Inches(0.65)
    section.bottom_margin = Inches(0.65)
    section.left_margin = Inches(0.9)
    section.right_margin = Inches(0.9)
    p = doc.add_paragraph()
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    if LOGO.exists():
        p.add_run().add_picture(str(LOGO), width=Inches(3.35))
    p.paragraph_format.space_after = Pt(18)
    for text, size, bold, space_after in [
        ("UNIVERSUM INTERNATIONAL COLLEGE", 14, True, 4),
        ("BACHELOR OF COMPUTER SCIENCE", 13, False, 22),
        ("THESIS", 22, True, 26),
    ]:
        p = doc.add_paragraph()
        p.alignment = WD_ALIGN_PARAGRAPH.CENTER
        p.paragraph_format.space_after = Pt(space_after)
        r = p.add_run(text)
        r.font.name = "Times New Roman"
        r.font.size = Pt(size)
        r.bold = bold
    p = doc.add_paragraph()
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p.paragraph_format.space_after = Pt(22)
    r = p.add_run("DESIGN AND IMPLEMENTATION OF AN INTELLIGENT CODE REVIEW SYSTEM IN .NET USING LARGE LANGUAGE MODELS FOR ERROR DETECTION, OPTIMIZATION, AND CODE VULNERABILITY ANALYSIS")
    r.font.name = "Times New Roman"
    r.font.size = Pt(16)
    r.bold = True
    p = doc.add_paragraph()
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p.paragraph_format.space_before = Pt(20)
    p.add_run("Student: Yll Krasniqi\nStudent ID: 232469278\n\nMentor/Supervisor: ______________________________\n\nPristina, 2026").font.name = "Times New Roman"
    doc.add_page_break()

    # Declaration
    add_subheading(doc, "DECLARATION OF AUTHORSHIP", level=1)
    add_paragraphs(doc, "I, Yll Krasniqi, declare that this thesis is my own work and that it has been prepared for the Bachelor of Computer Science programme at Universum International College. All ideas, publications, documentation, software libraries, and other materials used from external sources have been acknowledged through in-text citations and the reference list. The implementation described in this thesis is the ProvaThesis project contained in the associated source repository.")
    add_paragraphs(doc, "I understand that the use of artificial intelligence tools does not remove my responsibility for the accuracy, originality, academic integrity, and final presentation of this work. Any AI-generated review discussed in the thesis is treated as a software output to be evaluated and not as an unquestionable authority.")
    p = doc.add_paragraph()
    p.paragraph_format.space_before = Pt(28)
    p.add_run("Signature: ____________________________________    Date: __________________").font.name = "Times New Roman"
    doc.add_page_break()

    # Acknowledgement
    add_subheading(doc, "ACKNOWLEDGEMENTS", level=1)
    add_paragraphs(doc, "I would like to thank my mentor and the academic staff of Universum International College for their guidance during the thesis process. I am also grateful to my family and colleagues for their encouragement while I designed, implemented, and documented the ProvaThesis system. Their support made it possible to complete a project that combines software engineering, secure web development, and large language model assisted code analysis.")
    doc.add_page_break()

    # Abstract
    add_subheading(doc, "ABSTRACT", level=1)
    abstract = ("This thesis presents the design and implementation of ProvaThesis, an intelligent code review system for small and medium-sized software projects. The system addresses a practical problem faced by student developers: traditional code review is valuable but difficult to access consistently, while general-purpose AI assistants do not always provide structured, repeatable, and project-aware feedback. ProvaThesis combines an Angular web client, an ASP.NET Core Web API, SQL Server persistence, archive extraction, source-code classification, heuristic snippet extraction, and a large language model review pipeline exposed through OpenRouter. Users register, upload a ZIP or RAR project archive, inspect the indexed modules, run a review, and view architecture, security, code quality, and best-practice scores. The backend groups related source files into modules, builds a constrained prompt, requests JSON output, validates and normalizes the response, and applies a rule-based fallback when the external model fails or returns malformed data. The implemented review result is persisted as JSON so it can be retrieved later by the dashboard and analytics pages. The thesis uses an applied, empirical, and experimental software-development methodology. Evidence from the repository shows a working backend build and a complete end-to-end design; however, a controlled comparison against traditional tools and a measured benchmark corpus are not included in the current project snapshot. Therefore, the findings support technical feasibility and identify security, reliability, and evaluation requirements for future work, but they do not claim statistically significant superiority over traditional code review methods. Screenshots and empirical measurements are left as marked insertion points for the final submission.")
    p = doc.add_paragraph(style="Normal")
    p.paragraph_format.first_line_indent = Inches(0.3)
    p.add_run(abstract)
    p = doc.add_paragraph(style="Normal")
    p.paragraph_format.first_line_indent = Inches(0.3)
    r = p.add_run("Keywords: ")
    r.bold = True
    p.add_run("large language models, code review, ASP.NET Core, Angular, software security, source-code analysis, prompt engineering, JSON validation")
    doc.add_page_break()

    # Front matter
    add_subheading(doc, "TABLE OF CONTENTS", level=1)
    add_toc_field(doc, 'TOC \\o "1-3" \\h \\z \\u')
    p = doc.add_paragraph()
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    r = p.add_run("Before submission, right-click this field in Microsoft Word and choose Update Field.")
    r.italic = True
    r.font.size = Pt(9)
    r.font.color.rgb = RGBColor(100, 100, 100)
    doc.add_page_break()

    add_subheading(doc, "LIST OF FIGURES", level=1)
    add_toc_field(doc, 'TOC \\c "Figure" \\h \\z \\u')
    doc.add_page_break()

    add_subheading(doc, "LIST OF TABLES", level=1)
    add_toc_field(doc, 'TOC \\c "Table" \\h \\z \\u')
    doc.add_page_break()

    add_subheading(doc, "LIST OF ABBREVIATIONS", level=1)
    add_table(doc, "Abbreviations used in the thesis", ["Abbreviation", "Meaning"], [
        ("AI", "Artificial intelligence"),
        ("API", "Application programming interface"),
        ("CRUD", "Create, read, update, and delete"),
        ("DTO", "Data transfer object"),
        ("EF Core", "Entity Framework Core"),
        ("HMAC", "Hash-based message authentication code"),
        ("JWT", "JSON Web Token"),
        ("LLM", "Large language model"),
        ("REST", "Representational state transfer"),
        ("UI", "User interface"),
    ])

    # Chapter 1
    add_chapter(doc, "CHAPTER 1: INTRODUCTION")
    add_subheading(doc, "1.1 Background and context")
    add_paragraphs(doc, "Software systems are increasingly assembled from multiple layers, frameworks, libraries, and external services. This increases the amount of code that must be understood before a developer can determine whether an application is reliable, secure, maintainable, and consistent with its intended architecture. Code review is one of the main practices used to manage this complexity. It can reveal defects that are not visible during ordinary execution, identify design problems, and transfer knowledge between developers. At the same time, review quality depends on reviewer availability, familiarity with the technology, the size of the change, and the clarity of the review process.")
    add_paragraphs(doc, "Static analysis tools provide another source of feedback by applying predefined rules to source code. Research on developer use of static analysis has shown that adoption is affected by false positives, configuration effort, workflow interruption, and the perceived usefulness of findings (Johnson et al., 2013). Modern large language models add a different capability: they can interpret source code in context, explain a potential problem using natural language, and suggest a change that is connected to the surrounding design. Their output can be useful for education, but it is probabilistic and can be incomplete, inconsistent, or wrong. This makes system design, validation, and human review as important as the model call itself.")
    add_paragraphs(doc, "The proposed project, described in the Thesis Proposal Form, is an intelligent code review system for .NET and related source-code projects. The implemented ProvaThesis system extends that idea into a web application. It accepts a compressed source tree, extracts relevant classes, groups them by module, sends one structured review request per module, and presents the result through a dashboard. The design is intentionally project-aware: the prompt contains a project structure, a named module, and the source files belonging to that module. This creates a more controlled review unit than sending an entire project to a model in one request.")
    add_source_note(doc)

    add_subheading(doc, "1.2 Problem statement")
    add_paragraphs(doc, "Student and early-career developers often need feedback on architecture, validation, authentication, security, and code quality before a project is ready for assessment or deployment. Manual review may not be available at the right time, while generic AI chat interfaces require the developer to decide what files to paste, how to frame the request, and how to compare responses across a project. The lack of a structured workflow can make useful feedback difficult to reproduce and difficult to store.")
    add_paragraphs(doc, "The problem addressed by this thesis is therefore both technical and methodological: how can a web application receive a source-code project, reduce it to analyzable modules, request consistent review feedback from a large language model, validate the response, and present the results in a form that is understandable to developers? A second problem is reliability. An external model may be unavailable, exceed a timeout, return an invalid response, or produce a response that does not match the expected schema. A usable system must handle these cases without silently presenting untrusted output as a successful analysis.")
    add_paragraphs(doc, "This problem is especially relevant in educational software development. A student may understand the business goal of a CRUD application but still be uncertain about separation of concerns, authorization boundaries, validation, exception handling, or the implications of storing secrets in configuration. A tool that explains these issues in relation to the student's own project can support reflection between implementation and theory. The tool must nevertheless preserve the student's agency: it should invite inspection of the source and recommendation, not encourage blind acceptance of an automatically generated score.")

    add_subheading(doc, "1.3 Aim of the study")
    add_paragraphs(doc, "The aim of this study is to design and implement an intelligent code review system that uses large language models to provide structured, project-aware feedback on architecture, security, code quality, and development practices. The system is intended for educational use and is designed to help users understand why an issue may matter, not only to label a line of code as wrong.")

    add_subheading(doc, "1.4 Research question and hypotheses")
    add_paragraphs(doc, "The primary research question is: Is it possible to use large language models for code analysis to detect possible errors, security vulnerabilities, and opportunities for better practice in CRUD-oriented software applications?")
    add_paragraphs(doc, "The null hypothesis, H₀, states that using large language models does not significantly improve the detection of errors, security vulnerabilities, or code quality when compared with traditional code review methods. The alternative hypothesis, H₁, states that using large language models significantly improves the detection of errors, security vulnerabilities, and overall code quality when compared with traditional code review methods. The current implementation demonstrates feasibility and defines a review and scoring mechanism, but a statistically controlled comparison is outside the evidence contained in the present repository. The hypotheses are therefore treated as evaluation hypotheses for future testing rather than as claims already proven by the implementation.")

    add_subheading(doc, "1.5 Objectives")
    add_bullets(doc, [
        "Review literature about code review, static analysis, software security, and large language models used with code.",
        "Design a web-based workflow for registration, project upload, indexing, review execution, and result inspection.",
        "Implement an ASP.NET Core backend with authentication, archive extraction, source-code persistence, and analysis orchestration.",
        "Implement an Angular frontend that makes project state, module scores, recommendations, and recent activity understandable to a developer.",
        "Develop a prompt structure that limits each model request to one named module while preserving project context.",
        "Validate and normalize model output so the application can safely store and display structured analysis results.",
        "Provide a controlled fallback mechanism for invalid JSON, missing credentials, timeouts, and other external-model failures.",
        "Define a test and evaluation plan that can compare the system with traditional review methods using a labelled code corpus.",
    ])

    add_subheading(doc, "1.6 Scope and delimitations")
    add_paragraphs(doc, "The implemented system accepts ZIP and RAR archives and currently indexes C#, Java, and TypeScript files. The strongest design focus is the .NET and C# scenario stated in the proposal. The backend extracts classes and interfaces heuristically, assigns module names using naming conventions, and stores source snippets rather than executing or compiling the uploaded project. The AI review evaluates the supplied text and project structure; it does not run tests, invoke a debugger, scan a deployed service, or guarantee that every vulnerability is found.")
    add_paragraphs(doc, "The application includes authentication, project ownership checks on the main project endpoints, metadata editing, deletion, stored analyses, and analytics. It does not include multi-tenant administration, repository webhooks, pull-request integration, source-code patch generation, or an offline local language model. The final thesis should add screenshots of the running UI and measured evaluation results if those are available before submission.")

    add_subheading(doc, "1.7 Expected contribution")
    add_paragraphs(doc, "The practical contribution is a complete prototype that connects source-code ingestion, module extraction, prompt construction, model communication, response validation, persistence, and a user-facing review interface. The methodological contribution is a hybrid approach in which a probabilistic model is wrapped in deterministic controls: input filtering, a fixed schema, scoring constraints, retries, JSON extraction, normalization, and a rule-based fallback. This makes the prototype easier to inspect and gives future experiments a repeatable processing boundary.")

    add_subheading(doc, "1.8 Organization of the thesis")
    add_paragraphs(doc, "Chapter 1 introduces the problem, research question, objectives, scope, and contribution. Chapter 2 reviews code review, static analysis, large language models, secure web development, and the research gap. Chapter 3 explains the applied research and software-development methodology. Chapter 4 presents the system design and architecture. Chapter 5 describes the implementation of the backend, frontend, review pipeline, persistence, and error handling. Chapter 6 reports the available verification evidence, analyses the implementation against the objectives, and defines the missing empirical measurements. Chapter 7 discusses the results, answers the research question within the evidence boundary, and presents conclusions and recommendations. The appendices provide endpoint, data-model, scoring, testing, and screenshot-placement material.")

    # Chapter 2
    add_chapter(doc, "CHAPTER 2: BACKGROUND AND LITERATURE REVIEW")
    add_subheading(doc, "2.1 Code review as a software-engineering practice")
    add_paragraphs(doc, "Code review is a collaborative quality-assurance activity in which a developer's change is examined by one or more reviewers before it becomes part of the maintained system. Modern review is not limited to finding syntax errors. Reviewers consider whether a change fits the architecture, whether it is understandable, whether it creates a security or performance risk, and whether it preserves expected behavior. Bacchelli and Bird (2013) describe modern code review as a process with social and technical outcomes: review can support knowledge sharing and coordination as well as defect detection.")
    add_paragraphs(doc, "A thesis project that automates or assists review must therefore define what its review output means. A score without an explanation is difficult to act on, while a long list of generic suggestions creates noise. ProvaThesis responds by requesting a bounded number of concrete issues, actionable recommendations, good practices, bad practices, architecture observations, and security or performance issues. The frontend then exposes the overall result and allows the user to expand each module for detail.")

    add_subheading(doc, "2.2 Static analysis and its limitations")
    add_paragraphs(doc, "Static analysis examines source code without executing the program. Rule-based analyzers are strong when the property can be expressed precisely, such as an unsafe API call, a naming violation, or an unreachable branch. They are weaker when the useful answer requires an explanation of design intent or a comparison between several files. Developers may also ignore tools when findings are too numerous, too noisy, or disconnected from the workflow (Johnson et al., 2013).")
    add_paragraphs(doc, "The use of an LLM does not replace static analysis. It changes the kind of assistance available. A model can summarize an unfamiliar controller, explain why a repository abstraction is coupled to a service, or propose a more understandable validation path. The model can also hallucinate a defect or miss an issue that a dedicated scanner would detect. A sound architecture therefore treats the model as one evidence source inside a larger review process.")

    add_subheading(doc, "2.3 Large language models and code")
    add_paragraphs(doc, "Large language models trained on text and code can generate, transform, summarize, and reason about programming-language fragments. The GPT-4 report describes strong performance across several reasoning and coding tasks, while CodeGen and related research illustrate the use of large models for program synthesis (OpenAI, 2023; Nijkamp et al., 2022). These capabilities make code explanation and review a plausible application area. However, a model's response is conditional on the prompt, context window, model version, decoding settings, and the quality of the supplied source.")
    add_paragraphs(doc, "The ProvaThesis design uses several controls intended to reduce this uncertainty. The prompt explicitly says that the source is the primary evidence and that the model must not invent files or defects. It asks for one JSON object with a fixed shape and a fixed scoring range. The HTTP request uses deterministic temperature and top-p settings, requests JSON output when supported, and retries once when parsing fails. The server still treats the result as untrusted input and validates the JSON before it becomes a stored project analysis.")

    add_subheading(doc, "2.4 Structured output and reliability")
    add_paragraphs(doc, "Structured output is important because the result is consumed by software rather than read only by a person. A model may wrap JSON in Markdown fences, prefix it with explanatory text, omit a property, use a different case convention, or return malformed syntax. ProvaThesis handles several of these cases by first trying a raw JSON parse, then removing common code fences, then extracting the first balanced JSON object. The resulting object is deserialized into a typed review model and checked for a valid scoring payload.")
    add_paragraphs(doc, "The backend also normalizes values after parsing. Dimension scores are restricted to zero through twenty-five, the overall rating is recomputed as the sum of the four dimensions, and a not-analyzable module receives zero scores with an explanation. When the model call fails, the service creates a controlled error object and the project review service applies a heuristic fallback. These controls do not make the review correct, but they make failure visible and prevent malformed responses from silently breaking the user interface.")

    add_subheading(doc, "2.4.1 Prompt engineering for code review", level=3)
    add_paragraphs(doc, "A prompt for code review has to balance context and focus. If the prompt contains only one method, the model may miss the relationship between a controller, service, repository, and entity. If it contains an entire large project, the model may lose important details, exceed a context limit, or return a generic summary. ProvaThesis uses a middle level of context: the complete project structure is included as orientation, while the source evidence is limited to one derived module. This choice follows the proposal's observation that large projects should be broken into independently analyzable components.")
    add_paragraphs(doc, "The review rules also constrain the style of feedback. The model is asked to give one to three concrete issues only when they are supported by the supplied source, one to two actionable recommendations, and an explicit not-analyzable result for DTO-only or empty modules. It is told not to mention the AI, prompt, JSON, or system failure in review text. These instructions are important for user trust: a developer should see an explanation about their source code rather than an explanation about the mechanics of the model call.")
    add_paragraphs(doc, "Prompt versioning is not yet persisted by the implementation. For a research instrument, the prompt template should have a version identifier, and every review record should store that identifier along with the model name and generation settings. Without this information, two analyses performed months apart may appear comparable even though the model or prompt changed. Future experiments should freeze the prompt and configuration for each experimental condition.")

    add_subheading(doc, "2.5 Secure web applications and .NET architecture")
    add_paragraphs(doc, "The proposed system handles uploaded source code, user credentials, bearer tokens, and an external AI service key. These resources create security responsibilities that are independent of the model's ability to identify vulnerabilities in uploaded code. The application therefore needs input validation, ownership checks, secret management, safe archive extraction, authentication, authorization, bounded request sizes, and clear privacy guidance. Microsoft (n.d.-a) recommends treating security as a cross-cutting concern in .NET applications rather than as a final checklist item.")
    add_paragraphs(doc, "The implementation follows a layered structure: controllers expose HTTP endpoints, services coordinate use cases, repositories isolate data access, entities represent persisted state, and small interfaces support dependency injection. This arrangement reflects common separation-of-concerns principles discussed in Clean Code and refactoring literature (Fowler & Beck, 2018; Martin, 2008). It also gives the review prompt a meaningful architecture to inspect: controller, service, repository, entity, DTO, and other modules can be distinguished during indexing.")

    add_subheading(doc, "2.5.1 Security boundaries of an AI-assisted reviewer", level=3)
    add_paragraphs(doc, "An AI-assisted reviewer has two different security boundaries. The first is the security of the reviewer application itself: an attacker could upload a malicious archive, attempt to access another user's project, steal a token, or cause the service to spend resources on oversized or repeated requests. The second is the security of the code being reviewed: the model may identify a hard-coded secret, insecure validation, weak authorization, or an injection risk, but the review output cannot be assumed to be complete. Keeping these boundaries separate prevents an optimistic code-review score from being confused with a security certification of the platform.")
    add_paragraphs(doc, "The application also creates a prompt-injection consideration. Uploaded source code can contain comments or strings that instruct a model to ignore the review rules. The system prompt and review rules reduce this risk, but they do not eliminate it. A future version should delimit source content clearly, treat it as untrusted data, add prompt-injection test cases, and consider an analysis mode that uses static facts and a constrained tool protocol rather than relying entirely on free-form model interpretation.")

    add_subheading(doc, "2.6 Research gap")
    add_paragraphs(doc, "The proposal identifies a gap between general-purpose AI assistants and a structured code-review workflow tailored to .NET projects. Existing static analyzers can provide precise findings but may not explain them in a way that supports learning. General AI assistants can explain code but are not automatically connected to project upload, file grouping, scoring, persistence, and result history. ProvaThesis addresses this gap at prototype level by combining the two concerns in one application boundary.")
    add_paragraphs(doc, "The gap also concerns evaluation. It is not enough to show that a model produces plausible review text. A research evaluation must define a corpus, a ground-truth label set, a comparison baseline, a scoring method, and an assessment of false positives and false negatives. The current repository defines the application mechanism but does not include such a labelled corpus. Chapter 3 therefore treats evaluation as a planned experimental phase and Chapter 6 reports only the implementation evidence that is actually available.")

    add_subheading(doc, "2.7 Conceptual framework")
    add_paragraphs(doc, "The conceptual framework of the system has four layers. First, a source-code ingestion layer receives an archive and selects analyzable files. Second, a context-construction layer organizes classes into modules and creates a prompt that includes project structure and module-specific source. Third, an assessment layer combines external LLM feedback with deterministic validation, normalization, scoring, and fallback behavior. Fourth, a presentation and persistence layer stores the final JSON and exposes it through the Angular user interface. The framework links the research question to measurable artifacts: ingestion success, analyzable snippets, valid review responses, stable scores, and user-understandable recommendations.")

    # Chapter 3
    add_chapter(doc, "CHAPTER 3: RESEARCH METHODOLOGY")
    add_subheading(doc, "3.1 Research design")
    add_paragraphs(doc, "This study adopts an applied research design with empirical and experimental elements, consistent with the Thesis Proposal Form. It is applied because the primary outcome is a working mechanism rather than a purely theoretical model. It is empirical because the system is examined through observable implementation artifacts, source-code behavior, build output, and defined test cases. It is experimental in the planned evaluation phase because the review system can be compared with a traditional baseline on a controlled set of code samples.")
    add_paragraphs(doc, "The unit of analysis is a software module extracted from an uploaded project. A module is represented by a group of source snippets sharing a derived module name. This unit is small enough for an LLM prompt and large enough to preserve related classes. The project-level score is computed from module-level scores. This design creates a traceable relationship between a source group, a prompt, a structured response, a stored analysis, and a displayed result.")

    add_subheading(doc, "3.2 Software-development approach")
    add_paragraphs(doc, "The implementation follows an incremental prototype approach. The backend and frontend are separated into projects and communicate through REST-style HTTP endpoints. The backend was organized around independently testable services for authentication, project upload, archive extraction, class extraction, prompt construction, AI communication, and project review. The frontend was organized around standalone Angular components, route guards, services, data models, and shared presentation components.")
    add_paragraphs(doc, "The repository snapshot contains 40 C# files, 33 TypeScript files, 17 HTML templates, and 17 CSS files when generated, vendor, and Git directories are excluded. The measured counts are a descriptive inventory rather than a quality score. They show that the system is more than a single demonstration page, while the architecture and test evidence are still needed to determine maintainability.")

    add_subheading(doc, "3.3 Requirements analysis")
    add_table(doc, "Functional requirements derived from the proposal and implementation", ["ID", "Requirement", "Implementation evidence"], [
        ("FR1", "A user can create an account and sign in.", "AuthController, AuthService, BCrypt password hashing, JWT response, Angular auth pages."),
        ("FR2", "A user can upload a project archive.", "ProjectsController upload endpoint, ZIP/RAR extraction, size limit, Angular drop zone."),
        ("FR3", "Relevant source files are indexed into modules.", "Allowed extensions, class extraction, module naming, ProjectSnippet persistence."),
        ("FR4", "A user can inspect project metadata and snippets.", "Project list/detail endpoints and Project Details page."),
        ("FR5", "A user can run an AI-assisted review.", "Review endpoint, prompt builder, OpenRouter HTTP client, review orchestration."),
        ("FR6", "Review results are displayed by dimension and module.", "AnalysisCard, ScoreCard, ModuleCard, normalized analysis model."),
        ("FR7", "A user can retrieve prior analysis and analytics.", "Stored ProjectAnalysis JSON, analysis endpoint, dashboard and analytics pages."),
        ("FR8", "The system continues in a controlled way when AI output fails.", "Retry, JSON parsing, normalization, and rule-based fallback."),
    ], widths=[0.45, 2.35, 3.55])
    add_table(doc, "Non-functional requirements", ["ID", "Concern", "Design response"], [
        ("NFR1", "Security", "JWT authentication, ownership checks, password hashing, bounded uploads, secret configuration."),
        ("NFR2", "Reliability", "Cancellation tokens, timeouts, retry-on-invalid-JSON, controlled fallback, error messages."),
        ("NFR3", "Maintainability", "Dependency injection, interfaces, layered services, typed DTOs, small frontend services."),
        ("NFR4", "Usability", "Dashboard workflow, clear statuses, module expansion, recommendations, light/dark theme."),
        ("NFR5", "Traceability", "Stored analysis JSON, timestamps, project and module identifiers, source inventory."),
        ("NFR6", "Privacy", "Educational-use guidance and explicit warning not to submit credentials or real confidential code."),
    ], widths=[0.45, 1.5, 4.4])

    add_subheading(doc, "3.3.1 Operational definitions and variables", level=3)
    add_paragraphs(doc, "The independent variable in the planned comparison is the review condition: traditional review, a rule-based analyzer, ProvaThesis with an LLM, or a hybrid condition if more than one tool is included. The dependent variables are detection precision, detection recall, F1 score, severity agreement, response latency, fallback rate, and reviewer-rated clarity. The module is the unit of measurement, while project size, language, defect category, and model configuration are potential control variables.")
    add_paragraphs(doc, "For this thesis, a true positive is a review finding that matches a pre-labelled issue under a matching rule defined before evaluation. A false positive is a finding with no supporting label or source evidence, and a false negative is a labelled issue that the system does not report. A recommendation is actionable when a reviewer can identify a concrete next step from the text. These definitions should be recorded in the final evaluation protocol so that a plausible but vague response is not counted as a successful detection.")

    add_subheading(doc, "3.4 Data collection")
    add_paragraphs(doc, "The study uses three sources of evidence. The first is secondary data from the literature and technical documentation identified in the proposal. The second is the ProvaThesis implementation source tree, which is inspected to establish the actual architecture and behavior. The third is the set of execution and verification artifacts produced during development, including backend build output and frontend build output. No personal dataset or production codebase is included in the current repository snapshot.")
    add_paragraphs(doc, "For the planned comparative experiment, a labelled corpus should contain small and medium .NET projects or isolated modules with known defects, security weaknesses, design issues, and clean examples. Each finding should have a reference label, severity, category, and explanation written before running the systems. The same corpus should be submitted to the proposed system and the baseline tool under equivalent conditions. The present thesis does not fabricate those measurements; it specifies the protocol so they can be added when the corpus and execution logs are available.")

    add_subheading(doc, "3.4.1 Experimental procedure")
    add_paragraphs(doc, "A repeatable experiment should begin by freezing the corpus and calculating its descriptive statistics: number of projects, modules, files, lines of code, languages, and labelled findings by category. The baseline should then be configured using documented defaults. ProvaThesis should be configured with a fixed prompt version, model, temperature, timeout, and retry policy. Each system should process the same input without access to the other system's output. The raw output, execution time, failures, and human adjudication decisions should be stored in a separate results file.")
    add_paragraphs(doc, "Two reviewers should independently map system findings to labels when possible. Disagreements should be discussed using the original source and a predefined matching rule, with an adjudicated decision recorded separately from the initial decisions. If the sample is large enough, confidence intervals or statistical tests can be reported. If the sample is small, the thesis should report descriptive results and explain the uncertainty rather than presenting a percentage with unjustified precision.")

    add_subheading(doc, "3.5 Evaluation measures")
    add_paragraphs(doc, "The system can be evaluated at three levels. At the ingestion level, the measures are archive acceptance rate, relevant-file extraction rate, class extraction precision, and module grouping accuracy. At the review level, the measures are valid JSON rate, response completion rate, latency, retry rate, fallback rate, and the proportion of actionable recommendations. At the finding level, the measures are precision, recall, F1 score, false-positive rate, severity agreement, and reviewer-rated clarity. A separate usability questionnaire can measure whether students understand the reason and recommended action for a finding.")
    add_paragraphs(doc, "The project-level score in the application is a presentation metric, not a scientific accuracy metric. Each analyzable module receives four category scores from zero to twenty-five. Its overall rating is the sum of the categories, and the project score is the rounded average of module ratings. This score can support prioritization inside the UI, but it must not be interpreted as the probability that a project is secure or production-ready.")

    add_subheading(doc, "3.5.1 Validity and reliability")
    add_paragraphs(doc, "Construct validity is threatened if the evaluation measures only whether the UI displays a number. The study should instead measure whether findings match known issues and whether users can understand the recommended action. Internal validity is threatened by changing models, prompts, or temperatures between conditions. External validity is threatened by using only one student's project or only one framework pattern. Reliability is threatened by inconsistent human labelling. These threats can be reduced through a frozen configuration, diverse projects, documented matching rules, and independent review.")
    add_paragraphs(doc, "The application itself also needs operational reliability measures. A valid JSON response is not equivalent to a correct review, but an invalid response is a clear integration failure. Recording valid response rate, retry rate, fallback rate, and latency helps separate provider reliability from review quality. This separation is necessary because a system may have strong findings when it responds but poor usability if it fails frequently or takes too long.")

    add_subheading(doc, "3.6 Ethical and privacy considerations")
    add_paragraphs(doc, "The proposal states that users should not submit credentials or confidential production code to a public LLM. This requirement is central to the system's ethical boundary. Source code can contain API keys, connection strings, personal data, proprietary algorithms, and security-sensitive information. The application should therefore be used with educational projects or sanitized samples unless an institution-approved private model and data-processing agreement are in place.")
    add_paragraphs(doc, "AI-generated findings may be incorrect or incomplete. The user must remain responsible for confirming a finding, testing a change, and deciding whether a recommendation is appropriate. The thesis also treats the project score as advice rather than a certification. This position is consistent with academic integrity: AI assistance can support analysis, but it cannot replace the student's understanding, authorship, or responsibility for the final work.")
    add_paragraphs(doc, "The project also raises a question of consent and retention. A user should know what source material is sent to an external provider, how long the system keeps snippets and analysis JSON, and who can view the result. The current prototype stores snippets and analyses for the owning account but does not implement a retention policy or a consent screen. A responsible deployment should document the provider's processing terms, minimize stored content, provide deletion, and make the use of external processing visible before upload. These requirements are part of the system's design scope even when they are not all implemented in the current code.")

    add_subheading(doc, "3.7 Methodological limitations")
    add_bullets(doc, [
        "The current repository does not include a labelled benchmark corpus or an executed comparison with a traditional static analyzer.",
        "The external model and model version may change, and the OpenRouter API key is not present in the repository.",
        "The class extractor uses regular expressions and balanced-brace heuristics rather than a full language parser.",
        "The system reviews source text but does not execute uploaded applications or confirm runtime exploitability.",
        "The frontend production build could not complete in the offline environment because Angular attempted to retrieve Google Fonts during build.",
        "The thesis describes the source snapshot available for review; future commits may alter behavior, dependencies, or security configuration.",
    ])

    # Chapter 4
    add_chapter(doc, "CHAPTER 4: SYSTEM DESIGN AND ARCHITECTURE")
    add_subheading(doc, "4.1 Architectural overview")
    add_paragraphs(doc, "ProvaThesis is a two-application web system. The Angular frontend manages navigation, forms, authentication state, project presentation, analysis visualization, and analytics. The ASP.NET Core backend exposes authenticated HTTP endpoints and coordinates persistence, archive processing, module extraction, prompt construction, external AI communication, and review normalization. SQL Server stores users, projects, snippets, and analysis JSON. OpenRouter is used as the external model gateway configured by the backend.")
    add_figure_placeholder(doc, "High-level ProvaThesis architecture", "Insert a diagram showing Angular UI, ASP.NET Core API, SQL Server, file-processing services, and OpenRouter.", height=2.0)
    add_paragraphs(doc, "The architectural boundary is intentionally explicit. The frontend does not call the model provider directly and does not receive source snippets from a third-party service without the backend first controlling the request. The backend owns authentication, project ownership, persistence, and the review contract. This reduces duplicated policy logic in the browser and gives the application one place to apply request limits, logging, and failure handling.")

    add_subheading(doc, "4.2 Technology stack")
    add_table(doc, "Technology stack and responsibility", ["Layer", "Technology", "Role in the system"], [
        ("Frontend", "Angular 21, TypeScript, RxJS", "Standalone components, routing, forms, HTTP calls, stateful project and analysis views."),
        ("Presentation", "HTML and custom CSS", "Responsive layout, theme tokens, cards, score visualizations, upload area, and accessible focus states."),
        ("Backend", "ASP.NET Core on .NET 10", "REST endpoints, dependency injection, authentication middleware, review orchestration."),
        ("Data access", "Entity Framework Core 10", "SQL Server mapping, migrations, repositories, relationship configuration."),
        ("Database", "SQL Server", "Users, projects, snippets, and stored analyses."),
        ("Archive processing", "System.IO.Compression and SharpCompress", "ZIP and RAR extraction with destination-path checks."),
        ("External AI", "OpenRouter-compatible chat completion API", "Module-level JSON code-review generation."),
        ("Authentication", "BCrypt and JWT Bearer", "Password hashing and signed access tokens."),
    ], widths=[1.1, 2.0, 3.25])
    add_paragraphs(doc, "The stack was selected to match the proposal's .NET focus while keeping the browser experience accessible through standard web technologies. Angular provides a structured component and routing model for the multi-page workflow, while ASP.NET Core provides integrated middleware, dependency injection, authentication, and API conventions. Entity Framework Core reduces the amount of hand-written database plumbing and makes the relationship between entities and migrations visible in the source. The external provider is kept behind an interface so a different gateway or local model can be introduced later.")

    add_subheading(doc, "4.3 Frontend architecture")
    add_paragraphs(doc, "The frontend uses Angular standalone components. The route configuration separates public authentication pages from an authenticated dashboard layout. The guest guard redirects signed-in users away from login and registration, while the auth guard redirects unauthenticated users to login. The shared dashboard layout contains the navigation bar, sidebar, router outlet, and footer. This means individual pages focus on their own data and user actions rather than reproducing the shell.")
    add_paragraphs(doc, "Services encapsulate browser-to-API communication. AuthService stores a short session object in localStorage, checks token expiry, and maps authentication responses to the frontend User model. ProjectService uses a BehaviorSubject as a lightweight cache and maps API records to the UI model. AnalysisService loads or runs analysis, converts the response into a typed StoredProjectAnalysis object, and computes analytics summaries. The HTTP interceptor attaches a bearer token to protected requests without attaching it to login or registration calls.")

    add_subheading(doc, "4.4 Backend layering")
    add_paragraphs(doc, "Controllers define the HTTP surface. AuthController handles registration, login, and the current-user endpoint. ProjectsController handles project listing, details, updates, upload, deletion, snippet retrieval, analysis retrieval, and project review. ReviewController exposes an additional project-name review route. Services implement use cases and external integration. Repositories use Entity Framework Core queries and keep persistence concerns out of controllers. Interfaces in the Services.Abstractions and Repositories namespaces support dependency injection and make the application structure explicit.")
    add_paragraphs(doc, "Program.cs registers controllers, Swagger, JWT bearer authentication, authorization, CORS, the SQL Server DbContext, a named OpenRouter HttpClient, repositories, upload and extraction services, the prompt builder, AI review service, and project review service. In development, migrations are applied at startup and Swagger is enabled. In non-development environments, HTTPS redirection is enabled instead. Upload size is bounded at 200 MB to reduce an obvious denial-of-service risk from unrestricted multipart requests.")

    add_subheading(doc, "4.4.1 Request lifecycle")
    add_paragraphs(doc, "A protected request follows a predictable lifecycle. The browser reads the stored session and the interceptor adds a bearer token. ASP.NET Core validates the token before the controller executes. The controller obtains the current user ID from the NameIdentifier or sub claim and passes it to a scoped service or repository method. The repository performs an ownership-aware query. The service executes the use case, persists the result if necessary, and returns a typed response or controlled status code. This lifecycle reduces the chance that a controller accidentally trusts a project ID supplied by the browser without checking its owner.")
    add_paragraphs(doc, "The review request adds two asynchronous boundaries: the project database query and the external model call. Cancellation tokens are passed through both boundaries. The frontend allows five minutes for an analysis request, while the named backend client uses a configured timeout. These values recognize that an analysis may contain several sequential model calls. A future implementation could process independent modules concurrently, but it would need provider rate-limit handling, concurrency limits, and a deterministic ordering strategy before that change would be safe.")

    add_subheading(doc, "4.5 Data model")
    add_paragraphs(doc, "The persistence model contains four principal entities. User stores identity and password-hash data. Project belongs to a user and stores metadata, status, creation time, and last analysis time. ProjectSnippet belongs to a project and stores a module name, file group name, source text, and creation time. ProjectAnalysis belongs to a project and stores the overall score, the serialized final review, and its creation time. User-to-Project is restricted on deletion, while Project-to-Snippet and Project-to-Analysis cascade when a project is removed.")
    add_figure_placeholder(doc, "Entity relationship diagram", "Insert a database diagram showing User, Project, ProjectSnippet, and ProjectAnalysis relationships.", height=1.7)
    add_table(doc, "Persisted entities", ["Entity", "Important fields", "Relationship and purpose"], [
        ("User", "Id, FullName, Email, PasswordHash, Role, LastLoginAt", "One user owns many projects; email is unique."),
        ("Project", "Id, UserId, ProjectName, Language, Status, LastAnalyzedAt", "Root aggregate for uploaded source and reviews."),
        ("ProjectSnippet", "ProjectId, ModuleName, FileGroupName, SnippetContent", "Stores analyzable source fragments grouped by module."),
        ("ProjectAnalysis", "ProjectId, OverallScore, AnalysisJson, CreatedAt", "Stores the latest and historical project-level review outputs."),
    ], widths=[1.3, 2.55, 2.5])

    add_subheading(doc, "4.6 Upload and indexing pipeline")
    add_paragraphs(doc, "The upload process begins in the Angular Create Project page. The user selects a ZIP or RAR archive, optionally enters a name, description, and language, and submits a multipart form. The backend rejects an empty file and unsupported extension. It creates a unique temporary directory, writes the archive there, extracts it, walks the resulting tree, skips common generated or vendor directories, and accepts only C#, Java, and TypeScript files.")
    add_figure_placeholder(doc, "Project upload and indexing pipeline", "Insert a flow diagram: upload, validate, extract, ignore generated folders, classify extensions, extract types, group modules, persist snippets.", height=2.0)
    add_paragraphs(doc, "For each accepted file, the ClassSnippetExtractor searches for class, interface, or record declarations appropriate to the extension, locates the balanced body range, and returns a full type snippet. Partial declarations with the same class name are merged. If no declaration can be extracted, the service stores the entire file using the file name as a fallback class. Module names are derived by removing interface markers and common suffixes such as Controller, Service, Repository, Entity, and DTO. This heuristic is practical for the supported project conventions but is not a substitute for a language parser.")
    add_paragraphs(doc, "Archive extraction checks that each destination path remains under the intended temporary directory before writing. The temporary tree is deleted in a finally block after processing. These controls limit path traversal and reduce the chance that a source archive becomes a permanent file-storage mechanism. The archive itself is not saved as a user-downloadable object; the durable representation is the project metadata and extracted snippets in the database.")

    add_subheading(doc, "4.7 Prompt construction")
    add_paragraphs(doc, "The prompt builder receives the project structure, module name, and module snippets. It tells the model to act as a senior software engineer reviewing a .NET Web API project and to use the supplied source as primary evidence. The prompt asks the model to consider architecture, security, code quality, best practices, .NET layering, validation, authentication, authorization, secrets, EF Core, dependency injection, logging, asynchronous usage, error handling, and maintainability where relevant.")
    add_paragraphs(doc, "The response contract has explicit fields for analyzability, deduction lists, four scores, good and bad practices, recommendations, architecture analysis, security issues, performance issues, structure rating, overall rating, and summary. The scoring rule states that each category is zero to twenty-five and that the overall rating is the sum. This contract is both a prompt-engineering technique and an application integration contract.")
    add_figure_placeholder(doc, "Module review prompt and JSON contract", "Insert a code screenshot of PromptBuilderService and a shortened JSON response schema.", height=1.7)

    add_subheading(doc, "4.8 Review orchestration and scoring")
    add_paragraphs(doc, "ProjectReviewService loads a project by authenticated user and retrieves its snippets. It builds a project structure and groups snippets by module. Modules are reviewed sequentially. For each group, the service builds a prompt, calls AiReviewService, validates the returned JSON, normalizes the review, and appends it to the project result. If parsing fails or a module review throws an exception, the service creates a rule-based fallback review and continues with the remaining modules. This per-module isolation means one failed external request does not necessarily discard every other module result.")
    add_paragraphs(doc, "For analyzable modules, the four category scores are clamped to five through twenty-five after a successful response, or to a smaller controlled range for a failure fallback. The overall rating is recomputed from the category scores. The structure rating is derived from architecture and code quality. For a non-analyzable DTO-only or empty module, all scores are zero and the reason is preserved. At project level, the overall score is the rounded average of module overall ratings and the serialized ProjectFinalReview is persisted in ProjectAnalysis.")
    add_table(doc, "Review scoring rubric implemented by the backend", ["Dimension", "Range", "Interpretation"], [
        ("Architecture", "0–25", "Layering, separation of concerns, and coupling."),
        ("Security", "0–25", "Authentication, authorization, validation, secrets, and security risks."),
        ("Code quality", "0–25", "Readability, maintainability, complexity, and implementation clarity."),
        ("Best practices", "0–25", "Dependency injection, logging, async usage, and technology conventions."),
        ("Overall module rating", "0–100", "Sum of the four dimension scores."),
        ("Overall project score", "0–100", "Rounded average of module ratings."),
    ], widths=[1.55, 1.0, 3.8])

    add_subheading(doc, "4.8.1 Design trade-offs in scoring")
    add_paragraphs(doc, "The scoring model chooses simplicity and explainability over statistical calibration. Four equally weighted dimensions are easy to present and easy to recompute. A deduction list gives the model a way to identify why a category may be lower, while the server remains responsible for the final arithmetic. This prevents a model from returning an overall value that disagrees with the displayed categories. The trade-off is that the dimensions may not be equally important for every project, and the score is not calibrated against expert judgments.")
    add_paragraphs(doc, "The model also distinguishes a module that is not analyzable from a module that received a low score. A small DTO may not contain enough evidence for a meaningful architecture or security assessment, so zero means not assessed rather than necessarily poor. The frontend displays a Not analyzable badge and retains the reason. This distinction should also be preserved in future aggregate calculations, because averaging zero for unassessed modules can artificially reduce a project's score.")

    add_subheading(doc, "4.9 Security and privacy design")
    add_paragraphs(doc, "Registration validates the basic request shape and stores a BCrypt password hash rather than a clear-text password. Login normalizes the email, verifies the hash, and returns a signed JWT containing identity, email, and role claims. The backend validates issuer, audience, lifetime, and signing key. Protected project endpoints derive the user ID from the token and use user-scoped repository queries for the main project workflow.")
    add_paragraphs(doc, "The implementation contains two important production considerations. First, appsettings.json contains a development placeholder JWT key and an empty OpenRouter API key. The key must be replaced with a long random secret supplied through user secrets or environment configuration before deployment. Second, the project-name ReviewController route looks up a project by name without applying the current user ID. It is not used by the main Angular flow, but it should be removed or changed to a user-scoped route before production so an authenticated user cannot request analysis of another user's project by guessing its name.")
    add_paragraphs(doc, "The ethical privacy control is primarily procedural rather than cryptographic: the interface and thesis must tell users not to upload real credentials or confidential projects. A future version should add secret redaction before prompt construction, encryption at rest, configurable data retention, and a self-hosted or institution-approved model option.")

    add_subheading(doc, "4.10 API surface")
    add_table(doc, "Main HTTP endpoints", ["Method", "Route", "Purpose"], [
        ("POST", "/api/auth/register", "Create a user account and return a JWT session."),
        ("POST", "/api/auth/login", "Authenticate a user and return a JWT session."),
        ("GET", "/api/auth/me", "Return the current authenticated user."),
        ("GET", "/api/projects", "List projects owned by the current user."),
        ("POST", "/api/projects/upload", "Upload and index a ZIP or RAR archive."),
        ("GET", "/api/projects/{id}", "Return project details and snippet summaries."),
        ("PUT", "/api/projects/{id}", "Update project name, description, or language."),
        ("DELETE", "/api/projects/{id}", "Delete a project and cascading children."),
        ("GET", "/api/projects/{id}/snippets", "Return indexed snippets for an owned project."),
        ("POST", "/api/projects/{id}/review", "Run the module-level review pipeline."),
        ("GET", "/api/projects/{id}/analysis", "Return the stored analysis JSON."),
    ], widths=[0.7, 2.25, 3.4])

    add_subheading(doc, "4.11 Alternative design choices")
    add_paragraphs(doc, "Several alternative designs were considered implicitly by the implemented structure. The frontend could call the model provider directly, but that would expose a provider key and duplicate validation logic in the browser. The implementation instead keeps the provider call in the backend. The system could store the uploaded archive, but it stores extracted snippets because the review needs text and the temporary archive can contain unnecessary or unsafe files. The system could send the entire project in one request, but module-level review reduces context size and produces a clearer relationship between evidence and result.")
    add_paragraphs(doc, "The review service could stop at the first AI error, but it continues across modules and creates a controlled fallback. This is useful for an educational dashboard because the user receives partial information and can see that the result has limitations. The trade-off is that the final score may combine model-reviewed and heuristic-reviewed modules. That combination should be displayed explicitly in a future status field so that users understand the provenance of every score.")
    add_paragraphs(doc, "A queue-based architecture would be more suitable for large projects or multiple users. In the current prototype, the HTTP request waits while modules are reviewed sequentially. This keeps the implementation understandable and makes the result immediate for small projects, but it creates a long-running request and limits throughput. A future background-job design could create a ReviewRun entity, stream progress to the frontend, and retry provider failures independently without holding the browser request open.")

    # Chapter 5
    add_chapter(doc, "CHAPTER 5: IMPLEMENTATION")
    add_subheading(doc, "5.1 Project setup and configuration")
    add_paragraphs(doc, "The backend project targets .NET 10 and uses ASP.NET Core's Web SDK. Package references include Entity Framework Core and SQL Server support, JWT bearer authentication, OpenAPI and Swagger, BCrypt.Net-Next, and SharpCompress. The frontend package configuration uses Angular 21, TypeScript, RxJS, Tailwind's PostCSS integration, PrimeNG dependencies, and custom application CSS. The actual components inspected in the repository rely mainly on custom CSS and Angular templates, which keeps the visual language consistent across pages.")
    add_paragraphs(doc, "Environment configuration separates development and production API base URLs. Development points the Angular app to http://localhost:5216/api, while production uses a relative /api path. The backend uses a SQL Server connection string and reads JWT and OpenRouter settings from configuration. This separation is appropriate for local development, but deployment documentation should specify how secrets, database connection strings, and CORS origins are injected without committing them to appsettings.json.")

    add_subheading(doc, "5.2 Authentication implementation")
    add_paragraphs(doc, "The registration page collects full name, email, and password and enforces basic client-side completeness and a six-character minimum. The backend applies data annotations, normalizes email addresses, checks uniqueness, hashes the password using BCrypt, assigns the User role, and creates a JWT response. The login page submits the email and password, while AuthService stores the access token, expiration time, and a mapped user object in localStorage. The application treats the local session as invalid when the stored expiry has passed.")
    add_paragraphs(doc, "The auth interceptor reads the same session key and adds an Authorization header to protected requests. It deliberately skips login and registration. The route guards use the service's isLoggedIn method to protect the dashboard and prevent an existing session from returning to the public auth pages. The implementation is simple and appropriate for a prototype, but a production version should consider refresh tokens, storage hardening, CSRF strategy for cookie alternatives, account lockout, password policy, and centralized logout on token rejection.")
    add_figure_placeholder(doc, "Authentication user interface", "Captured from the running frontend without personal test data.", height=1.7)
    add_figure_placeholder(doc, "Registration user interface", "Captured from the running frontend without personal test data.", height=1.7)

    add_subheading(doc, "5.3 Project lifecycle implementation")
    add_paragraphs(doc, "The project lifecycle begins with the New Project page. The user enters a project name, optional description, and primary language and chooses an archive by browsing or drag-and-drop. The component accepts only .zip and .rar names and automatically suggests a project name from the archive when the name is empty. On success, the UI navigates to the project detail route. The Projects page lists project metadata, snippet count, language, status, and edit/delete actions. Deletion uses a confirmation dialog before calling the backend.")
    add_paragraphs(doc, "The project detail page loads project metadata and any previously stored analysis in parallel. It shows language and status badges, creation and last-analysis dates, the indexed snippet list, and a Run AI analysis action. During analysis, the project is shown as Processing. When the response succeeds, the result is displayed and the project becomes Analyzed with its latest score and timestamp. When the request fails, the error is shown and the project returns to Uploaded.")
    add_figure_placeholder(doc, "Project upload interface", "Insert a screenshot showing the project metadata form and ZIP/RAR drop zone.", height=1.8)

    add_subheading(doc, "5.4 Archive extraction and source filtering")
    add_paragraphs(doc, "ArchiveExtractionService handles ZIP asynchronously using System.IO.Compression and handles RAR through SharpCompress. Both paths compute a full destination path and verify that it remains below the destination root. ProjectUploadService ignores bin, obj, node_modules, .git, and .vs directories so generated output and repository metadata do not dominate the model context. It also limits analyzable extensions to .cs, .java, and .ts. The extracted tree is temporary and is removed after the indexing operation.")
    add_paragraphs(doc, "The source filter serves two purposes. It reduces cost and context length by removing files that are normally not part of application logic, and it reduces the chance that generated code or third-party packages influence the review. The trade-off is that configuration files, SQL scripts, templates, tests, and other non-code artifacts are not included in the current snippet set. Future versions can add configurable inclusion rules and a redaction stage for secrets and personal information.")

    add_subheading(doc, "5.5 Class extraction and module naming")
    add_paragraphs(doc, "ClassSnippetExtractor identifies class, interface, and record declarations using generated regular expressions for C#, Java, and TypeScript. It locates the corresponding body by balancing braces while skipping strings and comments. The extractor returns the complete declaration range. If a class is declared in parts, the ranges are merged. FileClassificationService and ClassSnippetExtractor both use naming conventions to derive a module name, for example UserController becomes User and IMovieService becomes Movie.")
    add_paragraphs(doc, "This approach is intentionally lightweight. It avoids adding compiler dependencies and keeps the prototype able to process multiple languages with one service. It may fail on complex language constructs, unusual formatting, nested declarations, strings containing unmatched brace characters, or syntax that differs from the supported patterns. The thesis treats this as a known boundary and recommends parser-based extraction for a production version.")

    add_subheading(doc, "5.6 Prompt and external-model integration")
    add_paragraphs(doc, "AiReviewService uses a named HttpClient configured with the OpenRouter base URL. It sends a chat-completion request containing a system instruction and the module-specific prompt. The request uses a configured model name, a 60-second default timeout clamped by Program.cs, deterministic sampling parameters, and a JSON response format when the provider supports it. The API key is read from configuration or the OPENROUTER_API_KEY environment variable.")
    add_paragraphs(doc, "The service allows two attempts. It logs a bounded copy of the raw or cleaned response for diagnostics, parses valid JSON, and returns a normalized JSON string. If a request times out or fails, or if the response cannot be parsed, the service waits 250 milliseconds and retries once. After the final failure, it returns a controlled JSON object with conservative scores and an explanation. ProjectReviewService then validates that object as a ModuleReview and persists the final project review.")
    add_figure_placeholder(doc, "AI review lifecycle", "Insert a sequence diagram showing prompt construction, OpenRouter request, JSON validation, retry, fallback, persistence, and UI display.", height=2.0)

    add_subheading(doc, "5.7 Review result model and frontend rendering")
    add_paragraphs(doc, "The frontend analysis model mirrors the backend JSON shape and accepts both camelCase and PascalCase property names. It verifies the project name, overall score, and module array before returning an analysis object. Missing or invalid arrays become empty arrays, number values fall back to zero, and architecture analysis fields default to empty strings. This defensive mapping makes the UI tolerant of small serialization differences while still rejecting an unusable root response.")
    add_paragraphs(doc, "AnalysisCard computes average dimension scores across modules and collects unique recommendations. ScoreCard presents each dimension with a percentage and progress bar. ModuleCard shows the module name and overall rating, then expands to show the summary, structure rating, dimension average, architecture analysis, deductions, good practices, bad practices, security issues, performance issues, and recommendations. The interface therefore exposes both a compact overview and the evidence needed to understand a score.")
    add_figure_placeholder(doc, "Project analysis results interface", "Insert a screenshot of the analysis card, dimension scores, and an expanded module review.", height=2.1)

    add_subheading(doc, "5.8 Dashboard and analytics")
    add_paragraphs(doc, "The dashboard greets the signed-in user, shows counts for projects, analyzed projects, average score, and pending work, and lists recent projects and activity. The analytics page exposes the same core counts, a completion rate, a score trend constructed from the latest six analyses, and a recent-activity table. The profile page presents the current account and a summary of project statistics. Light and dark themes are managed by ThemeService and stored in localStorage.")
    add_figure_placeholder(doc, "Dashboard and analytics interface", "Insert screenshots of the dashboard and analytics pages using a sanitized test account.", height=1.8)

    add_subheading(doc, "5.9 Failure handling and observability")
    add_paragraphs(doc, "Failure handling is distributed across the stack. The frontend applies request timeouts and converts HTTP failures into user-facing messages. The backend validates input and returns BadRequest, Unauthorized, Conflict, NotFound, or a controlled 500 response where appropriate. Services accept cancellation tokens so an abandoned request can stop extraction or review work. Logging records module names, snippet counts, review success, invalid JSON, retries, and unexpected exceptions while truncating large model outputs.")
    add_paragraphs(doc, "A key design choice is to continue across modules. If one module cannot be reviewed, the user still receives a project result containing a controlled fallback entry for that module. The UI can display this as a review with limitations instead of presenting an empty screen. This is preferable for a teaching tool, but a future release should make fallback usage visible as a first-class status and should store provider latency, retry count, and model identifier for reproducibility.")

    add_subheading(doc, "5.10 Traceability from source to recommendation")
    add_paragraphs(doc, "Traceability is created through the sequence of project ID, snippet ID, module name, prompt input, module review, and ProjectAnalysis record. The current response exposes the module name and the UI lists indexed snippets, so a user can see the relationship between a project structure and a module-level result. The system does not yet attach a finding to an exact line range or a source-file path inside the JSON contract. As a result, the recommendation is explainable at module level but not yet a code-review comment that can be placed on a precise line.")
    add_paragraphs(doc, "A future contract can add fileName, startLine, endLine, evidence, severity, confidence, and remediation fields. Those fields should be optional because a model may not be able to identify a reliable location. The server should validate that a referenced file belongs to the uploaded project and should not allow a model to create a link to an arbitrary local path. This would improve usefulness without weakening the trust boundary.")

    add_subheading(doc, "5.11 Deployment and reproducibility")
    add_paragraphs(doc, "A reproducible local deployment requires a SQL Server instance, a configured connection string, a JWT key of at least thirty-two characters, an OpenRouter API key, a chosen model name, and CORS origins matching the frontend. The backend can apply migrations in development. The frontend should be served from the Angular development server or from a built static directory behind a reverse proxy that forwards /api to the backend. HTTPS should be used outside development.")
    add_paragraphs(doc, "The current configuration is suitable as a development starting point but not as a deployment manifest. The placeholder JWT key must be replaced, the OpenRouter key must never be committed, and the allowed origins should be narrowed to the actual deployment domain. Upload directories, temporary files, database backups, and logs should be governed by retention and access policies. The final evaluation should record the environment, browser, OS, database version, model identifier, and commit hash so another researcher can reproduce the run.")

    add_subheading(doc, "5.12 Error contracts and user communication")
    add_paragraphs(doc, "The backend returns different HTTP statuses for different failure classes. Invalid upload input is a bad request, duplicate registration is a conflict, an invalid login is unauthorized, a missing project is not found, and an unexpected review exception is a server error. This distinction gives the frontend enough information to show a meaningful message and gives future monitoring a way to separate user mistakes from infrastructure failures. The Angular services then convert low-level errors into concise messages such as inability to load projects or run analysis.")
    add_paragraphs(doc, "The user interface also communicates state while work is in progress. Create Project changes the submit label to Uploading, Project Details changes the project to Processing and shows a spinner, and analytics shows a loading state before metrics are available. These small states matter for a system that can take several seconds or minutes. Without them, users may repeat a request or assume that an external-model timeout is a browser failure. A future version should add progress per module and a cancel action for long reviews.")
    add_paragraphs(doc, "Error text must not expose secrets, full local paths, or raw provider responses. The current code logs a bounded response for diagnostics and returns a generic review-failed message from the controller on unexpected errors. This is appropriate for the UI boundary. Operational logs should still be protected, because even truncated model responses may contain pieces of uploaded source code.")

    # Chapter 6
    add_chapter(doc, "CHAPTER 6: TESTING, ANALYSIS, AND FINDINGS")
    add_subheading(doc, "6.1 Verification approach")
    add_paragraphs(doc, "Verification was performed by combining source inspection with available project build commands. The backend was built using dotnet build. The Angular frontend was built using npm run build. The purpose of this check was to identify compile-time defects and environment-dependent failures before describing the system as implemented. Because the current task is documentation generation and the external model key is not present, no claim is made that a complete end-to-end AI review was executed against a live provider.")
    add_table(doc, "Available verification results", ["Check", "Evidence", "Result", "Interpretation"], [
        ("ASP.NET Core build", "dotnet build", "Passed with 2 warnings", "The backend compiled successfully for net10.0. Warnings concern the lowercase migration class name initial."),
        ("Angular production build", "npm run build", "Blocked in current environment", "Angular reached the build stage but could not inline the Google Fonts stylesheet because fonts.googleapis.com was unreachable."),
        ("Authentication structure", "Source inspection", "Implemented", "Registration, login, JWT claims, interceptor, and route guards are present."),
        ("Upload validation", "Source inspection", "Implemented", "ZIP/RAR filtering, request-size limit, temporary extraction, and extension filtering are present."),
        ("AI response safety", "Source inspection", "Implemented", "Retry, JSON cleanup, schema validation, score normalization, and fallback behavior are present."),
        ("Comparative accuracy", "Repository inspection", "Not measured", "No labelled benchmark corpus or baseline results are present in the current snapshot."),
    ], widths=[1.35, 1.45, 1.25, 3.05])
    add_source_note(doc)

    add_subheading(doc, "6.2 Analysis of implementation against objectives")
    add_paragraphs(doc, "The implementation satisfies the core prototype objectives. It provides a complete user flow from account creation to persisted analysis. The source indexing pipeline separates generated folders, extracts relevant type declarations, groups them into modules, and stores the snippets in a relational model. The prompt builder provides context and a fixed output contract. The AI service validates the response and applies a bounded retry strategy. The project review service isolates module failures and computes a project score. The Angular UI exposes the result in a form that distinguishes overall, dimension, and module-level information.")
    add_paragraphs(doc, "The implementation partially satisfies the research objectives that require measured comparison. It defines the scoring scheme and the output fields needed to collect precision, recall, clarity, and latency data, but it does not include an executed dataset experiment. It also does not demonstrate that the system detects more defects than traditional tools. The correct conclusion is that the architecture makes the proposed evaluation possible and that the prototype demonstrates technical feasibility, not that H₁ has already been statistically confirmed.")

    add_subheading(doc, "6.3 Functional test matrix for the final evaluation")
    add_table(doc, "Functional test cases to execute before final submission", ["ID", "Scenario", "Expected result", "Evidence to attach"], [
        ("T01", "Register with a valid new account.", "Account is created and the user reaches the dashboard with a valid session.", "Screenshot and API response log with test data."),
        ("T02", "Login with an invalid password.", "The API returns Unauthorized and the UI shows a clear error.", "Screenshot and HTTP status."),
        ("T03", "Upload a valid ZIP containing C# source.", "Project is created and snippets are indexed by module.", "Project detail screenshot and snippet count."),
        ("T04", "Upload a non-ZIP/RAR file.", "The UI and API reject the file without creating a project.", "Validation message and database check."),
        ("T05", "Upload an archive with traversal entries.", "Unsafe entries are skipped and extraction remains inside the temporary root.", "Sanitized archive test log."),
        ("T06", "Run analysis with a valid model response.", "A typed result is displayed and stored in ProjectAnalysis.", "Analysis screenshot and stored JSON sample."),
        ("T07", "Force invalid model JSON.", "The service retries and then applies controlled fallback behavior.", "Log excerpt and fallback result."),
        ("T08", "Open an analysis with missing optional arrays.", "The frontend normalizes the response without a rendering error.", "Browser screenshot and fixture."),
        ("T09", "Attempt to access another user's project.", "The project endpoint returns NotFound or Unauthorized.", "Two-account integration-test log."),
        ("T10", "Run the system with the external model unavailable.", "The user receives an understandable failure or fallback result.", "Timeout log and UI result."),
    ], widths=[0.5, 2.0, 2.75, 1.85])

    add_subheading(doc, "6.4 Findings from the code review of ProvaThesis")
    add_paragraphs(doc, "The first finding is that the project has a clear separation between ingestion, review, persistence, and presentation. This is visible in the controller-service-repository structure and in the separate Angular services. The design makes it possible to replace the model gateway or class-extraction strategy without rewriting the entire UI. It also makes the review mechanism itself inspectable, which is valuable for a thesis about intelligent analysis.")
    add_paragraphs(doc, "The second finding is that the prototype treats external AI output as untrusted data. The fixed JSON contract, cleanup logic, retry, parser, normalization, and fallback are stronger than displaying raw model text. This directly addresses the reliability gap identified in the proposal. The remaining risk is semantic: valid JSON can still contain an incorrect assessment, and the application currently does not retain the exact prompt, model identifier, provider response metadata, or reviewer correction next to the result.")
    add_paragraphs(doc, "The third finding is that security controls are present but require hardening before production. Main project routes are user-scoped, but the additional project-name review route is not. The development JWT key is a placeholder. The system sends source code to an external provider without a visible redaction step. These are not reasons to reject the educational prototype; they define the conditions for responsible deployment and the priorities for future improvement.")
    add_paragraphs(doc, "The fourth finding is that the source-code extraction method is appropriate for a thesis-scale prototype but has a known precision boundary. A regular-expression and brace-balancing approach is simpler than a compiler-based parser and supports multiple languages, but it may not understand every syntax feature. Extraction quality should therefore be measured separately from model quality in the planned evaluation.")

    add_subheading(doc, "6.4.1 Reliability and security observations")
    add_paragraphs(doc, "From a reliability perspective, the strongest control is the separation between raw external response and typed final result. The service can remove code fences, extract a balanced object, validate a ModuleReview, normalize scores, and continue after one module fails. This makes the system robust against common integration failures. It does not protect against a valid but semantically poor response, so quality evaluation and human review remain necessary.")
    add_paragraphs(doc, "From a security perspective, the archive destination check, request-size limit, password hashing, JWT validation, and user-scoped project queries are positive implementation choices. The unscoped project-name review route and the development secret placeholder are concrete issues that should be fixed. The absence of source redaction is a privacy gap rather than a compile-time defect. These findings show why the thesis topic must evaluate the surrounding application and not only the LLM's review text.")

    add_subheading(doc, "6.4.2 Usability observations")
    add_paragraphs(doc, "The user interface reduces cognitive load by keeping the main workflow linear: sign in, upload a project, inspect snippets, run analysis, and expand module results. Status labels distinguish Uploaded, Processing, and Analyzed states. The dashboard emphasizes pending work, while analytics summarizes recent activity and score trends. The module card hides details until requested, which keeps a large response manageable. These observations come from the implemented interaction design; they should be confirmed with a usability study rather than treated as measured user satisfaction.")
    add_paragraphs(doc, "The frontend also includes a practical defensive layer. It normalizes optional arrays, tolerates different JSON property casing, avoids rendering invalid analysis roots, and reports errors through shared API-message handling. The trade-off is that silently defaulting malformed numbers to zero can hide a provider problem if the UI does not also show a validation warning. A future version should expose a data-quality indicator next to the analysis status.")

    add_subheading(doc, "6.5 Interpretation of the scoring model")
    add_paragraphs(doc, "The scoring model makes the UI easy to scan: four dimensions each contribute twenty-five points, and the overall rating is a number from zero to one hundred. The deterministic recomputation prevents the model from returning inconsistent category and overall scores. The module grouping also lets the user find where a weakness is concentrated. However, a score is a communication device rather than ground truth. It should be interpreted together with the summary, deductions, evidence, and recommendations.")
    add_paragraphs(doc, "The fallback model is intentionally conservative. It searches for signals such as controller, service, repository, validation, secret-like strings, dependency injection, logging, and very large snippets. These signals can provide continuity when the external model is unavailable, but they are not security proofs. The interface should identify fallback results so that users do not confuse a heuristic score with a completed LLM review.")

    add_subheading(doc, "6.6 Hypothesis assessment")
    add_paragraphs(doc, "The current evidence supports a limited answer to the hypotheses. The system demonstrates that a large language model can be integrated into a repeatable application workflow that accepts source code, reviews modules, returns structured findings, and stores a score. This supports the feasibility aspect of H₁. The repository does not provide enough controlled observations to establish that the system significantly improves detection compared with traditional methods. H₀ and H₁ therefore remain open empirical hypotheses, with H₁ plausible but unconfirmed.")
    add_figure_placeholder(doc, "Comparative evaluation chart placeholder", "Insert a chart comparing precision, recall, F1, latency, and clarity for ProvaThesis and the chosen baseline after running the labelled corpus.", height=1.7)

    add_subheading(doc, "6.7 Frontend build limitation")
    add_paragraphs(doc, "The backend build completed successfully. The frontend production build did not complete in the current environment because Angular's CSS font-inlining plugin attempted to retrieve the Google Fonts stylesheet referenced by styles.css and DNS resolution for fonts.googleapis.com was unavailable. This is an environment and dependency-network issue rather than a TypeScript compiler error. For a reproducible final build, the project should either run with network access during the build or replace the external @import with a locally bundled font or a system-font fallback. The final thesis should update this section after the production build is re-run in the intended environment.")

    add_subheading(doc, "6.8 Evidence boundaries and interpretation")
    add_paragraphs(doc, "The evidence in this chapter is deliberately separated into three levels. A statement is implementation evidence when it can be traced to source code, such as the existence of a route guard or a JSON normalization method. It is execution evidence when a command or test actually ran, such as the successful backend build. It is empirical research evidence only when a defined corpus, baseline, measurement rule, and recorded observation are available. This distinction prevents a well-designed prototype from being described as statistically validated without the data required for that conclusion.")
    add_paragraphs(doc, "The same principle applies to security. The presence of a path check is evidence that a defensive control was implemented; it is not evidence that every archive edge case has been tested. The presence of a securityIssues field is evidence that the review contract can represent security observations; it is not evidence that the model found all vulnerabilities in an application. The final thesis should keep this language even after screenshots are added, because screenshots demonstrate a user interface, not completeness or correctness.")
    add_paragraphs(doc, "For future statistical reporting, the project score should be treated as a secondary descriptive value. Primary outcomes should be finding-level precision, recall, severity agreement, and reviewer clarity. A high average score can coexist with missed critical vulnerabilities, and a low score can reflect a false positive or a module that was not analyzable. Reporting the distribution of findings and the reasons behind scores will be more informative than reporting only one number per project.")

    # Chapter 7
    add_chapter(doc, "CHAPTER 7: DISCUSSION, CONCLUSION, AND RECOMMENDATIONS")
    add_subheading(doc, "7.1 Discussion")
    add_paragraphs(doc, "The project demonstrates why an intelligent code-review application needs more than a direct call to an LLM. The useful unit is not an unbounded chat message but a controlled module review with project context, source evidence, a response schema, and a persistence model. The surrounding software determines whether a model response can be traced, displayed, retried, corrected, and evaluated. In this sense, the main engineering contribution is the boundary around the model.")
    add_paragraphs(doc, "The hybrid design also clarifies the relationship between AI and established software-engineering tools. Rule-based validation and static analysis remain important for precise checks. The LLM is most valuable when the task involves explanation, contextual synthesis, and recommendations that span several files. Combining both approaches is more defensible than expecting a generative model to replace compilers, security scanners, tests, or human review.")
    add_paragraphs(doc, "For education, the explanatory output is particularly important. The UI exposes not only a project score but also module summaries, architecture observations, good practices, bad practices, security issues, performance issues, and recommendations. This aligns the tool with the proposal's goal of helping users understand why a change is suggested. The educational benefit must still be assessed with real users; usability should not be inferred from the existence of a polished interface.")

    add_subheading(doc, "7.1.1 Relationship to the reviewed literature", level=3)
    add_paragraphs(doc, "The implementation reflects the literature in three ways. First, it preserves the explanatory and knowledge-sharing role of code review described by Bacchelli and Bird (2013), because the output is written for a developer and organized by module. Second, it acknowledges the adoption problems of static analysis identified by Johnson et al. (2013) by collecting findings into a guided workflow rather than exposing an unfiltered rule list. Third, it follows the broader direction of code-focused language-model research while adding application-level controls that are not guaranteed by a model alone. The system therefore should be understood as an integration and evaluation instrument, not as a new language model.")
    add_paragraphs(doc, "This relationship also exposes a research opportunity. If human reviewers accept or reject findings in the application, the resulting labels can be used to measure where model explanations help and where deterministic tools remain stronger. The most valuable result may not be a single winner between AI and static analysis, but a decision framework that assigns precise checks to rules and contextual explanations to the model while leaving final responsibility with the developer.")

    add_subheading(doc, "7.2 Answer to the research question")
    add_paragraphs(doc, "Within the evidence available, the answer is yes at the level of technical feasibility: it is possible to use an LLM inside a .NET web application to analyze project modules and return structured feedback about architecture, security, code quality, and practices. ProvaThesis implements this workflow with archive ingestion, heuristic extraction, prompt construction, OpenRouter communication, validation, fallback, persistence, and Angular visualization. The answer is not yet yes at the level of comparative effectiveness, because the project does not include a controlled corpus or baseline experiment that demonstrates statistically significant improvement over traditional review methods.")

    add_subheading(doc, "7.3 Limitations")
    add_bullets(doc, [
        "Model responses are probabilistic and may be inaccurate even when the JSON is valid.",
        "The current review is text-based and does not execute source code, run tests, or confirm exploitability.",
        "Regex-based extraction may miss language constructs or group files incorrectly.",
        "The current project does not store prompts and model metadata needed for full response reproducibility.",
        "The external-provider flow creates privacy and data-residency considerations for real or confidential code.",
        "The comparative evaluation, user study, and measured performance analysis remain to be completed.",
        "The unscoped project-name review route and placeholder JWT key must be corrected before production use.",
    ])

    add_subheading(doc, "7.4 Recommendations")
    add_bullets(doc, [
        "Remove or user-scope the project-name review endpoint so every review request is authorized against the current user.",
        "Replace development secrets with user-secrets, environment variables, or a managed secret store; never commit real keys.",
        "Add source redaction for API keys, passwords, connection strings, private keys, and personal data before prompt creation.",
        "Store model name, prompt version, response timestamp, latency, retry count, and fallback status with every analysis.",
        "Replace heuristic extraction with Roslyn for C# and language-specific parsers for Java and TypeScript where precision matters.",
        "Add a labelled benchmark corpus and compare ProvaThesis with a traditional static analyzer and manual expert labels.",
        "Add automated unit, integration, and end-to-end tests for ownership isolation, archive traversal, malformed JSON, and timeouts.",
        "Bundle the UI font locally or remove build-time external font inlining for offline and reproducible builds.",
    ])
    add_paragraphs(doc, "These recommendations have different priorities. User ownership and secret management are release-blocking security issues because they can expose another user's project or allow token forgery. Source redaction and retention controls are privacy priorities because they determine whether the system can be used with realistic projects. Prompt and model provenance are research priorities because they determine whether results can be reproduced. Parser precision, background jobs, and repository integration are capability priorities that can be implemented after the trust boundary and evaluation process are stable.")

    add_subheading(doc, "7.5 Future work")
    add_paragraphs(doc, "Future work can extend the prototype in three directions. The first is evaluation: create a diverse corpus, define expert labels, run repeated trials, measure latency and cost, and evaluate whether recommendations are understandable and actionable to students. The second is product capability: add repository integrations, incremental review of changed files, comparison between review versions, remediation patches, tests generated from findings, and role-based administration. The third is trust and security: add redaction, private model support, signed review provenance, retention controls, and stronger audit logs.")
    add_paragraphs(doc, "A particularly useful extension would be a human-in-the-loop correction workflow. A user could mark a finding as confirmed, rejected, or unclear and explain why. The system could then calculate agreement between the model and human review, identify repeated false positives, and improve prompt or rule configuration. Such feedback would turn the application from a one-way assistant into an instrument for studying the reliability of AI-assisted code review.")

    add_subheading(doc, "7.6 Conclusion")
    add_paragraphs(doc, "This thesis designed and documented ProvaThesis, an intelligent code review system that combines Angular, ASP.NET Core, SQL Server, archive processing, source-code extraction, structured LLM prompts, deterministic response validation, and a user-facing analytics workflow. The implementation addresses the core technical challenge identified in the proposal: large projects should be divided into manageable modules and reviewed through a controlled application pipeline rather than an unstructured request.")
    add_paragraphs(doc, "The project demonstrates a feasible foundation for educational AI-assisted code review. Its strongest qualities are the separation of concerns, the explicit JSON contract, the per-module review process, the fallback path, and the connection between backend analysis data and understandable frontend views. Its strongest remaining obligations are empirical validation, privacy protection, production secret management, ownership hardening, parser precision, and offline build reproducibility. The final conclusion is therefore balanced: the system is a credible working prototype and a suitable basis for the proposed research, while the claim of superior detection requires the controlled evaluation that the current repository does not yet contain.")
    add_paragraphs(doc, "The final version of this thesis should be read together with the running application and the source repository. The Word document explains the rationale, design, and evidence boundary; the application demonstrates the workflow; and the source code provides the implementation detail needed for inspection. Completing the marked screenshots, updating the Word fields, recording the mentor information, and adding the approved evaluation results will convert this implementation-based documentation into a submission-ready final thesis. Until those items are complete, the document should be treated as a carefully structured thesis draft grounded in the current project snapshot.")

    # References
    add_chapter(doc, "REFERENCES")
    refs = [
        "Angular. (n.d.). Angular documentation. https://angular.dev/",
        "Bacchelli, A., & Bird, C. (2013). Expectations, outcomes, and challenges of modern code review. In 2013 35th International Conference on Software Engineering (ICSE) (pp. 712–721). IEEE. https://ieeexplore.ieee.org/document/6606617",
        "Fowler, M., & Beck, K. (2018). Refactoring: Improving the design of existing code (2nd ed.). Addison-Wesley.",
        "Johnson, B., Song, Y., Murphy-Hill, E., & Bowdidge, R. (2013). Why don’t software developers use static analysis tools to find bugs? In 2013 35th International Conference on Software Engineering (ICSE) (pp. 672–681). IEEE. https://ieeexplore.ieee.org/document/6606613",
        "Jones, M., Bradley, J., & Sakimura, N. (2015). JSON Web Token (JWT) (RFC 7519). Internet Engineering Task Force. https://www.rfc-editor.org/rfc/rfc7519",
        "Krasniqi, Y. (2026). ProvaThesis: Intelligent code review system [Computer software]. Unpublished thesis project, Universum International College.",
        "Martin, R. C. (2008). Clean code: A handbook of agile software craftsmanship. Prentice Hall.",
        "Microsoft. (n.d.-a). ASP.NET Core documentation. https://learn.microsoft.com/aspnet/core/",
        "Microsoft. (n.d.-b). Entity Framework Core documentation. https://learn.microsoft.com/ef/core/",
        "Microsoft. (n.d.-c). Security best practices for .NET. https://learn.microsoft.com/en-us/dotnet/standard/security/",
        "Microsoft. (n.d.-d). Overview of ML.NET. https://learn.microsoft.com/en-us/dotnet/machine-learning/overview",
        "National Institute of Standards and Technology. (2008). Technical guide to information security testing and assessment (Special Publication 800-115). U.S. Department of Commerce. https://doi.org/10.6028/NIST.SP.800-115",
        "Nijkamp, E., Pang, B., Hay, R., et al. (2022). CodeGen: An open large language model for code with multi-turn program synthesis. arXiv. https://arxiv.org/abs/2203.13474",
        "OpenAI. (2023). GPT-4. https://openai.com/research/gpt-4",
        "OpenRouter. (n.d.). API documentation. https://openrouter.ai/docs",
        "OWASP Foundation. (2021). OWASP Top 10. https://owasp.org/Top10/",
    ]
    for ref in refs:
        p = doc.add_paragraph(style="Normal")
        p.paragraph_format.left_indent = Inches(0.35)
        p.paragraph_format.first_line_indent = Inches(-0.35)
        p.paragraph_format.line_spacing = 1.15
        p.add_run(ref)

    # Appendices
    add_chapter(doc, "APPENDIX A: API ENDPOINT REFERENCE")
    add_paragraphs(doc, "This appendix provides a compact reference for the implemented HTTP surface. Before final submission, the endpoint table should be cross-checked with the Swagger document generated by the running backend and supplemented with example requests and responses where appropriate.")
    add_table(doc, "Endpoint authorization and response summary", ["Route group", "Authorization", "Main response", "Notes"], [
        ("Auth", "Public for register/login; protected for me", "AuthResponse or AuthUserResponse", "JWT token includes subject, email, name, and role claims."),
        ("Projects", "JWT and user ownership", "Project list/detail/upload response", "Main project workflow scopes queries by user ID."),
        ("Snippets", "JWT and user ownership", "Snippet response list", "Returns indexed source content for an owned project."),
        ("Analysis", "JWT and user ownership", "ProjectFinalReview or JSON", "Review is stored as ProjectAnalysis JSON."),
        ("Legacy review route", "JWT only in current code", "ProjectFinalReview", "Should be user-scoped or removed before production."),
    ], widths=[1.25, 1.55, 1.75, 2.25])

    add_chapter(doc, "APPENDIX B: DATA MODEL AND REVIEW CONTRACT")
    add_subheading(doc, "B.1 Data-model summary")
    add_table(doc, "Data-model fields relevant to analysis", ["Object", "Field", "Purpose"], [
        ("Project", "Status", "Uploaded, Processing in the UI, or Analyzed."),
        ("Project", "Language", "Detected from extension counts or supplied by the user."),
        ("ProjectSnippet", "ModuleName", "Grouping key for one review request."),
        ("ProjectSnippet", "FileGroupName", "Class or file label displayed in the snippet list."),
        ("ProjectSnippet", "SnippetContent", "Source text sent as evidence to the prompt builder."),
        ("ProjectAnalysis", "OverallScore", "Rounded average of module overall ratings."),
        ("ProjectAnalysis", "AnalysisJson", "Serialized ProjectFinalReview with module-level detail."),
    ], widths=[1.4, 1.65, 3.75])
    add_subheading(doc, "B.2 Review response contract")
    add_paragraphs(doc, "The expected module response contains moduleName, isAnalyzable, notAnalyzableReason, four deduction arrays, four dimension scores, goodPractices, badPractices, recommendations, architectureAnalysis, securityIssues, performanceIssues, structureRating, overallRating, and summary. The project response contains projectName, overallScore, and modules. The frontend parser accepts both camelCase and PascalCase names to make the boundary tolerant of serialization differences.")
    add_figure_placeholder(doc, "Review JSON contract screenshot", "Insert a short code screenshot of the ModuleReview model or a sanitized JSON response.", height=1.7)

    add_chapter(doc, "APPENDIX C: TEST AND EVALUATION DATA SHEET")
    add_paragraphs(doc, "The following table is intentionally left as a data-collection sheet. It should be completed after the final corpus, baseline, model configuration, and user-review process have been approved by the mentor. Values must be supported by execution logs or reviewer records.")
    add_subheading(doc, "C.1 Measurement definitions")
    add_paragraphs(doc, "The evaluation should report the denominator for every percentage. Precision is the number of correct findings divided by all findings produced. Recall is the number of correct findings divided by all labelled findings. F1 is the harmonic mean of precision and recall. Valid-response rate is the number of review requests that produce a schema-valid result divided by all review requests. Fallback rate is the number of modules completed by the heuristic or controlled-error path divided by all attempted modules. Median latency should be reported with the number of modules and provider configuration, because a project with more modules naturally requires more requests.")
    add_paragraphs(doc, "Clarity and actionability should be scored by reviewers using a fixed scale. For example, a reviewer can rate whether a finding identifies a recognizable source issue, explains why it matters, and proposes a reasonable next step. The questionnaire should distinguish clarity from correctness: a wrong recommendation can be clearly written, while a correct recommendation can be too vague to use. These separate ratings will help explain whether an LLM adds educational value even when it does not improve raw detection recall.")
    add_table(doc, "Comparative evaluation data sheet", ["Measure", "Baseline tool", "ProvaThesis", "Evidence or comment"], [
        ("Number of modules evaluated", "[enter]", "[enter]", "Use the same corpus and module selection."),
        ("Valid structured responses", "[enter]", "[enter]", "Record invalid or incomplete outputs separately."),
        ("Precision of findings", "[enter]", "[enter]", "Compare against expert labels."),
        ("Recall of findings", "[enter]", "[enter]", "Report by security, quality, and architecture category."),
        ("F1 score", "[enter]", "[enter]", "Define the matching rule before running the test."),
        ("Median latency", "[enter]", "[enter]", "Include network and provider conditions."),
        ("Fallback or failure rate", "[enter]", "[enter]", "Record provider and parser failures."),
        ("Reviewer-rated clarity", "[enter]", "[enter]", "Use a fixed Likert-scale questionnaire."),
    ], widths=[2.0, 1.15, 1.15, 2.5])

    add_chapter(doc, "APPENDIX D: SCREENSHOT AND CODE-LISTING PLACEMENT PLAN")
    add_paragraphs(doc, "The authentication and registration screenshots in this document were captured from the running frontend with empty, sanitized fields. The remaining placeholders are deliberate because they require a working API, database, model-provider configuration, or source-code capture. Replace those remaining placeholders with final-system images using sanitized data. Each screenshot should have a short caption, a readable resolution, and enough surrounding explanation that a reader can understand what is being demonstrated. Do not include real credentials, API keys, personal information, or confidential source code.")
    add_figure_placeholder(doc, "Backend project structure or Program.cs", "Insert a readable screenshot showing dependency injection, JWT, CORS, database, and OpenRouter registration.", height=1.8)
    add_figure_placeholder(doc, "Frontend route and service structure", "Insert a screenshot of the Angular source tree or route configuration showing public and protected routes.", height=1.8)
    add_figure_placeholder(doc, "Archive extraction or snippet grouping code", "Insert a screenshot of ProjectUploadService or ClassSnippetExtractor with sensitive paths removed.", height=1.8)
    add_figure_placeholder(doc, "Final running application", "Insert a final screenshot of the dashboard, project detail, analysis result, or analytics page.", height=1.8)

    add_chapter(doc, "APPENDIX E: REPRODUCIBILITY CHECKLIST")
    add_paragraphs(doc, "Use this checklist before the thesis is submitted or the experiment is repeated. Each item should be marked with a date and evidence location. The checklist is included because model-based software can appear reproducible while changing behavior through configuration, provider updates, or missing environment details.")
    add_paragraphs(doc, "A completed checklist should be kept with the final source archive and not only inside the Word document. The code, database migration state, prompt version, model configuration, test corpus, logs, and screenshots form one evidence package. If a key cannot be shared for privacy reasons, record the fact that it existed, the mechanism used to supply it, and the non-secret configuration needed to reproduce the run. This gives a reviewer enough information to understand the experiment without placing credentials in the thesis or repository.")
    add_table(doc, "Reproducibility and submission checklist", ["Item", "Status", "Evidence or action"], [
        ("Mentor name and approval details", "[complete]", "Add the approved mentor name and signed approval information where required."),
        ("Final title and author details", "[verify]", "Confirm spelling, student ID, programme, and submission year."),
        ("Table of contents and figure/table lists", "[update]", "Open in Word and update all fields after final pagination."),
        ("Screenshots", "[insert]", "Replace every screenshot placeholder with sanitized final images."),
        ("JWT and OpenRouter secrets", "[verify]", "Use environment or secret-store values; do not include real keys in the thesis."),
        ("Database and migration version", "[record]", "Record SQL Server version and migration state used for testing."),
        ("Model and prompt version", "[record]", "Record provider, model, temperature, prompt version, and date."),
        ("Benchmark corpus", "[attach]", "Attach or reference the approved corpus and labels if comparative claims are made."),
        ("Build results", "[rerun]", "Re-run backend and frontend builds in the intended environment and update Chapter 6."),
        ("Academic integrity review", "[complete]", "Check APA 7 citations, bibliography, original wording, and source attribution."),
    ], widths=[2.25, 1.0, 3.4])

    # Make sure all runs have the default font unless intentionally overridden.
    for paragraph in doc.paragraphs:
        for run in paragraph.runs:
            if run.font.name is None:
                run.font.name = "Times New Roman"
            if run.font.size is None and paragraph.style.name == "Normal":
                run.font.size = Pt(12)
    for table in doc.tables:
        for row in table.rows:
            for cell in row.cells:
                for paragraph in cell.paragraphs:
                    for run in paragraph.runs:
                        if run.font.name is None:
                            run.font.name = "Times New Roman"

    # Configure body sections and headers after all page breaks/sections are known.
    for i, section in enumerate(doc.sections):
        section.page_width = Inches(8.5)
        section.page_height = Inches(11)
        section.top_margin = Inches(0.9)
        section.bottom_margin = Inches(0.8)
        section.left_margin = Inches(1.0)
        section.right_margin = Inches(0.85)
        if i == 0:
            section.different_first_page_header_footer = True
        else:
            add_header_footer(section, header_text=True)

    doc.core_properties.title = "ProvaThesis: Intelligent Code Review System"
    doc.core_properties.subject = "Bachelor thesis documentation"
    doc.core_properties.author = "Yll Krasniqi"
    doc.core_properties.keywords = "LLM, code review, .NET, Angular, thesis"
    doc.save(OUTPUT)
    print(OUTPUT)


if __name__ == "__main__":
    build_document()
