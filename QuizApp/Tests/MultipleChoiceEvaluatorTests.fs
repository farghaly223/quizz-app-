module QuizApp.Tests.MultipleChoiceEvaluatorTests

open Xunit
open QuizApp.Core
open QuizApp.Evaluation

let private mcq =
    QuestionBuilder.multipleChoice 1 "2 + 2 = ?" [ "3"; "4"; "5" ] "4" 2 "Math" Easy

let private written =
    QuestionBuilder.written 2 "Name the LIFO structure." "Stack" 2 "DS" Easy

let private unwrap result =
    match result with
    | Ok r -> r
    | Error e -> failwithf "Unexpected error: %A" e

[<Fact>]
let ``correct answer gives full marks`` () =
    let r = MultipleChoiceEvaluator.evaluate mcq (Some "4") |> unwrap
    Assert.True r.IsCorrect
    Assert.True r.IsAnswered
    Assert.Equal(2, r.Score)

[<Fact>]
let ``wrong answer gives zero`` () =
    let r = MultipleChoiceEvaluator.evaluate mcq (Some "3") |> unwrap
    Assert.False r.IsCorrect
    Assert.True r.IsAnswered
    Assert.Equal(0, r.Score)

[<Fact>]
let ``no answer is unanswered`` () =
    let r = MultipleChoiceEvaluator.evaluate mcq None |> unwrap
    Assert.False r.IsAnswered
    Assert.False r.IsCorrect
    Assert.Equal(0, r.Score)

[<Fact>]
let ``blank answer is treated as unanswered`` () =
    let r = MultipleChoiceEvaluator.evaluate mcq (Some "   ") |> unwrap
    Assert.False r.IsAnswered
    Assert.Equal(0, r.Score)

[<Fact>]
let ``spaces and letter case are ignored`` () =
    let r = MultipleChoiceEvaluator.evaluate mcq (Some "  4 ") |> unwrap
    Assert.True r.IsCorrect

[<Fact>]
let ``max score equals question marks`` () =
    let r = MultipleChoiceEvaluator.evaluate mcq (Some "3") |> unwrap
    Assert.Equal(2, r.MaxScore)

[<Fact>]
let ``written question is rejected`` () =
    let result = MultipleChoiceEvaluator.evaluate written (Some "Stack")
    Assert.Equal(Error(NotMultipleChoice 2), result)

[<Fact>]
let ``evaluateAll ignores written questions and matches by id`` () =
    let answers = Map.ofList [ 1, "4"; 2, "Stack" ]
    let results = MultipleChoiceEvaluator.evaluateAll [ mcq; written ] answers
    Assert.Equal(1, results.Length)
    Assert.Equal(2, results.Head.Score)