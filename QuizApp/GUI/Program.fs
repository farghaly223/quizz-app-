module QuizApp.GUI.Program

open System
open System.Windows.Forms

[<EntryPoint; STAThread>]
let main _ =
    Application.EnableVisualStyles()
    Application.SetCompatibleTextRenderingDefault false
    // The GUI quizzes on Member 1's sample bank (10 multiple choice + 5 written).
    Application.Run(MainForm.create QuizApp.Core.SampleQuestions.bank)
    0