module QuizApp.GUI.Wiring

open System

// =====================================================================
// Wiring.fs - the ONLY place where the GUI touches quiz logic.
// The GUI (Member 5) never decides by itself whether an answer is right:
// it calls the functions below. Today they are small stand-ins so the GUI
// runs on its own; when Members 2 (MC evaluation), 3 (written evaluation),
// 4 (score) and 6 (session) push their code, replace the bodies here with
// calls to their functions. MainForm.fs does not need to change.
// =====================================================================

open QuizApp.Core
open QuizApp.Session
open QuizApp.Evaluation
open QuizApp.Scoring

/// Result of answering one question (what the results screen shows).
type AnswerResult =
    { Question: Question
      GivenAnswer: string
      IsCorrect: bool
      Points: int }

/// Evaluates one question. MCQ uses Member 2's evaluator. Written keeps the
/// existing simple comparison until Member 3's evaluator is available.
let isCorrect (q: Question) (answer: string) : bool =
    match QuestionAccess.getQuestionType q with
    | MultipleChoiceType ->
        match MultipleChoiceEvaluator.evaluate q (Some answer) with
        | Ok result -> result.IsCorrect
        | Error _ -> false
    | WrittenType ->
        let expected = QuestionAccess.getCorrectAnswer q
        answer.Trim().Equals(expected.Trim(), StringComparison.OrdinalIgnoreCase)

/// Evaluates one answer (correct => full marks, wrong => 0).
let evaluate (q: Question) (answer: string) : AnswerResult =
    match QuestionAccess.getQuestionType q with
    | MultipleChoiceType ->
        match MultipleChoiceEvaluator.evaluate q (Some answer) with
        | Ok result ->
            { Question = q; GivenAnswer = defaultArg result.StudentAnswer ""
              IsCorrect = result.IsCorrect; Points = result.Score }
        | Error _ -> { Question = q; GivenAnswer = answer; IsCorrect = false; Points = 0 }
    | WrittenType ->
        let ok = isCorrect q answer
        { Question = q; GivenAnswer = answer; IsCorrect = ok
          Points = if ok then QuestionAccess.getMarks q else 0 }

/// Evaluates the whole quiz at submit time. A question with no saved answer is
/// "unanswered": it scores 0 and its GivenAnswer is "".
let evaluateAll (questions: Question list) (answers: Map<QuestionId, string>) : AnswerResult list =
    questions
    |> List.map (fun q ->
        match Map.tryFind (QuestionAccess.getId q) answers with
        | Some a -> evaluate q a
        | None -> { Question = q; GivenAnswer = ""; IsCorrect = false; Points = 0 })

/// Converts GUI-friendly results into Member 4's scoring contract and builds
/// the single source of truth for the final score and statistics.
let summarize (results: AnswerResult list) : ResultSummary =
    results
    |> List.map (fun result ->
        { Question = result.Question
          StudentAnswer = if String.IsNullOrWhiteSpace result.GivenAnswer then None else Some result.GivenAnswer
          EarnedMarks = result.Points
          IsCorrect = result.IsCorrect })
    |> ScoreCalculator.generateSummary

/// True if the user gave an answer to this question.
let isAnswered (r: AnswerResult) : bool = r.GivenAnswer <> ""

/// STAND-IN for Member 4: total points earned.
let totalScore (results: AnswerResult list) : int = results |> List.sumBy (fun r -> r.Points)

/// Maximum points possible for these questions.
let maxScore (questions: Question list) : int =
    questions |> List.sumBy QuestionAccess.getMarks

/// Score as a percentage (0.0 when there is nothing to score).
let percentage (score: int) (maximum: int) : float =
    if maximum <= 0 then 0.0 else float score * 100.0 / float maximum

/// STAND-IN for Member 6: the questions of a new quiz session (all, ordered by ID).
let startSession (bank: QuestionStore) : Result<QuizSession, SessionError> =
    QuizSession.start bank
