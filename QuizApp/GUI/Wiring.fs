module QuizApp.GUI.Wiring

// =====================================================================
// Wiring.fs - the ONLY place where the GUI touches quiz logic.
// The GUI (Member 5) never decides by itself whether an answer is right.
// This file connects the modules in the order the data flows:
//
//   startSession  -> Member 6  QuizSession            (questions + saved answers)
//   evaluate      -> Member 2  MultipleChoiceEvaluator (multiple choice)
//                 -> Member 3  WrittenEvaluator        (written)
//   summarize     -> Member 4  ScoreCalculator         (score + statistics)
//
// It has no Windows Forms code, so Tests/IntegrationTests.fs can test it.
// =====================================================================

open QuizApp.Core
open QuizApp.Session
open QuizApp.Evaluation
open QuizApp.Scoring

/// Result of answering one question (what the results screen shows).
/// GivenAnswer is "" when the student did not answer.
type AnswerResult =
    { Question: Question
      GivenAnswer: string
      IsCorrect: bool
      Points: int }

/// Starts a new quiz session with every question in the bank, ordered by ID.
let startSession (bank: QuestionStore) : Result<QuizSession, SessionError> =
    QuizSession.start bank

/// Evaluates one answer (None = not answered) with the evaluator for its question type.
let evaluate (q: Question) (answer: string option) : AnswerResult =
    let unanswered = { Question = q; GivenAnswer = ""; IsCorrect = false; Points = 0 }
    match QuestionAccess.getQuestionType q with
    | MultipleChoiceType ->
        match MultipleChoiceEvaluator.evaluate q answer with
        | Ok r ->
            { Question = q; GivenAnswer = defaultArg r.StudentAnswer ""
              IsCorrect = r.IsCorrect; Points = r.Score }
        | Error (NotMultipleChoice _) -> unanswered   // cannot happen: the type was checked above
    | WrittenType ->
        match WrittenEvaluator.evaluate q answer with
        | Ok r ->
            { Question = q; GivenAnswer = defaultArg r.StudentAnswer ""
              IsCorrect = r.IsCorrect; Points = r.Score }
        | Error (NotWritten _) -> unanswered          // cannot happen: the type was checked above

/// Evaluates the whole quiz at submit time, in question order.
let evaluateAll (questions: Question list) (answers: Map<QuestionId, string>) : AnswerResult list =
    questions
    |> List.map (fun q -> evaluate q (Map.tryFind (QuestionAccess.getId q) answers))

/// True if the user gave an answer to this question.
let isAnswered (r: AnswerResult) : bool = r.GivenAnswer <> ""

/// Converts the results into Member 4's scoring contract and builds
/// the single source of truth for the final score and statistics.
let summarize (results: AnswerResult list) : ResultSummary =
    results
    |> List.map (fun r ->
        { Question = r.Question
          StudentAnswer = if isAnswered r then Some r.GivenAnswer else None
          EarnedMarks = r.Points
          IsCorrect = r.IsCorrect })
    |> ScoreCalculator.generateSummary

/// Maximum points possible for these questions (shown on the start screen).
let maxScore (questions: Question list) : int =
    questions |> List.sumBy QuestionAccess.getMarks
