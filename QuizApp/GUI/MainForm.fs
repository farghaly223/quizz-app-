module QuizApp.GUI.MainForm

// =====================================================================
// MainForm.fs - the Windows Forms UI of the quiz (Member 5).
// One window, three screens (panels) shown one at a time:
//   1. Start screen    - info about the quiz, Start / Add question / Exit
//   2. Question screen - one question at a time (radio buttons or text box)
//   3. Results screen  - score, percentage, review table, Restart / Exit
// Reads questions ONLY through Core (QuestionAccess); evaluates answers
// ONLY through Wiring.
// =====================================================================

open System
open System.Drawing
open System.Windows.Forms
open QuizApp.Core
open QuizApp.GUI
open QuizApp.Session

let private segoe (size: float32) (style: FontStyle) = new Font("Segoe UI", size, style)

let private wrappedLabel (text: string) (size: float32) (style: FontStyle) (maxWidth: int) =
    new Label(Text = text, Font = segoe size style, AutoSize = true,
              MaximumSize = Size(maxWidth, 0), Margin = Padding(0, 0, 0, 12))

let private styledButton (text: string) (width: int) =
    new Button(Text = text, Width = width, Height = 42, Font = segoe 11.0f FontStyle.Regular,
               Margin = Padding(0, 8, 12, 0))

let private primaryButton (text: string) (width: int) =
    let b = styledButton text width
    Theme.stylePrimary b
    b

let private secondaryButton (text: string) (width: int) =
    let b = styledButton text width
    Theme.styleSecondary b
    b

let private newScreen () =
    new FlowLayoutPanel(Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown,
                        WrapContents = false, Padding = Padding(40, 30, 40, 20), AutoScroll = true,
                        Visible = false)

/// Creates the main window. `initialBank` is the question bank to quiz on.
let create (initialBank: QuestionStore) : Form =
    // ---------------- state (kept in ref cells so closures can change it) ----------------
    let bank = ref initialBank
    let session : QuizSession option ref = ref None
    let results : Wiring.AnswerResult list ref = ref []         // filled when the quiz is submitted
    let scoreSummary : QuizApp.Scoring.ResultSummary option ref = ref None

    let activeSession () =
        match session.Value with
        | Some value -> value
        | None -> invalidOp "There is no active quiz session."

    let form = new Form(Text = "Quiz Application", Size = Size(900, 700), MinimumSize = Size(760, 600),
                        StartPosition = FormStartPosition.CenterScreen,
                        BackColor = Theme.background, ForeColor = Theme.textDark)

    // ---------------- screens ----------------
    let startScreen = newScreen ()
    let quizScreen = newScreen ()
    let resultScreen = newScreen ()

    let showScreen (screen: Panel) =
        for p in [ startScreen; quizScreen; resultScreen ] do
            p.Visible <- obj.ReferenceEquals(p, screen)

    // ===================== 1. START SCREEN =====================
    let titleLabel = wrappedLabel "Quiz Application" 26.0f FontStyle.Bold 760
    titleLabel.ForeColor <- Theme.accent
    let introLabel = wrappedLabel "Answer multiple-choice and written questions, then see your score." 12.0f FontStyle.Regular 760
    let infoLabel = wrappedLabel "" 12.0f FontStyle.Regular 760
    let startButton = primaryButton "Start quiz" 160
    let addButton = secondaryButton "Add question" 160
    let exitButton1 = secondaryButton "Exit" 100
    let startButtons = new FlowLayoutPanel(AutoSize = true, FlowDirection = FlowDirection.LeftToRight)
    startButtons.Controls.AddRange([| startButton :> Control; addButton :> Control; exitButton1 :> Control |])
    startScreen.Controls.AddRange([| titleLabel :> Control; introLabel :> Control; infoLabel :> Control; startButtons :> Control |])

    let refreshStartInfo () =
        let all = QuestionBank.getAllQuestions bank.Value
        let mc = QuestionBank.getQuestionsByType MultipleChoiceType bank.Value |> List.length
        let wr = QuestionBank.getQuestionsByType WrittenType bank.Value |> List.length
        infoLabel.Text <-
            sprintf "%d questions (%d multiple choice, %d written). Total marks: %d."
                (List.length all) mc wr (Wiring.maxScore all)
        startButton.Enabled <- not (List.isEmpty all)

    // ===================== 2. QUESTION SCREEN =====================
    let progressLabel = wrappedLabel "" 11.0f FontStyle.Regular 760
    let scoreLabel = wrappedLabel "" 11.0f FontStyle.Bold 760
    let metaLabel = wrappedLabel "" 10.0f FontStyle.Italic 760
    metaLabel.ForeColor <- Theme.textMuted
    let progressBar = new ProgressBar(Width = 760, Height = 14, Minimum = 0, Maximum = 1, Value = 0,
                                      Margin = Padding(0, 0, 0, 14))
    let questionLabel = wrappedLabel "" 16.0f FontStyle.Bold 760
    let choicesPanel = new FlowLayoutPanel(FlowDirection = FlowDirection.TopDown, WrapContents = false,
                                           AutoSize = true, Margin = Padding(0, 0, 0, 12))
    let answerBox = new TextBox(Width = 500, Font = segoe 12.0f FontStyle.Regular, Margin = Padding(0, 0, 0, 12))
    let errorLabel = new Label(AutoSize = true, MaximumSize = Size(760, 0), ForeColor = Color.Firebrick,
                               Font = segoe 10.0f FontStyle.Regular, Margin = Padding(0, 0, 0, 8))
    let prevButton = secondaryButton "Previous" 140
    let nextButton = secondaryButton "Next" 140
    let submitButton = primaryButton "Submit" 140
    let navButtons = new FlowLayoutPanel(AutoSize = true, FlowDirection = FlowDirection.LeftToRight)
    navButtons.Controls.AddRange([| prevButton :> Control; nextButton :> Control; submitButton :> Control |])
    quizScreen.Controls.AddRange(
        [| progressLabel :> Control; progressBar :> Control; scoreLabel :> Control; metaLabel :> Control; questionLabel :> Control
           choicesPanel :> Control; answerBox :> Control; errorLabel :> Control; navButtons :> Control |])

    let currentQuestion () : Question =
        activeSession () |> QuizSession.currentQuestion |> Option.get

    let showQuestion () =
        let q = currentQuestion ()
        let state = activeSession ()
        let total = QuizSession.questionCount state
        progressLabel.Text <- sprintf "Question %d of %d" (state.CurrentIndex + 1) total
        progressBar.Maximum <- max 1 total
        progressBar.Value <- state.CurrentIndex + 1
        scoreLabel.Text <- sprintf "Answered: %d of %d" (QuizSession.answeredCount state) total
        metaLabel.Text <-
            sprintf "%s  |  %s  |  %d mark(s)"
                (QuestionAccess.getCategory q)
                (match QuestionAccess.getQuestionType q with
                 | MultipleChoiceType -> "Multiple choice"
                 | WrittenType -> "Written")
                (QuestionAccess.getMarks q)
        questionLabel.Text <- QuestionAccess.getText q
        errorLabel.Text <- ""
        let saved = Map.tryFind (QuestionAccess.getId q) state.Answers
        // rebuild the answer controls for this question (restoring a saved answer)
        choicesPanel.Controls.Clear()
        answerBox.Text <- ""
        match QuestionAccess.getQuestionType q with
        | MultipleChoiceType ->
            for choice in QuestionAccess.getChoices q do
                choicesPanel.Controls.Add(
                    new RadioButton(Text = choice, AutoSize = true, Font = segoe 13.0f FontStyle.Regular,
                                    Margin = Padding(0, 6, 0, 6), Checked = (saved = Some choice)))
            choicesPanel.Visible <- true
            answerBox.Visible <- false
        | WrittenType ->
            choicesPanel.Visible <- false
            answerBox.Text <- defaultArg saved ""
            answerBox.Visible <- true
            answerBox.Focus() |> ignore
        prevButton.Enabled <- state.CurrentIndex > 0
        nextButton.Enabled <- state.CurrentIndex < total - 1

    /// The answer the user gave, or None if nothing was chosen / typed.
    let readAnswer (q: Question) : string option =
        match QuestionAccess.getQuestionType q with
        | MultipleChoiceType ->
            choicesPanel.Controls
            |> Seq.cast<RadioButton>
            |> Seq.tryFind (fun r -> r.Checked)
            |> Option.map (fun r -> r.Text)
        | WrittenType ->
            if String.IsNullOrWhiteSpace answerBox.Text then None else Some (answerBox.Text.Trim())

    /// Stores what the user chose/typed in the active session (blank = no answer).
    let saveCurrent () =
        let q = currentQuestion ()
        let qid = QuestionAccess.getId q
        let value = readAnswer q |> Option.defaultValue ""
        match QuizSession.answer qid value (activeSession ()) with
        | Ok updated -> session.Value <- Some updated
        | Error _ -> errorLabel.Text <- "Could not save this answer. Please try again."

    // ===================== 3. RESULTS SCREEN =====================
    let resultTitle = wrappedLabel "Quiz finished" 24.0f FontStyle.Bold 760
    resultTitle.ForeColor <- Theme.accent
    let resultScore = wrappedLabel "" 16.0f FontStyle.Bold 760
    let resultMessage = wrappedLabel "" 12.0f FontStyle.Regular 760
    let grid = new DataGridView(Width = 780, Height = 380, ReadOnly = true, AllowUserToAddRows = false,
                                RowHeadersVisible = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                                BackgroundColor = Color.White, Margin = Padding(0, 0, 0, 12))
    for name in [ "#"; "Question"; "Your answer"; "Correct answer"; "Result"; "Points" ] do
        grid.Columns.Add(name, name) |> ignore
    // column widths (the weights are shares of the total width)
    grid.Columns.[0].FillWeight <- 6.0f    // #
    grid.Columns.[1].FillWeight <- 34.0f   // Question
    grid.Columns.[2].FillWeight <- 20.0f   // Your answer
    grid.Columns.[3].FillWeight <- 20.0f   // Correct answer
    grid.Columns.[4].FillWeight <- 14.0f   // Result
    grid.Columns.[5].FillWeight <- 12.0f   // Points
    // never let these two get too small to read
    grid.Columns.[0].MinimumWidth <- 35
    grid.Columns.[4].MinimumWidth <- 95
    grid.Columns.[5].MinimumWidth <- 75

    // grid.EnableHeadersVisualStyles <- false
    // grid.ColumnHeadersDefaultCellStyle.BackColor <- Theme.accent
    // grid.ColumnHeadersDefaultCellStyle.ForeColor <- Color.White
    // grid.ColumnHeadersDefaultCellStyle.Font <- segoe 10.0f FontStyle.Bold
    // grid.DefaultCellStyle.WrapMode <- DataGridViewTriState.True
    // grid.AutoSizeRowsMode <- DataGridViewAutoSizeRowsMode.AllCells
    // grid.BorderStyle <- BorderStyle.None

        // ---- professional table style ----
    grid.EnableHeadersVisualStyles <- false
    grid.BorderStyle <- BorderStyle.None
    grid.CellBorderStyle <- DataGridViewCellBorderStyle.SingleHorizontal
    grid.GridColor <- Theme.border
    grid.ColumnHeadersBorderStyle <- DataGridViewHeaderBorderStyle.None
    grid.ColumnHeadersHeightSizeMode <- DataGridViewColumnHeadersHeightSizeMode.DisableResizing
    grid.ColumnHeadersHeight <- 40
    grid.ColumnHeadersDefaultCellStyle.BackColor <- Theme.accent
    grid.ColumnHeadersDefaultCellStyle.ForeColor <- Color.White
    grid.ColumnHeadersDefaultCellStyle.Font <- segoe 10.0f FontStyle.Bold
    grid.ColumnHeadersDefaultCellStyle.SelectionBackColor <- Theme.accent
    grid.ColumnHeadersDefaultCellStyle.Padding <- Padding(6, 0, 6, 0)
    grid.DefaultCellStyle.BackColor <- Color.White
    grid.DefaultCellStyle.ForeColor <- Theme.textDark
    grid.DefaultCellStyle.Font <- segoe 10.0f FontStyle.Regular
    grid.DefaultCellStyle.Padding <- Padding(6, 4, 6, 4)
    grid.DefaultCellStyle.WrapMode <- DataGridViewTriState.True
    grid.DefaultCellStyle.SelectionBackColor <- Theme.selection
    grid.DefaultCellStyle.SelectionForeColor <- Theme.textDark
    grid.AlternatingRowsDefaultCellStyle.BackColor <- Theme.rowAlt
    grid.AutoSizeRowsMode <- DataGridViewAutoSizeRowsMode.AllCells
    // centre the short columns: #, Result, Points
    grid.Columns.[0].DefaultCellStyle.Alignment <- DataGridViewContentAlignment.MiddleCenter
    grid.Columns.[4].DefaultCellStyle.Alignment <- DataGridViewContentAlignment.MiddleCenter
    grid.Columns.[5].DefaultCellStyle.Alignment <- DataGridViewContentAlignment.MiddleCenter
    let restartButton = primaryButton "Restart" 160
    let exitButton2 = secondaryButton "Exit" 100
    let resultButtons = new FlowLayoutPanel(AutoSize = true, FlowDirection = FlowDirection.LeftToRight)
    resultButtons.Controls.AddRange([| restartButton :> Control; exitButton2 :> Control |])
    resultScreen.Controls.AddRange(
        [| resultTitle :> Control; resultScore :> Control; resultMessage :> Control
           grid :> Control; resultButtons :> Control |])

    let showResults () =
        let ordered = results.Value
        let summary =
            match scoreSummary.Value with
            | Some value -> value
            | None -> Wiring.summarize ordered
        resultScore.Text <- sprintf "Score: %d / %d  (%.1f%%)" summary.StudentScore summary.MaxScore summary.Percentage
        resultScore.ForeColor <- if summary.Passed then Theme.success else Theme.danger
        resultMessage.Text <-
            sprintf "Correct: %d   |   Wrong: %d   |   Unanswered: %d   (out of %d questions). %s"
                summary.CorrectCount summary.WrongCount summary.UnansweredCount summary.TotalQuestions
                (if summary.Percentage >= 85.0 then "Excellent work!"
                 elif summary.Passed then "Good job - you passed."
                 else "Keep practising - you can do better next time.")
        grid.Rows.Clear()
        ordered
        |> List.iteri (fun i r ->
            let rowIndex =
                grid.Rows.Add(
                    i + 1,
                    QuestionAccess.getText r.Question,
                    (if Wiring.isAnswered r then r.GivenAnswer else "(no answer)"),
                    QuestionAccess.getCorrectAnswer r.Question,
                    (if r.IsCorrect then "Correct" elif Wiring.isAnswered r then "Wrong" else "Unanswered"),
                    sprintf "%d / %d" r.Points (QuestionAccess.getMarks r.Question))
              // only the Result cell is coloured (clean, professional look)
            let resultCell = grid.Rows.[rowIndex].Cells.[4]
            let bg, fg =
                if r.IsCorrect then Theme.successSoft, Theme.success
                elif Wiring.isAnswered r then Theme.dangerSoft, Theme.danger
                else Theme.neutralSoft, Theme.textMuted
            resultCell.Style.BackColor <- bg
            resultCell.Style.ForeColor <- fg
            resultCell.Style.Font <- segoe 10.0f FontStyle.Bold
            resultCell.Style.SelectionBackColor <- bg
            resultCell.Style.SelectionForeColor <- fg)
        grid.ClearSelection()    
        showScreen resultScreen

    // ---------------- behaviour ----------------
    let startQuiz () =
        match Wiring.startSession bank.Value with
        | Error NoQuestions -> MessageBox.Show(form, "There are no questions in the question bank.", "Cannot start quiz", MessageBoxButtons.OK, MessageBoxIcon.Information) |> ignore
        | Error _ -> MessageBox.Show(form, "Could not start the quiz.", "Cannot start quiz", MessageBoxButtons.OK, MessageBoxIcon.Error) |> ignore
        | Ok started ->
            session.Value <- Some started
            results.Value <- []
            scoreSummary.Value <- None
            showQuestion ()
            showScreen quizScreen

    nextButton.Click.Add(fun _ ->
        saveCurrent ()
        match QuizSession.next (activeSession ()) with
        | Ok updated -> session.Value <- Some updated; showQuestion ()
        | Error NoNextQuestion -> ()
        | Error _ -> errorLabel.Text <- "Could not move to the next question.")

    prevButton.Click.Add(fun _ ->
        saveCurrent ()
        match QuizSession.previous (activeSession ()) with
        | Ok updated -> session.Value <- Some updated; showQuestion ()
        | Error NoPreviousQuestion -> ()
        | Error _ -> errorLabel.Text <- "Could not move to the previous question.")

    submitButton.Click.Add(fun _ ->
        saveCurrent ()
        let state = activeSession ()
        let missing = QuizSession.unansweredQuestions state |> List.length
        let proceed =
            missing = 0
            || MessageBox.Show(form, sprintf "%d question(s) are unanswered and will score 0. Submit anyway?" missing,
                               "Submit quiz", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) = DialogResult.Yes
        if proceed then
            match QuizSession.submit state with
            | Error _ -> errorLabel.Text <- "Could not submit the quiz."
            | Ok submitted ->
                session.Value <- Some submitted
                results.Value <- Wiring.evaluateAll submitted.Questions submitted.Answers
                scoreSummary.Value <- Some (Wiring.summarize results.Value)
                showResults ())

    startButton.Click.Add(fun _ -> startQuiz ())
    addButton.Click.Add(fun _ ->
        match AddQuestionForm.show form bank.Value with
        | Some newBank ->
            bank.Value <- newBank
            refreshStartInfo ()
        | None -> ())
    restartButton.Click.Add(fun _ ->
        session.Value <- None
        results.Value <- []
        scoreSummary.Value <- None
        refreshStartInfo ()
        showScreen startScreen)
    exitButton1.Click.Add(fun _ -> form.Close())
    exitButton2.Click.Add(fun _ -> form.Close())

    // Enter key = Next (on the question screen only)
    answerBox.KeyDown.Add(fun e ->
        if e.KeyCode = Keys.Enter then
            e.SuppressKeyPress <- true
            nextButton.PerformClick())

    form.Controls.AddRange([| startScreen :> Control; quizScreen :> Control; resultScreen :> Control |])
    refreshStartInfo ()
    showScreen startScreen
    form
