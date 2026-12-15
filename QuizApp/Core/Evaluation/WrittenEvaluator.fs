namespace QuizApp.Evaluation

// =====================================================================
// WrittenEvaluator.fs - Written Answer Evaluation (Member 3)
// Compares the student's text with the question's expected answer.
//
// Rules:
//   1. No answer, or only spaces      -> unanswered, 0 marks.
//   2. Same text after normalisation  -> correct, full marks.
//   3. Anything else                  -> wrong, 0 marks (no partial marks).
//
// Normalisation ignores differences that do not change the meaning:
//   letter case            "QUEUE"             = "Queue"
//   extra spaces           "pattern  matching" = "Pattern Matching"
//   hyphen between letters "pattern-matching"  = "Pattern Matching"
//   quotes / end marks     "\"Queue\"."        = "Queue"
//   a leading article      "a queue"           = "Queue"
// Other symbols are kept, because they can change the answer:
//   "C#" is not "C", "-5" is not "5", and "5!" is not "5".
// =====================================================================

open System
open System.Text.RegularExpressions
open QuizApp.Core
open QuizApp.Core.QuestionAccess

/// The result of evaluating one written question (same fields as Member 2's McResult).
type WrittenResult =
    { QuestionId: QuestionId
      StudentAnswer: string option
      CorrectAnswer: string
      IsAnswered: bool
      IsCorrect: bool
      Score: int
      MaxScore: int }

type WrittenEvaluationError =
    | NotWritten of QuestionId

module WrittenEvaluator =

    let private quotes = [| '"'; '\''; '“'; '”'; '‘'; '’'; ' ' |]
    let private endMarks = [| '.'; ','; ';'; ':'; '?'; ' ' |]

    /// Runs one regex replacement. The text comes last so calls can be piped.
    let private replace (pattern: string) (replacement: string) (text: string) : string =
        Regex.Replace(text, pattern, replacement)

    /// Puts an answer in a standard form so that two answers can be compared.
    let normalize (text: string) : string =
        if String.IsNullOrWhiteSpace text then
            ""
        else
            text.ToLowerInvariant()
            |> replace @"(?<=\p{L})-(?=\p{L})" " "      // hyphen between two letters
            |> replace @"\s+" " "                       // repeated spaces, tabs, new lines
            |> fun s -> s.Trim(quotes).TrimEnd(endMarks).Trim(quotes)
            |> replace @"^(a|an|the) (?=\S)" ""         // one leading article

    /// True when both texts are the same answer after normalisation.
    /// A text with nothing left after normalisation never matches.
    let private sameAnswer (student: string) (expected: string) : bool =
        let normalized = normalize student
        normalized <> "" && normalized = normalize expected

    /// Evaluates one written question. None or blank text = the student did not answer.
    let evaluate (question: Question) (studentAnswer: string option)
        : Result<WrittenResult, WrittenEvaluationError> =
        match getQuestionType question with
        | MultipleChoiceType -> Error(NotWritten(getId question))
        | WrittenType ->
            let expected = getCorrectAnswer question
            let marks = getMarks question

            let answer =
                studentAnswer |> Option.filter (fun a -> not (String.IsNullOrWhiteSpace a))

            let isCorrect =
                match answer with
                | Some a -> sameAnswer a expected
                | None -> false

            Ok
                { QuestionId = getId question
                  StudentAnswer = answer
                  CorrectAnswer = expected
                  IsAnswered = answer.IsSome
                  IsCorrect = isCorrect
                  Score = if isCorrect then marks else 0
                  MaxScore = marks }

    /// Evaluates every written question at once. Multiple-choice questions are skipped.
    let evaluateAll (questions: Question list) (answers: Map<QuestionId, string>)
        : WrittenResult list =
        questions
        |> List.choose (fun q ->
            match evaluate q (Map.tryFind (getId q) answers) with
            | Ok result -> Some result
            | Error _ -> None)
