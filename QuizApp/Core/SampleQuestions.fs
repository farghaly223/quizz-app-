module QuizApp.Core.SampleQuestions

// =====================================================================
// SampleQuestions.fs - ready-made question bank (10 multiple choice + 5 written)
// IDs 1-10 = multiple choice, IDs 11-15 = written.
// =====================================================================

open QuizApp.Core.QuestionBuilder

/// The sample questions as a list.
let questions : Question list =
    [ // ---------- Multiple choice ----------
      multipleChoice 1 "Which data structure follows the LIFO (Last-In, First-Out) principle?"
          [ "Stack"; "Queue"; "Array"; "Linked List" ] "Stack" 1 "Data Structures" Easy
      multipleChoice 2 "What is the time complexity of binary search on a sorted array?"
          [ "O(1)"; "O(log n)"; "O(n)"; "O(n log n)" ] "O(log n)" 2 "Algorithms" Medium
      multipleChoice 3 "Which F# keyword creates an immutable value binding?"
          [ "let"; "mutable"; "var"; "const" ] "let" 1 "F# Programming" Easy
      multipleChoice 4 "What does CPU stand for?"
          [ "Central Processing Unit"; "Computer Personal Unit"; "Central Program Utility"; "Core Processing Utility" ]
          "Central Processing Unit" 1 "Computer Fundamentals" Easy
      multipleChoice 5 "Which of the following is NOT a pillar of object-oriented programming?"
          [ "Encapsulation"; "Inheritance"; "Polymorphism"; "Normalization" ] "Normalization" 2 "Programming Concepts" Medium
      multipleChoice 6 "Which SQL command is used to retrieve data from a table?"
          [ "SELECT"; "INSERT"; "UPDATE"; "DELETE" ] "SELECT" 1 "Databases" Easy
      multipleChoice 7 "Which port does HTTP use by default?"
          [ "21"; "80"; "443"; "25" ] "80" 2 "Networking" Medium
      multipleChoice 8 "Which of these sorting algorithms has a worst-case time complexity of O(n^2)?"
          [ "Merge Sort"; "Heap Sort"; "Bubble Sort"; "Counting Sort" ] "Bubble Sort" 2 "Algorithms" Medium
      multipleChoice 9 "Which F# collection is designed for immutable key-value lookup?"
          [ "Map"; "ResizeArray"; "Array"; "StringBuilder" ] "Map" 2 "F# Programming" Medium
      multipleChoice 10 "What is the binary number 1010 in decimal?"
          [ "8"; "10"; "12"; "14" ] "10" 1 "Computer Fundamentals" Easy

      // ---------- Written ----------
      written 11 "Which data structure follows the FIFO (First-In, First-Out) principle?"
          "Queue" 2 "Data Structures" Easy
      written 12 "What is the name of the technique where a function calls itself?"
          "Recursion" 2 "Programming Concepts" Easy
      written 13 "In F#, what is the name of the immutable data type written like { Name: string; Age: int }?"
          "Record" 3 "F# Programming" Medium
      written 14 "What is the name of the F# feature that uses 'match ... with' to handle different cases of a value?"
          "Pattern Matching" 3 "F# Programming" Medium
      written 15 "Which version control tool is used together with GitHub?"
          "Git" 2 "Software Engineering" Easy ]

/// The sample questions loaded into a ready-to-use bank.
/// If a sample were invalid the program fails immediately at startup (a programmer error).
let bank : QuestionStore =
    match QuestionBank.ofList questions with
    | Ok loaded -> loaded
    | Error error -> failwithf "Sample questions are invalid: %s" (QuestionBank.describeBankError error)
