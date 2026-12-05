# Member 1 - Core Data Models & Question Bank

Foundation of the PL3 Quiz Application (Idea 7). No GUI, no scoring, no answer evaluation here:
this module only **defines and stores questions**. Everyone else builds on it.

## Files (compile order matters!)
| # | File | Purpose |
|---|------|---------|
| 1 | `Models.fs` | Types: `Question`, `QuestionBody`, `QuestionType`, `Difficulty`, errors + `QuestionBuilder` / `QuestionAccess` helpers |
| 2 | `QuestionValidation.fs` | Pure validation functions returning `Result` |
| 3 | `QuestionBank.fs` | Immutable `Map`-based bank: add / update / remove / search / filter |
| 4 | `SampleQuestions.fs` | 10 multiple-choice + 5 written sample questions |

## Data contract for Members 2-6
```fsharp
open QuizApp.Core

// Get the bank (sample data for now)
let bank : QuestionStore = SampleQuestions.bank

// Retrieve
let q : Question option           = bank |> QuestionBank.getQuestionById 3
let all : Question list           = bank |> QuestionBank.getAllQuestions          // ordered by ID
let mcs : Question list           = bank |> QuestionBank.getQuestionsByType MultipleChoiceType
let count : int                   = bank |> QuestionBank.getQuestionCount

// Read one question (use QuestionAccess, not the record layout)
QuestionAccess.getQuestionType q   // MultipleChoiceType | WrittenType
QuestionAccess.getText q           // string
QuestionAccess.getChoices q        // string list  ([] for written)
QuestionAccess.getCorrectAnswer q  // string
QuestionAccess.getMarks q          // int
```

| Who | Needs | Use |
|-----|-------|-----|
| Member 2 (MC evaluation) | selected choice vs correct choice | `getCorrectAnswer q`, `getChoices q` |
| Member 3 (written evaluation) | user text vs expected text | `getCorrectAnswer q` |
| Member 4 (score/statistics) | points per question | `getMarks q`, `getCategory q`, `getDifficulty q` |
| Member 5 (GUI) | text + choices + type to build the form; messages to show errors | `getText`, `getChoices`, `getQuestionType`, `describeBankError` |
| Member 6 (session) | the list of questions to ask | `getAllQuestions`, `getQuestionById`, `getQuestionsByType` |

Rules: the bank is **immutable** - `addQuestion` / `updateQuestion` / `removeQuestion` return
`Result<QuestionStore, BankError>` (a new bank, or an error). Keep the new bank you get back.

## Build & test
```bash
dotnet build Core/QuizApp.Core.fsproj
dotnet test  Tests/QuizApp.Tests.fsproj
```
