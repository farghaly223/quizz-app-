module QuizApp.Core.QuestionValidation

// =====================================================================
// QuestionValidation.fs - checks that a Question is well-formed.
// Every function is PURE (no side effects) and returns data, not exceptions.
// =====================================================================

open System

let private isBlank (s: string) : bool = String.IsNullOrWhiteSpace s

/// Normalises a choice for duplicate detection ("Stack" and " stack " are the same).
let private normalise (s: string) : string =
    if isBlank s then "" else s.Trim().ToLowerInvariant()

/// The ID must be a positive integer.
let validateId (q: Question) : ValidationError list =
    if q.Id > 0 then [] else [ InvalidId q.Id ]

/// The question text must not be empty or whitespace.
let validateText (q: Question) : ValidationError list =
    if isBlank q.Text then [ EmptyText ] else []

/// Marks must be positive.
let validateMarks (q: Question) : ValidationError list =
    if q.Marks > 0 then [] else [ NonPositiveMarks q.Marks ]

/// Checks the type-specific part: choices / correct answer / expected answer.
let validateBody (q: Question) : ValidationError list =
    match q.Body with
    | MultipleChoice (choices, correct) ->
        [ if List.length choices < 2 then TooFewChoices (List.length choices)
          if choices |> List.exists isBlank then EmptyChoice
          if (choices |> List.map normalise |> List.distinct |> List.length) <> List.length choices then
              DuplicateChoices
          if not (List.contains correct choices) then CorrectAnswerNotInChoices correct ]
    | Written expected ->
        [ if isBlank expected then EmptyExpectedAnswer ]

/// Collects ALL structural errors of a question (does not look at any bank).
let getValidationErrors (q: Question) : ValidationError list =
    validateId q @ validateText q @ validateMarks q @ validateBody q

/// Validates ONE question on its own.
/// Ok q = valid, Error errors = the list of every problem found.
let validateQuestion (q: Question) : Result<Question, ValidationError list> =
    match getValidationErrors q with
    | [] -> Ok q
    | errors -> Error errors

/// Validates a question that is about to be ADDED to `bank`:
/// all normal checks plus "the ID must not already exist".
let validateNewQuestion (bank: QuestionStore) (q: Question) : Result<Question, ValidationError list> =
    let duplicate = if Map.containsKey q.Id bank then [ DuplicateId q.Id ] else []
    match getValidationErrors q @ duplicate with
    | [] -> Ok q
    | errors -> Error errors

/// Converts a validation error into a human-readable message (for the GUI or console).
let describeValidationError (error: ValidationError) : string =
    match error with
    | InvalidId n -> sprintf "Question ID must be a positive integer (got %d)." n
    | EmptyText -> "Question text must not be empty."
    | NonPositiveMarks m -> sprintf "Marks must be positive (got %d)." m
    | TooFewChoices n -> sprintf "A multiple-choice question needs at least 2 choices (got %d)." n
    | EmptyChoice -> "Choices must not be empty."
    | DuplicateChoices -> "Choices must be different from each other."
    | CorrectAnswerNotInChoices a -> sprintf "The correct answer \"%s\" is not one of the choices." a
    | EmptyExpectedAnswer -> "A written question needs a non-empty expected answer."
    | DuplicateId n -> sprintf "A question with ID %d already exists." n
