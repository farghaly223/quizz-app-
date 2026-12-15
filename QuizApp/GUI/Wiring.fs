module QuizApp.GUI.Wiring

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

/// Result of answering one question (what the results screen shows).
type AnswerResult =
    { Question: Question
      GivenAnswer: string
      IsCorrect: bool
      Points: int }

/// STAND-IN for Members 2 + 3: is `answer` correct for `q`?
/// Multiple choice = exact match with the correct choice.
/// Written        = same text ignoring case and surrounding spaces.
let isCorrect (q: Question) (answer: string) : bool =
    let expected = QuestionAccess.getCorrectAnswer q
    match QuestionAccess.getQuestionType q with
    | MultipleChoiceType -> answer = expected
    | WrittenType -> answer.Trim().ToLowerInvariant() = expected.Trim().ToLowerInvariant()

/// Evaluates one answer (correct => full marks, wrong => 0).
let evaluate (q: Question) (answer: string) : AnswerResult =
    let ok = isCorrect q answer
    { Question = q
      GivenAnswer = answer
      IsCorrect = ok
      Points = if ok then QuestionAccess.getMarks q else 0 }

/// Evaluates the whole quiz at submit time. A question with no saved answer is
/// "unanswered": it scores 0 and its GivenAnswer is "".
let evaluateAll (questions: Question list) (answers: Map<QuestionId, string>) : AnswerResult list =
    questions
    |> List.map (fun q ->
        match Map.tryFind (QuestionAccess.getId q) answers with
        | Some a -> evaluate q a
        | None -> { Question = q; GivenAnswer = ""; IsCorrect = false; Points = 0 })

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
let startSession (bank: QuestionStore) : Question list =
    match QuizSession.start bank with
    | Ok session -> session.Questions
    | Error _ -> []
