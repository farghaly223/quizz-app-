# Quiz Application (F# + Windows Forms)

PL-3 project, idea 7. The student answers 10 multiple-choice and 5 written questions,
submits, and sees the score, the statistics and a review of every answer.

![Results screen](docs/screenshots/4-results.png)

## Run it

Needs Windows and the [.NET SDK](https://dotnet.microsoft.com/download) 8 or newer.

```powershell
cd QuizApp
dotnet build QuizApp.sln
dotnet test QuizApp.sln
dotnet run --project GUI
```

## How the modules connect

```
SampleQuestions -> QuestionBank -> QuizSession -> evaluators -> ScoreCalculator -> results screen
   (Member 1)       (Member 1)      (Member 6)   (Members 2, 3)    (Member 4)        (Member 5)
```

`GUI/Wiring.fs` is the only file that joins the GUI to the logic.

| Member | Part | Main file | Tests |
|---|---|---|---|
| 1 | Data models and question bank | `Core/Models.fs`, `Core/QuestionBank.fs` | `ValidationTests.fs`, `QuestionBankTests.fs` |
| 2 | Multiple-choice evaluation | `Core/Evaluation/MultipleChoiceEvaluator.fs` | `MultipleChoiceEvaluatorTests.fs` |
| 3 | Written answer evaluation | `Core/Evaluation/WrittenEvaluator.fs` | `WrittenEvaluatorTests.fs` |
| 4 | Score and statistics | `Scoring/ScoreCalculator.fs` | `ScoreTests.fs` |
| 5 | Windows Forms GUI | `GUI/MainForm.fs`, `GUI/AddQuestionForm.fs` | run the application |
| 6 | Quiz session | `Session/QuizSession.fs` | `QuizSessionTests.fs` |
| All | Integration | `GUI/Wiring.fs` | `IntegrationTests.fs` |

## Written answer rules (Member 3)

- Blank answer: unanswered, 0 marks.
- Same answer as the expected one: full marks. Letter case, extra spaces, a hyphen between
  letters, quotes, a full stop at the end and a leading "a / an / the" are ignored.
- Anything else: wrong, 0 marks. There are no partial marks, and spelling must be right.
- Symbols that change the meaning are kept: `C#` is not `C`, `-5` is not `5`.

## Good to know

- F# compiles files in the order listed in the `.fsproj`. A new file must be added there,
  below the files it uses.
- Questions added with **Add question** last until the application closes. They are not saved to a file.
