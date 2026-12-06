module QuizApp.Tests.ScoreTests

open Xunit
open QuizApp.Core
open QuizApp.Core.QuestionBuilder
open QuizApp.Scoring
open QuizApp.Scoring.ScoreCalculator

let private shouldEqual (expected: 'a) (actual: 'a) = Assert.Equal<'a>(expected, actual)

let private q1 = multipleChoice 1 "2 + 2 = ?" [ "3"; "4" ] "4" 2 "Math" Easy
let private q2 = multipleChoice 2 "Capital of Egypt?" [ "Cairo"; "Alex" ] "Cairo" 3 "Geography" Medium
let private q3 = written 3 "Define LIFO." "Stack" 5 "Data Structures" Hard

[<Fact>]
let ``isUnanswered detects None, empty, and whitespace answers`` () =
    shouldEqual true (isUnanswered None)
    shouldEqual true (isUnanswered (Some ""))
    shouldEqual true (isUnanswered (Some "   "))
    shouldEqual false (isUnanswered (Some "4"))

[<Fact>]
let ``calculateTotalScore sums earned marks correctly`` () =
    let results =
        [ { Question = q1; StudentAnswer = Some "4"; EarnedMarks = 2; IsCorrect = true }
          { Question = q2; StudentAnswer = Some "Alex"; EarnedMarks = 0; IsCorrect = false }
          { Question = q3; StudentAnswer = Some "Stack"; EarnedMarks = 5; IsCorrect = true } ]
    shouldEqual 7 (calculateTotalScore results)

[<Fact>]
let ``calculateTotalScore ignores negative earned marks`` () =
    let results =
        [ { Question = q1; StudentAnswer = Some "4"; EarnedMarks = -3; IsCorrect = false }
          { Question = q2; StudentAnswer = Some "Cairo"; EarnedMarks = 3; IsCorrect = true } ]
    shouldEqual 3 (calculateTotalScore results)

[<Fact>]
let ``calculateMaxScore sums question marks from QuestionAccess`` () =
    let results =
        [ { Question = q1; StudentAnswer = None; EarnedMarks = 0; IsCorrect = false }
          { Question = q2; StudentAnswer = None; EarnedMarks = 0; IsCorrect = false }
          { Question = q3; StudentAnswer = None; EarnedMarks = 0; IsCorrect = false } ]
    shouldEqual 10 (calculateMaxScore results)

[<Fact>]
let ``calculatePercentage computes exact percentage`` () =
    shouldEqual 75.0 (calculatePercentage 15 20)
    shouldEqual 100.0 (calculatePercentage 10 10)
    shouldEqual 0.0 (calculatePercentage 0 10)

[<Fact>]
let ``calculatePercentage handles zero or negative maxScore safely`` () =
    shouldEqual 0.0 (calculatePercentage 0 0)
    shouldEqual 0.0 (calculatePercentage 5 0)
    shouldEqual 0.0 (calculatePercentage 5 -10)

[<Fact>]
let ``countCorrect, countWrong, and countUnanswered partition all results`` () =
    let results =
        [ { Question = q1; StudentAnswer = Some "4"; EarnedMarks = 2; IsCorrect = true }
          { Question = q2; StudentAnswer = Some "Alex"; EarnedMarks = 0; IsCorrect = false }
          { Question = q3; StudentAnswer = None; EarnedMarks = 0; IsCorrect = false } ]
    shouldEqual 1 (countCorrect results)
    shouldEqual 1 (countWrong results)
    shouldEqual 1 (countUnanswered results)

[<Fact>]
let ``Unanswered question is not counted as wrong even if IsCorrect is false`` () =
    let results =
        [ { Question = q1; StudentAnswer = Some "   "; EarnedMarks = 0; IsCorrect = false } ]
    shouldEqual 0 (countCorrect results)
    shouldEqual 0 (countWrong results)
    shouldEqual 1 (countUnanswered results)

[<Fact>]
let ``generateSummary builds complete passing summary`` () =
    let results =
        [ { Question = q1; StudentAnswer = Some "4"; EarnedMarks = 2; IsCorrect = true }
          { Question = q2; StudentAnswer = Some "Cairo"; EarnedMarks = 3; IsCorrect = true }
          { Question = q3; StudentAnswer = None; EarnedMarks = 0; IsCorrect = false } ]
    let summary = generateSummary results
    shouldEqual 3 summary.TotalQuestions
    shouldEqual 2 summary.CorrectCount
    shouldEqual 0 summary.WrongCount
    shouldEqual 1 summary.UnansweredCount
    shouldEqual 5 summary.StudentScore
    shouldEqual 10 summary.MaxScore
    shouldEqual 50.0 summary.Percentage
    shouldEqual true summary.Passed

[<Fact>]
let ``generateSummary marks score below 50 percent as failed`` () =
    let results =
        [ { Question = q1; StudentAnswer = Some "4"; EarnedMarks = 2; IsCorrect = true }
          { Question = q2; StudentAnswer = Some "Alex"; EarnedMarks = 0; IsCorrect = false }
          { Question = q3; StudentAnswer = Some "Queue"; EarnedMarks = 0; IsCorrect = false } ]
    let summary = generateSummary results
    shouldEqual 20.0 summary.Percentage
    shouldEqual false summary.Passed

[<Fact>]
let ``generateSummary handles empty results list safely`` () =
    let summary = generateSummary []
    shouldEqual 0 summary.TotalQuestions
    shouldEqual 0 summary.CorrectCount
    shouldEqual 0 summary.WrongCount
    shouldEqual 0 summary.UnansweredCount
    shouldEqual 0 summary.StudentScore
    shouldEqual 0 summary.MaxScore
    shouldEqual 0.0 summary.Percentage
    shouldEqual false summary.Passed

[<Fact>]
let ``scoreByCategory groups earned and max marks per category`` () =
    let results =
        [ { Question = q1; StudentAnswer = Some "4"; EarnedMarks = 2; IsCorrect = true }
          { Question = q3; StudentAnswer = Some "Queue"; EarnedMarks = 0; IsCorrect = false } ]
    let breakdown = scoreByCategory results
    shouldEqual (2, 2) breakdown.["Math"]
    shouldEqual (0, 5) breakdown.["Data Structures"]

[<Fact>]
let ``scoreByDifficulty groups earned and max marks per difficulty`` () =
    let results =
        [ { Question = q1; StudentAnswer = Some "4"; EarnedMarks = 2; IsCorrect = true }
          { Question = q2; StudentAnswer = Some "Cairo"; EarnedMarks = 3; IsCorrect = true } ]
    let breakdown = scoreByDifficulty results
    shouldEqual (2, 2) breakdown.[Easy]
    shouldEqual (3, 3) breakdown.[Medium]
