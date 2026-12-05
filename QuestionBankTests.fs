module QuizApp.Tests.QuestionBankTests

open Xunit
open QuizApp.Core
open QuizApp.Core.QuestionBuilder

let private shouldEqual (expected: 'a) (actual: 'a) = Assert.Equal<'a>(expected, actual)

/// Unwraps an Ok result; fails the test if it is an Error.
let private unwrap (result: Result<'a, BankError>) : 'a =
    match result with
    | Ok value -> value
    | Error error -> failwithf "Unexpected error: %A" error

let private q1 = multipleChoice 1 "Which is LIFO?" [ "Stack"; "Queue" ] "Stack" 1 "Data Structures" Easy
let private q2 = written 2 "Name the FIFO structure." "Queue" 2 "Data Structures" Easy
let private q3 = multipleChoice 3 "What is 2 + 2?" [ "3"; "4" ] "4" 1 "Math" Easy

/// A bank holding q1 and q2.
let private smallBank : QuestionStore =
    QuestionBank.empty
    |> QuestionBank.addQuestion q1
    |> Result.bind (QuestionBank.addQuestion q2)
    |> unwrap

// ---------------- Add ----------------

[<Fact>]
let ``Adding a question increases the count and stores it`` () =
    let bank = QuestionBank.empty |> QuestionBank.addQuestion q1 |> unwrap
    shouldEqual 1 (QuestionBank.getQuestionCount bank)           // expected: 1
    shouldEqual true (QuestionBank.questionExists 1 bank)        // expected: true

[<Fact>]
let ``Adding does not modify the original bank (immutability)`` () =
    let _ = smallBank |> QuestionBank.addQuestion q3 |> unwrap
    shouldEqual 2 (QuestionBank.getQuestionCount smallBank)      // expected: still 2

[<Fact>]
let ``Adding a duplicate ID is rejected`` () =
    let result = smallBank |> QuestionBank.addQuestion { q3 with Id = 1 }
    shouldEqual (Error (ValidationFailed [ DuplicateId 1 ])) result

[<Fact>]
let ``Adding an invalid question is rejected`` () =
    let result = smallBank |> QuestionBank.addQuestion { q3 with Text = "" }
    shouldEqual (Error (ValidationFailed [ EmptyText ])) result

// ---------------- Search ----------------

[<Fact>]
let ``Searching an existing ID returns Some question`` () =
    shouldEqual (Some q1) (QuestionBank.getQuestionById 1 smallBank)

[<Fact>]
let ``Searching a nonexistent ID returns None`` () =
    shouldEqual None (QuestionBank.getQuestionById 99 smallBank)

// ---------------- Remove ----------------

[<Fact>]
let ``Removing an existing question works`` () =
    let bank = smallBank |> QuestionBank.removeQuestion 1 |> unwrap
    shouldEqual 1 (QuestionBank.getQuestionCount bank)
    shouldEqual false (QuestionBank.questionExists 1 bank)

[<Fact>]
let ``Removing a nonexistent question returns QuestionNotFound`` () =
    shouldEqual (Error (QuestionNotFound 99)) (QuestionBank.removeQuestion 99 smallBank)

// ---------------- Update ----------------

[<Fact>]
let ``Updating an existing question replaces it`` () =
    let changed = { q1 with Text = "New text?"; Marks = 5 }
    let bank = smallBank |> QuestionBank.updateQuestion changed |> unwrap
    shouldEqual (Some changed) (QuestionBank.getQuestionById 1 bank)
    shouldEqual 2 (QuestionBank.getQuestionCount bank)           // count unchanged

[<Fact>]
let ``Updating a nonexistent question returns QuestionNotFound`` () =
    shouldEqual (Error (QuestionNotFound 3)) (QuestionBank.updateQuestion q3 smallBank)

[<Fact>]
let ``Updating with an invalid version is rejected and keeps the old one`` () =
    let result = smallBank |> QuestionBank.updateQuestion { q1 with Marks = 0 }
    shouldEqual (Error (ValidationFailed [ NonPositiveMarks 0 ])) result
    shouldEqual (Some q1) (QuestionBank.getQuestionById 1 smallBank)

// ---------------- Retrieve / filter ----------------

[<Fact>]
let ``getAllQuestions returns every question ordered by ID`` () =
    shouldEqual [ q1; q2 ] (QuestionBank.getAllQuestions smallBank)

[<Fact>]
let ``Filtering by type returns only that type`` () =
    shouldEqual [ q1 ] (QuestionBank.getQuestionsByType MultipleChoiceType smallBank)
    shouldEqual [ q2 ] (QuestionBank.getQuestionsByType WrittenType smallBank)

[<Fact>]
let ``Filtering by category is case-insensitive`` () =
    let bank = smallBank |> QuestionBank.addQuestion q3 |> unwrap
    shouldEqual [ q3 ] (QuestionBank.getQuestionsByCategory "math" bank)
    shouldEqual [ q1; q2 ] (QuestionBank.getQuestionsByCategory "DATA STRUCTURES" bank)

[<Fact>]
let ``Empty bank has count 0`` () =
    shouldEqual 0 (QuestionBank.getQuestionCount QuestionBank.empty)

// ---------------- Sample questions ----------------

[<Fact>]
let ``Sample bank has 15 questions`` () =
    shouldEqual 15 (QuestionBank.getQuestionCount SampleQuestions.bank)

[<Fact>]
let ``Sample bank has 10 multiple-choice and 5 written questions`` () =
    shouldEqual 10 (SampleQuestions.bank |> QuestionBank.getQuestionsByType MultipleChoiceType |> List.length)
    shouldEqual 5 (SampleQuestions.bank |> QuestionBank.getQuestionsByType WrittenType |> List.length)

[<Fact>]
let ``All sample questions are valid`` () =
    for q in SampleQuestions.questions do
        shouldEqual (Ok q) (QuestionValidation.validateQuestion q)

[<Fact>]
let ``Sample question IDs are unique`` () =
    let ids = SampleQuestions.questions |> List.map (fun q -> q.Id)
    shouldEqual (List.length ids) (ids |> List.distinct |> List.length)

// ---------------- Data contract (QuestionAccess) ----------------

[<Fact>]
let ``QuestionAccess exposes type, choices, answer and marks`` () =
    shouldEqual MultipleChoiceType (QuestionAccess.getQuestionType q1)
    shouldEqual [ "Stack"; "Queue" ] (QuestionAccess.getChoices q1)
    shouldEqual "Stack" (QuestionAccess.getCorrectAnswer q1)
    shouldEqual (Some 0) (QuestionAccess.getCorrectChoiceIndex q1)
    shouldEqual 1 (QuestionAccess.getMarks q1)
    shouldEqual WrittenType (QuestionAccess.getQuestionType q2)
    shouldEqual ([]: string list) (QuestionAccess.getChoices q2)
    shouldEqual "Queue" (QuestionAccess.getCorrectAnswer q2)
    shouldEqual None (QuestionAccess.getCorrectChoiceIndex q2)
