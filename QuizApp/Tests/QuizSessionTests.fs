module QuizApp.Tests.QuizSessionTests

open Xunit
open QuizApp.Core
open QuizApp.Session

let private bank =
    [ QuestionBuilder.multipleChoice 1 "One?" [ "A"; "B" ] "A" 1 "Test" Easy
      QuestionBuilder.written 2 "Two?" "Answer" 2 "Test" Medium ]
    |> QuestionBank.ofList
    |> function Ok value -> value | Error error -> failwithf "%A" error

[<Fact>]
let ``session starts from bank in question id order`` () =
    let session = QuizSession.start bank |> Result.defaultWith (fun e -> failwithf "%A" e)
    Assert.Equal(2, QuizSession.questionCount session)
    Assert.Equal(Some 1, QuizSession.currentQuestion session |> Option.map (fun q -> q.Id))

[<Fact>]
let ``answers persist while navigating and blank removes answer`` () =
    let session = QuizSession.start bank |> Result.defaultWith (fun e -> failwithf "%A" e)
    let session = QuizSession.answer 1 "A" session |> Result.defaultWith (fun e -> failwithf "%A" e)
    let session = QuizSession.next session |> Result.defaultWith (fun e -> failwithf "%A" e)
    let session = QuizSession.previous session |> Result.defaultWith (fun e -> failwithf "%A" e)
    Assert.Equal(Some "A", Map.tryFind 1 session.Answers)
    let session = QuizSession.answer 1 "   " session |> Result.defaultWith (fun e -> failwithf "%A" e)
    Assert.False(Map.containsKey 1 session.Answers)

[<Fact>]
let ``submit locks session and identifies unanswered`` () =
    let session = QuizSession.start bank |> Result.defaultWith (fun e -> failwithf "%A" e)
    let session = QuizSession.answer 1 "A" session |> Result.defaultWith (fun e -> failwithf "%A" e)
    let session = QuizSession.submit session |> Result.defaultWith (fun e -> failwithf "%A" e)
    Assert.Equal<int list>([ 2 ], QuizSession.unansweredQuestions session |> List.map (fun q -> q.Id))
    Assert.Equal(Error SessionAlreadySubmitted, QuizSession.answer 2 "Answer" session)

[<Fact>]
let ``empty bank cannot start`` () =
    Assert.Equal(Error NoQuestions, QuizSession.start QuestionBank.empty)
