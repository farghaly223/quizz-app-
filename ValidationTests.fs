module QuizApp.Tests.ValidationTests

open Xunit
open QuizApp.Core
open QuizApp.Core.QuestionBuilder
open QuizApp.Core.QuestionValidation

let private shouldEqual (expected: 'a) (actual: 'a) = Assert.Equal<'a>(expected, actual)

let private errorsOf (q: Question) : ValidationError list =
    match validateQuestion q with
    | Ok _ -> []
    | Error errors -> errors

let private validMc = multipleChoice 1 "Which is LIFO?" [ "Stack"; "Queue" ] "Stack" 1 "Data Structures" Easy
let private validWritten = written 2 "Name the FIFO structure." "Queue" 2 "Data Structures" Easy

[<Fact>]
let ``Valid multiple-choice question passes`` () =
    // Expected: Ok with the same question
    shouldEqual (Ok validMc) (validateQuestion validMc)

[<Fact>]
let ``Valid written question passes`` () =
    shouldEqual (Ok validWritten) (validateQuestion validWritten)

[<Fact>]
let ``Zero ID is rejected`` () =
    shouldEqual [ InvalidId 0 ] (errorsOf { validMc with Id = 0 })

[<Fact>]
let ``Negative ID is rejected`` () =
    shouldEqual [ InvalidId (-5) ] (errorsOf { validMc with Id = -5 })

[<Fact>]
let ``Empty or whitespace text is rejected`` () =
    shouldEqual [ EmptyText ] (errorsOf { validMc with Text = "" })
    shouldEqual [ EmptyText ] (errorsOf { validMc with Text = "   " })

[<Fact>]
let ``Zero or negative marks are rejected`` () =
    shouldEqual [ NonPositiveMarks 0 ] (errorsOf { validMc with Marks = 0 })
    shouldEqual [ NonPositiveMarks (-2) ] (errorsOf { validMc with Marks = -2 })

[<Fact>]
let ``Multiple-choice with one choice is rejected`` () =
    let q = multipleChoice 1 "Q?" [ "A" ] "A" 1 "Cat" Easy
    shouldEqual [ TooFewChoices 1 ] (errorsOf q)

[<Fact>]
let ``Correct answer missing from choices is rejected`` () =
    let q = multipleChoice 1 "Q?" [ "A"; "B" ] "C" 1 "Cat" Easy
    shouldEqual [ CorrectAnswerNotInChoices "C" ] (errorsOf q)

[<Fact>]
let ``Duplicate choices are rejected (case-insensitive)`` () =
    let q = multipleChoice 1 "Q?" [ "A"; "a"; "B" ] "A" 1 "Cat" Easy
    shouldEqual [ DuplicateChoices ] (errorsOf q)

[<Fact>]
let ``Blank choice is rejected`` () =
    let q = multipleChoice 1 "Q?" [ "A"; " "; "B" ] "A" 1 "Cat" Easy
    shouldEqual [ EmptyChoice ] (errorsOf q)

[<Fact>]
let ``Written question with empty expected answer is rejected`` () =
    shouldEqual [ EmptyExpectedAnswer ] (errorsOf (written 2 "Q?" "  " 1 "Cat" Easy))

[<Fact>]
let ``All errors of an invalid question are reported together`` () =
    let q = written 0 "" "" 0 "Cat" Easy
    shouldEqual [ InvalidId 0; EmptyText; NonPositiveMarks 0; EmptyExpectedAnswer ] (errorsOf q)

[<Fact>]
let ``validateNewQuestion rejects a duplicate ID`` () =
    let bank : QuestionStore = Map.ofList [ validMc.Id, validMc ]
    shouldEqual (Error [ DuplicateId 1 ]) (validateNewQuestion bank validMc)

[<Fact>]
let ``validateNewQuestion accepts a fresh ID`` () =
    let bank : QuestionStore = Map.ofList [ validMc.Id, validMc ]
    shouldEqual (Ok validWritten) (validateNewQuestion bank validWritten)

[<Fact>]
let ``Error messages are readable`` () =
    let message = describeValidationError (DuplicateId 7)
    shouldEqual "A question with ID 7 already exists." message
