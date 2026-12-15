namespace QuizApp.Session

open System
open QuizApp.Core

/// Immutable state for one quiz attempt. Answers are keyed by question ID,
/// so navigation never loses a response.
type QuizSession =
    { Questions: Question list
      CurrentIndex: int
      Answers: Map<QuestionId, string>
      IsSubmitted: bool }

type SessionError =
    | NoQuestions
    | SessionAlreadySubmitted
    | NoPreviousQuestion
    | NoNextQuestion
    | InvalidQuestionIndex of int

module QuizSession =
    let start (bank: QuestionStore) : Result<QuizSession, SessionError> =
        let questions = QuestionBank.getAllQuestions bank
        if List.isEmpty questions then Error NoQuestions
        else Ok { Questions = questions; CurrentIndex = 0; Answers = Map.empty; IsSubmitted = false }

    let questionCount (session: QuizSession) = List.length session.Questions
    let currentQuestion (session: QuizSession) = List.tryItem session.CurrentIndex session.Questions
    let answeredCount (session: QuizSession) = Map.count session.Answers

    let answer (questionId: QuestionId) (value: string) (session: QuizSession) =
        if session.IsSubmitted then Error SessionAlreadySubmitted
        elif not (session.Questions |> List.exists (fun q -> q.Id = questionId)) then
            Error (InvalidQuestionIndex questionId)
        else
            let answers =
                if String.IsNullOrWhiteSpace value then Map.remove questionId session.Answers
                else Map.add questionId (value.Trim()) session.Answers
            Ok { session with Answers = answers }

    let goTo (index: int) (session: QuizSession) =
        if session.IsSubmitted then Error SessionAlreadySubmitted
        elif index < 0 || index >= questionCount session then Error (InvalidQuestionIndex index)
        else Ok { session with CurrentIndex = index }

    let next session =
        if session.CurrentIndex + 1 >= questionCount session then Error NoNextQuestion
        else goTo (session.CurrentIndex + 1) session

    let previous session =
        if session.CurrentIndex = 0 then Error NoPreviousQuestion
        else goTo (session.CurrentIndex - 1) session

    let submit (session: QuizSession) =
        if session.IsSubmitted then Error SessionAlreadySubmitted
        else Ok { session with IsSubmitted = true }

    let unansweredQuestions (session: QuizSession) =
        session.Questions |> List.filter (fun q -> not (Map.containsKey q.Id session.Answers))
