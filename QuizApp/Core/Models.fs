namespace QuizApp.Core

// =====================================================================
// Models.fs  -  Data contract of the Quiz Application (Member 1)
// Every other module (evaluation, scoring, GUI, session) depends ONLY
// on the types and helper functions defined in this file.
// =====================================================================

/// Unique identifier of a question. Must be a positive integer.
type QuestionId = int

/// How hard a question is (optional metadata, useful for filtering/statistics).
type Difficulty =
    | Easy
    | Medium
    | Hard

/// The two kinds of questions in the quiz. Used for filtering.
type QuestionType =
    | MultipleChoiceType
    | WrittenType

/// The part of a question that differs between the two kinds.
/// A Discriminated Union makes it impossible to build a written question
/// that has choices, or a multiple-choice question without a correct choice.
type QuestionBody =
    /// choices = all options shown to the user, correctChoice = the right option
    /// (the text of the correct choice; it must also appear inside `choices`).
    | MultipleChoice of choices: string list * correctChoice: string
    /// expectedAnswer = the text the written answer is compared against.
    | Written of expectedAnswer: string

/// One quiz question. Immutable: to "change" it, create a copy with { q with ... }.
type Question =
    { Id: QuestionId
      Text: string
      Body: QuestionBody
      Marks: int
      Category: string
      Difficulty: Difficulty }

/// The question bank: an immutable Map from question ID to question.
type QuestionStore = Map<QuestionId, Question>

/// Everything that can be wrong with a single question.
type ValidationError =
    | InvalidId of id: int
    | EmptyText
    | NonPositiveMarks of marks: int
    | TooFewChoices of count: int
    | EmptyChoice
    | DuplicateChoices
    | CorrectAnswerNotInChoices of answer: string
    | EmptyExpectedAnswer
    | DuplicateId of id: QuestionId

/// Everything that can go wrong when changing the question bank.
type BankError =
    | ValidationFailed of ValidationError list
    | QuestionNotFound of QuestionId

/// Helpers to CREATE questions (used by SampleQuestions, tests and the GUI "add question" form).
/// These do NOT validate; call QuestionValidation.validateQuestion or QuestionBank.addQuestion.
module QuestionBuilder =

    /// Builds a multiple-choice question.
    /// Example: multipleChoice 1 "2 + 2 = ?" ["3"; "4"] "4" 1 "Math" Easy
    let multipleChoice
        (qid: QuestionId) (text: string) (choices: string list) (correctChoice: string)
        (marks: int) (category: string) (difficulty: Difficulty) : Question =
        { Id = qid
          Text = text
          Body = MultipleChoice(choices, correctChoice)
          Marks = marks
          Category = category
          Difficulty = difficulty }

    /// Builds a written question.
    /// Example: written 11 "Name the LIFO structure." "Stack" 2 "Data Structures" Easy
    let written
        (qid: QuestionId) (text: string) (expectedAnswer: string)
        (marks: int) (category: string) (difficulty: Difficulty) : Question =
        { Id = qid
          Text = text
          Body = Written expectedAnswer
          Marks = marks
          Category = category
          Difficulty = difficulty }

/// READ-ONLY accessors: the official way for Members 2-6 to read a question
/// without caring how it is stored internally.
module QuestionAccess =

    /// Returns the question's ID.
    let getId (q: Question) : QuestionId = q.Id

    /// Returns the question text to display.
    let getText (q: Question) : string = q.Text

    /// Returns the marks (points) the question is worth.
    let getMarks (q: Question) : int = q.Marks

    /// Returns the category (e.g. "Algorithms").
    let getCategory (q: Question) : string = q.Category

    /// Returns the difficulty level.
    let getDifficulty (q: Question) : Difficulty = q.Difficulty

    /// Identifies the question type: MultipleChoiceType or WrittenType.
    let getQuestionType (q: Question) : QuestionType =
        match q.Body with
        | MultipleChoice _ -> MultipleChoiceType
        | Written _ -> WrittenType

    /// Returns the available choices (empty list for written questions).
    let getChoices (q: Question) : string list =
        match q.Body with
        | MultipleChoice (choices, _) -> choices
        | Written _ -> []

    /// Returns the correct answer text: the correct choice (multiple choice)
    /// or the expected answer (written). Members 2 and 3 compare against this.
    let getCorrectAnswer (q: Question) : string =
        match q.Body with
        | MultipleChoice (_, correct) -> correct
        | Written expected -> expected

    /// Zero-based position of the correct choice inside the choices list.
    /// None for written questions. Useful if the GUI uses radio-button indexes.
    let getCorrectChoiceIndex (q: Question) : int option =
        match q.Body with
        | MultipleChoice (choices, correct) -> List.tryFindIndex ((=) correct) choices
        | Written _ -> None
