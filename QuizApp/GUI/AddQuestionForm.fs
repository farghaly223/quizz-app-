module QuizApp.GUI.AddQuestionForm

// =====================================================================
// AddQuestionForm.fs - dialog that lets the user add a question to the bank.
// Multiple choice: type up to 4 choices (one box each) and tick the circle
// next to the correct one. Written: type the expected answer.
// All checking is done by Core (QuestionBank.addQuestion); this file only
// collects the input and shows Core's error messages.
// =====================================================================

open System
open System.Drawing
open System.Windows.Forms
open QuizApp.Core

/// Shows the dialog. Returns Some newBank if a question was added, None if cancelled.
let show (owner: IWin32Window) (bank: QuestionStore) : QuestionStore option =
    let result : QuestionStore option ref = ref None
    let currentBank = ref bank

    use dlg = new Form(Text = "Add a question", Size = Size(580, 690), StartPosition = FormStartPosition.CenterParent,
                       FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false,
                       BackColor = Theme.background, ForeColor = Theme.textDark)
    dlg.Font <- new Font("Segoe UI", 10.0f)

    let nextId =
        if Map.isEmpty bank then 1 else (bank |> Map.toList |> List.map fst |> List.max) + 1

    let mkLabel (text: string) (left: int) (top: int) (width: int) =
        new Label(Text = text, Left = left, Top = top, Width = width, Height = 24)

    // ---- type + id ----
    let typeBox = new ComboBox(Left = 20, Top = 38, Width = 200, DropDownStyle = ComboBoxStyle.DropDownList)
    typeBox.Items.AddRange([| box "Multiple choice"; box "Written" |])
    typeBox.SelectedIndex <- 0
    let idBox = new NumericUpDown(Left = 400, Top = 38, Width = 120, Minimum = 0M, Maximum = 100000M, Value = decimal nextId)

    // ---- question text ----
    let textBox = new TextBox(Left = 20, Top = 100, Width = 500, Height = 70, Multiline = true)

    // ---- multiple choice: 4 rows, each = radio (correct?) + text box ----
    let choicesTitle = mkLabel "Choices (leave unused boxes empty) - tick the CORRECT one:" 20 182 500
    let radios = [ for i in 0 .. 3 -> new RadioButton(Left = 22, Top = 218 + i * 40, Width = 24, Height = 28) ]
    let boxes = [ for i in 0 .. 3 -> new TextBox(Left = 52, Top = 216 + i * 40, Width = 468) ]

    // ---- written: expected answer ----
    let expectedLabel = mkLabel "Expected answer:" 20 182 500
    let expectedBox = new TextBox(Left = 20, Top = 216, Width = 500)

    // ---- marks / category / difficulty ----
    let marksBox = new NumericUpDown(Left = 20, Top = 412, Width = 100, Minimum = 0M, Maximum = 100M, Value = 1M)
    let categoryBox = new TextBox(Left = 150, Top = 412, Width = 200, Text = "General")
    let diffBox = new ComboBox(Left = 380, Top = 412, Width = 140, DropDownStyle = ComboBoxStyle.DropDownList)
    diffBox.Items.AddRange([| box "Easy"; box "Medium"; box "Hard" |])
    diffBox.SelectedIndex <- 0

    let errorLabel = new Label(Left = 20, Top = 460, Width = 500, Height = 80, ForeColor = Theme.danger)
    let addButton = new Button(Text = "Add question", Left = 270, Top = 560, Width = 140, Height = 40)
    let cancelButton = new Button(Text = "Cancel", Left = 420, Top = 560, Width = 100, Height = 40,
                                  DialogResult = DialogResult.Cancel)
    Theme.stylePrimary addButton
    Theme.styleSecondary cancelButton

    let applyType () =
        let mc = (typeBox.SelectedIndex = 0)
        choicesTitle.Visible <- mc
        for r in radios do r.Visible <- mc
        for b in boxes do b.Visible <- mc
        expectedLabel.Visible <- not mc
        expectedBox.Visible <- not mc
    typeBox.SelectedIndexChanged.Add(fun _ -> applyType ())
    applyType ()

    addButton.Click.Add(fun _ ->
        let difficulty =
            match diffBox.SelectedIndex with
            | 1 -> Medium
            | 2 -> Hard
            | _ -> Easy
        let category = if String.IsNullOrWhiteSpace categoryBox.Text then "General" else categoryBox.Text.Trim()
        let qid = int idBox.Value
        let marks = int marksBox.Value

        let built : Result<Question, string> =
            if typeBox.SelectedIndex = 0 then
                // only the rows that have text count as choices
                let filled =
                    List.zip radios boxes
                    |> List.filter (fun (_, b) -> not (String.IsNullOrWhiteSpace b.Text))
                let choices = filled |> List.map (fun (_, b) -> b.Text.Trim())
                match filled |> List.tryFind (fun (r, _) -> r.Checked) with
                | None -> Error "Tick the circle next to the correct choice."
                | Some (_, correctBox) ->
                    Ok (QuestionBuilder.multipleChoice qid textBox.Text choices (correctBox.Text.Trim()) marks category difficulty)
            else
                Ok (QuestionBuilder.written qid textBox.Text (expectedBox.Text.Trim()) marks category difficulty)

        match built with
        | Error message -> errorLabel.Text <- message
        | Ok question ->
            match QuestionBank.addQuestion question currentBank.Value with
            | Ok newBank ->
                currentBank.Value <- newBank
                result.Value <- Some newBank
                MessageBox.Show(dlg, "Question added.", "Quiz", MessageBoxButtons.OK, MessageBoxIcon.Information) |> ignore
                dlg.DialogResult <- DialogResult.OK
                dlg.Close()
            | Error err ->
                // Core produces the human-readable message
                errorLabel.Text <- QuestionBank.describeBankError err)

    dlg.Controls.AddRange(
        [| mkLabel "Type:" 20 15 200 :> Control
           typeBox :> Control
           mkLabel "ID:" 400 15 100 :> Control
           idBox :> Control
           mkLabel "Question text:" 20 75 300 :> Control
           textBox :> Control
           choicesTitle :> Control
           expectedLabel :> Control
           expectedBox :> Control
           mkLabel "Marks:" 20 388 100 :> Control
           marksBox :> Control
           mkLabel "Category:" 150 388 100 :> Control
           categoryBox :> Control
           mkLabel "Difficulty:" 380 388 100 :> Control
           diffBox :> Control
           errorLabel :> Control
           addButton :> Control
           cancelButton :> Control |])
    dlg.Controls.AddRange([| for r in radios -> r :> Control |])
    dlg.Controls.AddRange([| for b in boxes -> b :> Control |])
    dlg.AcceptButton <- addButton
    dlg.CancelButton <- cancelButton

    dlg.ShowDialog(owner) |> ignore
    result.Value