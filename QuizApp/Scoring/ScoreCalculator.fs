namespace QuizApp.Scoring

open System
open QuizApp.Core

// =====================================================================
// ScoreCalculator.fs - Score & Statistics Module (Member 4)
// Depends ONLY on QuizApp.Core (Models.fs)
// =====================================================================

/// Represents the evaluation result of a single question.
type QuestionResult =
    { Question: Question
      StudentAnswer: string option
      EarnedMarks: int
      IsCorrect: bool }

/// Final summary of the student's quiz attempt (ready for GUI display).
type ResultSummary =
    { TotalQuestions: int
      CorrectCount: int
      WrongCount: int
      UnansweredCount: int
      StudentScore: int
      MaxScore: int
      Percentage: float
      Passed: bool }

module ScoreCalculator =

    /// Checks whether a student answer is considered unanswered (None, empty, or whitespace).
    let isUnanswered (answer: string option) : bool =
        match answer with
        | None -> true
        | Some text -> String.IsNullOrWhiteSpace(text)

    /// Calculates the total marks earned by the student (clamped at 0 minimum).
    let calculateTotalScore (results: QuestionResult list) : int =
        results
        |> List.sumBy (fun r -> max 0 r.EarnedMarks)

    /// Calculates the maximum possible score using QuestionAccess.getMarks.
    let calculateMaxScore (results: QuestionResult list) : int =
        results
        |> List.sumBy (fun r -> QuestionAccess.getMarks r.Question)

    /// Calculates the final percentage (0.0 to 100.0). Safely handles division by zero.
    let calculatePercentage (studentScore: int) (maxScore: int) : float =
        if maxScore <= 0 then
            0.0
        else
            let raw = (float studentScore / float maxScore) * 100.0
            Math.Round(raw, 2)

    /// Counts how many questions were answered correctly.
    let countCorrect (results: QuestionResult list) : int =
        results
        |> List.filter (fun r -> not (isUnanswered r.StudentAnswer) && r.IsCorrect)
        |> List.length

    /// Counts how many answered questions were wrong.
    let countWrong (results: QuestionResult list) : int =
        results
        |> List.filter (fun r -> not (isUnanswered r.StudentAnswer) && not r.IsCorrect)
        |> List.length

    /// Counts how many questions were left unanswered.
    let countUnanswered (results: QuestionResult list) : int =
        results
        |> List.filter (fun r -> isUnanswered r.StudentAnswer)
        |> List.length

    /// Builds the complete ResultSummary record (default pass threshold = 50.0%).
    let generateSummaryWithThreshold (passThreshold: float) (results: QuestionResult list) : ResultSummary =
        let total = List.length results
        let unanswered = countUnanswered results
        let correct = countCorrect results
        let wrong = countWrong results
        let studentScore = calculateTotalScore results
        let maxScore = calculateMaxScore results
        let percentage = calculatePercentage studentScore maxScore

        { TotalQuestions = total
          CorrectCount = correct
          WrongCount = wrong
          UnansweredCount = unanswered
          StudentScore = studentScore
          MaxScore = maxScore
          Percentage = percentage
          Passed = maxScore > 0 && percentage >= passThreshold }

    /// Builds the complete ResultSummary with standard 50% passing grade.
    let generateSummary (results: QuestionResult list) : ResultSummary =
        generateSummaryWithThreshold 50.0 results

    /// Optional helper: calculates earned/max score breakdown by Category.
    let scoreByCategory (results: QuestionResult list) : Map<string, int * int> =
        results
        |> List.groupBy (fun r -> QuestionAccess.getCategory r.Question)
        |> List.map (fun (cat, group) ->
            let earned = calculateTotalScore group
            let total = calculateMaxScore group
            (cat, (earned, total)))
        |> Map.ofList

    /// Optional helper: calculates earned/max score breakdown by Difficulty.
    let scoreByDifficulty (results: QuestionResult list) : Map<Difficulty, int * int> =
        results
        |> List.groupBy (fun r -> QuestionAccess.getDifficulty r.Question)
        |> List.map (fun (diff, group) ->
            let earned = calculateTotalScore group
            let total = calculateMaxScore group
            (diff, (earned, total)))
        |> Map.ofList
