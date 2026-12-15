module QuizApp.Tests.WrittenEvaluatorTests

open Xunit
open QuizApp.Core
open QuizApp.Evaluation

let private writtenWith (expected: string) =
    QuestionBuilder.written 14 "Which feature uses match ... with?" expected 3 "F#" Medium

let private question = writtenWith "Pattern Matching"

let private mcq =
    QuestionBuilder.multipleChoice 1 "2 + 2 = ?" [ "3"; "4" ] "4" 2 "Math" Easy

let private evaluate (q: Question) (answer: string option) : WrittenResult =
    match WrittenEvaluator.evaluate q answer with
    | Ok result -> result
    | Error error -> failwithf "Unexpected error: %A" error

// ---------------- Correct / wrong ----------------

[<Fact>]
let ``correct answer gives full marks`` () =
    let r = evaluate question (Some "Pattern Matching")
    Assert.True r.IsCorrect
    Assert.True r.IsAnswered
    Assert.Equal(3, r.Score)

[<Fact>]
let ``wrong answer gives zero but still reports the maximum`` () =
    let r = evaluate question (Some "Recursion")
    Assert.False r.IsCorrect
    Assert.True r.IsAnswered
    Assert.Equal(0, r.Score)
    Assert.Equal(3, r.MaxScore)

[<Fact>]
let ``result keeps what the student typed and the expected answer`` () =
    let r = evaluate question (Some "  PATTERN matching ")
    Assert.Equal(Some "  PATTERN matching ", r.StudentAnswer)
    Assert.Equal("Pattern Matching", r.CorrectAnswer)
    Assert.Equal(14, r.QuestionId)

// ---------------- Empty answers ----------------

[<Fact>]
let ``no answer is unanswered`` () =
    let r = evaluate question None
    Assert.False r.IsAnswered
    Assert.False r.IsCorrect
    Assert.Equal(0, r.Score)

[<Theory>]
[<InlineData("")>]
[<InlineData("   ")>]
[<InlineData("\t\n")>]
let ``blank answer is unanswered`` (blank: string) =
    let r = evaluate question (Some blank)
    Assert.False r.IsAnswered
    Assert.Equal(None, r.StudentAnswer)
    Assert.Equal(0, r.Score)

// ---------------- Differences that are ignored ----------------

[<Theory>]
[<InlineData("pattern matching")>]
[<InlineData("PATTERN MATCHING")>]
[<InlineData("  Pattern   Matching  ")>]
[<InlineData("pattern-matching")>]
[<InlineData("Pattern Matching.")>]
[<InlineData("\"Pattern Matching\".")>]
[<InlineData("the pattern matching")>]
let ``same answer written differently is correct`` (answer: string) =
    Assert.True((evaluate question (Some answer)).IsCorrect)

// ---------------- Differences that matter ----------------

[<Theory>]
[<InlineData("Pattern")>]
[<InlineData("not pattern matching")>]
[<InlineData("patternmatching")>]
[<InlineData("Patern Matching")>]
let ``incomplete, longer or misspelled answer is wrong`` (answer: string) =
    Assert.False((evaluate question (Some answer)).IsCorrect)

[<Theory>]
[<InlineData("C#", "C")>]
[<InlineData("C++", "C")>]
[<InlineData("-5", "5")>]
[<InlineData("5!", "5")>]
[<InlineData("3.14", "314")>]
[<InlineData(".NET", "NET")>]
let ``symbols that change the meaning are kept`` (expected: string, answer: string) =
    Assert.False((evaluate (writtenWith expected) (Some answer)).IsCorrect)
    Assert.True((evaluate (writtenWith expected) (Some expected)).IsCorrect)

[<Fact>]
let ``single letter answer is not removed as an article`` () =
    Assert.True((evaluate (writtenWith "A") (Some "a")).IsCorrect)

[<Fact>]
let ``answer with only punctuation is answered but wrong`` () =
    let r = evaluate question (Some "...")
    Assert.True r.IsAnswered
    Assert.False r.IsCorrect

// ---------------- Wrong question type / many questions ----------------

[<Fact>]
let ``multiple-choice question is rejected`` () =
    Assert.Equal(Error(NotWritten 1), WrittenEvaluator.evaluate mcq (Some "4"))

[<Fact>]
let ``evaluateAll ignores multiple-choice questions and matches by id`` () =
    let answers = Map.ofList [ 1, "4"; 14, "pattern matching" ]
    let results = WrittenEvaluator.evaluateAll [ mcq; question ] answers
    Assert.Equal<int list>([ 14 ], results |> List.map (fun r -> r.QuestionId))
    Assert.Equal(3, results.Head.Score)

[<Fact>]
let ``every sample written question accepts its own expected answer`` () =
    for q in SampleQuestions.bank |> QuestionBank.getQuestionsByType WrittenType do
        let r = evaluate q (Some(QuestionAccess.getCorrectAnswer q))
        Assert.True r.IsCorrect
        Assert.Equal(QuestionAccess.getMarks q, r.Score)
