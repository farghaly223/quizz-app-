module QuizApp.Core.QuestionBank

// =====================================================================
// QuestionBank.fs - all operations on the question bank.
// The bank is an IMMUTABLE Map<QuestionId, Question>. Operations never
// change a bank: they return a NEW bank (or an error).
// Convention: the bank is always the LAST parameter so calls can be piped:
//     bank |> getQuestionById 3
// =====================================================================

open System

/// An empty question bank.
let empty : QuestionStore = Map.empty

/// Returns how many questions the bank contains.
let getQuestionCount (bank: QuestionStore) : int = Map.count bank

/// True if a question with this ID is in the bank.
let questionExists (qid: QuestionId) (bank: QuestionStore) : bool = Map.containsKey qid bank

/// Finds a question by ID. Some question if found, None otherwise.
let getQuestionById (qid: QuestionId) (bank: QuestionStore) : Question option = Map.tryFind qid bank

/// Returns every question as a list, ordered by ID.
let getAllQuestions (bank: QuestionStore) : Question list =
    bank |> Map.toList |> List.map snd

/// Returns the questions of one type (MultipleChoiceType or WrittenType), ordered by ID.
let getQuestionsByType (questionType: QuestionType) (bank: QuestionStore) : Question list =
    bank
    |> getAllQuestions
    |> List.filter (fun q -> QuestionAccess.getQuestionType q = questionType)

/// Returns the questions of one category (case-insensitive), ordered by ID.
let getQuestionsByCategory (category: string) (bank: QuestionStore) : Question list =
    bank
    |> getAllQuestions
    |> List.filter (fun q -> String.Equals(q.Category, category, StringComparison.OrdinalIgnoreCase))

/// Returns the distinct categories used in the bank, sorted alphabetically.
let getCategories (bank: QuestionStore) : string list =
    bank |> getAllQuestions |> List.map (fun q -> q.Category) |> List.distinct |> List.sort

/// Adds a NEW question. Fails if the question is invalid or its ID already exists.
let addQuestion (q: Question) (bank: QuestionStore) : Result<QuestionStore, BankError> =
    match QuestionValidation.validateNewQuestion bank q with
    | Ok valid -> Ok (Map.add valid.Id valid bank)
    | Error errors -> Error (ValidationFailed errors)

/// Replaces an EXISTING question (matched by its ID).
/// Fails with QuestionNotFound if the ID is unknown, or ValidationFailed if the new version is invalid.
let updateQuestion (q: Question) (bank: QuestionStore) : Result<QuestionStore, BankError> =
    if not (questionExists q.Id bank) then
        Error (QuestionNotFound q.Id)
    else
        match QuestionValidation.validateQuestion q with
        | Ok valid -> Ok (Map.add valid.Id valid bank)
        | Error errors -> Error (ValidationFailed errors)

/// Removes the question with this ID. Fails with QuestionNotFound if it does not exist.
let removeQuestion (qid: QuestionId) (bank: QuestionStore) : Result<QuestionStore, BankError> =
    if questionExists qid bank then Ok (Map.remove qid bank) else Error (QuestionNotFound qid)

/// Builds a bank from a list of questions. Stops at the first invalid/duplicate question.
let ofList (questions: Question list) : Result<QuestionStore, BankError> =
    questions
    |> List.fold (fun acc q -> acc |> Result.bind (addQuestion q)) (Ok empty)

/// Converts a bank error into a human-readable message.
let describeBankError (error: BankError) : string =
    match error with
    | QuestionNotFound n -> sprintf "No question with ID %d exists in the bank." n
    | ValidationFailed errors ->
        errors
        |> List.map QuestionValidation.describeValidationError
        |> String.concat " "
