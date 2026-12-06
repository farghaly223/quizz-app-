module QuizApp.GUI.Theme

// =====================================================================
// Theme.fs - colours and button styles shared by every screen.
// Change a colour here and the whole application changes.
// =====================================================================

open System.Drawing
open System.Windows.Forms

let background = Color.FromArgb(244, 246, 251)
let accent = Color.FromArgb(79, 70, 229)
let accentDark = Color.FromArgb(67, 56, 202)
let textDark = Color.FromArgb(31, 41, 55)
let textMuted = Color.FromArgb(107, 114, 128)
let success = Color.FromArgb(22, 163, 74)
let danger = Color.FromArgb(220, 38, 38) 
let border = Color.FromArgb(229, 231, 235)
let rowAlt = Color.FromArgb(249, 250, 251)
let selection = Color.FromArgb(224, 231, 255)
let successSoft = Color.FromArgb(240, 253, 244)
let dangerSoft = Color.FromArgb(254, 242, 242)
let neutralSoft = Color.FromArgb(243, 244, 246)

/// Filled indigo button (main action: Start, Submit, Restart, Add question).
let stylePrimary (b: Button) : unit =
    b.FlatStyle <- FlatStyle.Flat
    b.FlatAppearance.BorderSize <- 0
    b.FlatAppearance.MouseOverBackColor <- accentDark
    b.BackColor <- accent
    b.ForeColor <- Color.White
    b.Cursor <- Cursors.Hand

/// White button with a thin indigo border (secondary actions: Previous, Next, Exit, Cancel).
let styleSecondary (b: Button) : unit =
    b.FlatStyle <- FlatStyle.Flat
    b.FlatAppearance.BorderSize <- 1
    b.FlatAppearance.BorderColor <- accent
    b.FlatAppearance.MouseOverBackColor <- Color.FromArgb(238, 242, 255)
    b.BackColor <- Color.White
    b.ForeColor <- accent
    b.Cursor <- Cursors.Hand