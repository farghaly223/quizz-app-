namespace QuizApp.Evaluation

open System
open QuizApp.Core
open QuizApp.Core.QuestionAccess

/// نتيجة تصحيح سؤال MCQ واحد
type McResult =
    { QuestionId: QuestionId
      StudentAnswer: string option
      CorrectAnswer: string
      IsAnswered: bool
      IsCorrect: bool
      Score: int
      MaxScore: int }

type EvaluationError =
    | NotMultipleChoice of QuestionId

module MultipleChoiceEvaluator =

    let private sameAnswer (a: string) (b: string) =
        String.Equals(a.Trim(), b.Trim(), StringComparison.OrdinalIgnoreCase)

    /// تصحيح سؤال واحد. None أو نص فاضي = الطالب ما جاوبش.
    let evaluate (question: Question) (studentAnswer: string option)
        : Result<McResult, EvaluationError> =
        match getQuestionType question with
        | WrittenType -> Error(NotMultipleChoice(getId question))
        | MultipleChoiceType ->
            let correct = getCorrectAnswer question
            let marks = getMarks question

            let answer =
                studentAnswer |> Option.filter (fun a -> not (String.IsNullOrWhiteSpace a))

            let isCorrect =
                match answer with
                | Some a -> sameAnswer a correct
                | None -> false

            Ok
                { QuestionId = getId question
                  StudentAnswer = answer
                  CorrectAnswer = correct
                  IsAnswered = answer.IsSome
                  IsCorrect = isCorrect
                  Score = if isCorrect then marks else 0
                  MaxScore = marks }

    /// تصحيح كل أسئلة الـ MCQ مرة واحدة. الأسئلة المقالية بتتجاهل.
    let evaluateAll (questions: Question list) (answers: Map<QuestionId, string>)
        : McResult list =
        questions
        |> List.choose (fun q ->
            match evaluate q (Map.tryFind (getId q) answers) with
            | Ok result -> Some result
            | Error _ -> None)