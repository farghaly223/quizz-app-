module QuizApp.Tests.IntegrationTests

// =====================================================================
// Runs a complete quiz through every module, in the same order as the GUI:
//   bank -> session -> answers -> submit -> evaluation -> summary
// Uses GUI/Wiring.fs itself, so the code the application runs is tested.
// =====================================================================

open Xunit
open QuizApp.Core
open QuizApp.Session
open QuizApp.Scoring
open QuizApp.GUI

let private ok (result: Result<'a, 'e>) : 'a =
    match result with
    | Ok value -> value
    | Error error -> failwithf "Unexpected error: %A" error

/// Takes a whole quiz: answers each question with `answerFor`, moves with Next, then submits.
let private takeQuiz (bank: QuestionStore) (answerFor: Question -> string) : Wiring.AnswerResult list * ResultSummary =
    let rec loop (session: QuizSession) : QuizSession =
        let q = QuizSession.currentQuestion session |> Option.get
        let answered = session |> QuizSession.answer q.Id (answerFor q) |> ok
        match QuizSession.next answered with
        | Ok moved -> loop moved
        | Error NoNextQuestion -> answered
        | Error error -> failwithf "Unexpected error: %A" error
    let submitted = Wiring.startSession bank |> ok |> loop |> QuizSession.submit |> ok
    let results = Wiring.evaluateAll submitted.Questions submitted.Answers
    results, Wiring.summarize results

let private sample = SampleQuestions.bank

[<Fact>]
let ``all correct answers give 100 percent`` () =
    let _, summary = takeQuiz sample QuestionAccess.getCorrectAnswer
    Assert.Equal(15, summary.CorrectCount)
    Assert.Equal(27, summary.MaxScore)
    Assert.Equal(27, summary.StudentScore)
    Assert.Equal(100.0, summary.Percentage)
    Assert.True summary.Passed

[<Fact>]
let ``empty quiz scores zero and every question is unanswered`` () =
    let _, summary = takeQuiz sample (fun _ -> "")
    Assert.Equal(15, summary.UnansweredCount)
    Assert.Equal(0, summary.WrongCount)
    Assert.Equal(0, summary.StudentScore)
    Assert.False summary.Passed

[<Fact>]
let ``correct, wrong and unanswered questions are counted separately`` () =
    // multiple choice: correct | 11, 12: wrong | 13: blank | 14, 15: correct
    let answerFor (q: Question) =
        match q.Id with
        | 11 | 12 -> "I do not know"
        | 13 -> "  "
        | _ -> QuestionAccess.getCorrectAnswer q
    let _, summary = takeQuiz sample answerFor
    Assert.Equal(12, summary.CorrectCount)
    Assert.Equal(2, summary.WrongCount)
    Assert.Equal(1, summary.UnansweredCount)
    Assert.Equal(20, summary.StudentScore)

[<Fact>]
let ``written answers go through the written evaluator`` () =
    // the old stand-in comparison (trim + ignore case) would mark this wrong
    let answerFor (q: Question) = if q.Id = 14 then "pattern-matching." else ""
    let results, summary = takeQuiz sample answerFor
    let result = results |> List.find (fun r -> r.Question.Id = 14)
    Assert.True result.IsCorrect
    Assert.Equal(3, result.Points)
    Assert.Equal(3, summary.StudentScore)

[<Fact>]
let ``a question added to the bank is asked and evaluated`` () =
    let bank = sample |> QuestionBank.addQuestion (QuestionBuilder.written 16 "Capital of Egypt?" "Cairo" 5 "General" Easy) |> ok
    let _, summary = takeQuiz bank (fun q -> if q.Id = 16 then "cairo" else "")
    Assert.Equal(16, summary.TotalQuestions)
    Assert.Equal(5, summary.StudentScore)
