# Popup audit

Static source review at the popup pass. Cells are source line numbers, including reuse and calls through factories. A route may share a window with several commands. These are inspection locations, not Windows observations.

| Source | Window or subclass | Form or factory | Modal route | Menu or popup | Native | Browser request |
| --- | --- | --- | --- | --- | --- | --- |
| MainWindow.CheckpointReview.cs | 31 | ShowReport | 17, 78 | – | – | – |
| ApplicationCatalogWindow.cs | 9 | – | – | – | – | – |
| Apps.xaml.cs | – | – | 356, 425, 473, 954, 1062 | – | – | – |
| Browser.AdBlocking.cs | 180 | – | 248 | – | 214 | – |
| Browser.AdExtensions.cs | 20 | 117 | 119 | – | 74, 85, 105 | – |
| Browser.Appearance.cs | 97 | 219 | 222 | – | – | – |
| Browser.Citations.cs | 21 | 84 | 90 | – | – | – |
| Browser.Quotation.cs | – | 100 | 135 | – | – | – |
| Browser.Reading.cs | 60, 227 | – | 207, 263, 271, 286, 315 | – | – | – |
| Browser.SettingsMenu.cs | – | – | 60, 71 | – | – | – |
| Browser.xaml.cs | – | – | 476 | 74, 76, 348 | – | 194 |
| ExecutablePickerWindow.cs | 10 | – | 246, 572, 590, 606 | 478 | 570, 603 | – |
| FocusDialog.cs | 21 | – | 66 | – | – | – |
| FocusExitChallenge.cs | – | 44 | – | – | – | – |
| FocusExitPuzzle.cs | – | 191 | – | – | – | – |
| FocusExitReview.cs | – | 158 | – | – | – | – |
| FocusHistoryWindow.cs | 8 | – | – | 447, 448, 486, 734, 858 | – | – |
| FocusProgressWindow.cs | 21, 43 | 131 | 135 | – | 579 | – |
| InscryptionSliderView.cs | – | 145 | – | – | 247, 275, 404, 445 | – |
| InteractiveTaskWindow.cs | 9, 360 | 415 | 348, 354, 417, 603, 654 | – | 131, 274, 422 | – |
| MainWindow.CommandCenter.cs | 170 | – | 298 | – | – | – |
| MainWindow.ConceptBoard.cs | 11 | – | 58, 599, 694, 939 | – | – | – |
| MainWindow.Communication.cs | – | 239 | 293 | – | – | – |
| MainWindow.DocumentComparison.cs | – | 23 | 146 | – | – | – |
| MainWindow.DateRange.cs | – | 14 | 197 | – | – | – |
| MainWindow.FocusPlanning.cs | – | 29, 218, 248 | 192, 239, 257 | – | – | – |
| MainWindow.Guidance.cs | – | 26, 105, 175 | 93, 141, 224 | – | – | – |
| MainWindow.OptionalGuidance.cs | – | 133 | 187 | – | – | – |
| MainWindow.WorkspaceSnapshots.cs | – | 22 | 112, 128, 139 | – | – | – |
| MainWindow.Keybindings.cs | 15 | 137 | 141 | – | – | – |
| MainWindow.LocalClock.cs | 80 | 211 | 70, 205, 217 | 11, 13 | – | – |
| MainWindow.NotebookDictionary.cs | – | 81 | 216, 234, 248, 290, 291, 331 | – | 300, 319 | – |
| MainWindow.NotebookStructure.cs | – | 248 | 329 | – | – | – |
| MainWindow.NotebookMerge.cs | – | 16 | 133 | – | – | – |
| MainWindow.NotebookExtract.cs | – | 19 | 129 | – | – | – |
| MainWindow.NotebookSectionExport.cs | – | 20 | 97 | – | 115 | – |
| MainWindow.NotebookSectionCopy.cs | – | 19 | 101 | – | – | – |
| MainWindow.NotebookSectionAppend.cs | – | 19 | 142 | – | – | – |
| MainWindow.NotebookSectionInsert.cs | – | 19 | 142 | – | – | – |
| MainWindow.NotebookSectionMove.cs | – | 20 | 170 | – | – | – |
| MainWindow.NotebookSectionSwap.cs | – | 20 | 195 | – | – | – |
| MainWindow.NotebookSectionReorder.cs | – | 19 | 176 | – | – | – |
| MainWindow.NotebookSectionLevel.cs | – | 19 | 158 | – | – | – |
| MainWindow.NotebookSectionRename.cs | – | 19 | 158 | – | – | – |
| MainWindow.NotebookSectionDuplicate.cs | – | 19 | 122 | – | – | – |
| MainWindow.NotebookSectionShift.cs | – | 19 | 155 | – | – | – |
| MainWindow.NotebookSectionDelete.cs | – | 19 | 122 | – | – | – |
| MainWindow.NotebookEditing.cs | – | 826 | 837 | 58, 77, 146, 147, 148, 149, 150, 151, 154, 787 | – | – |
| MainWindow.NotebookReferences.cs | – | 106, 307, 423, 689, 817, 896 | 180, 384, 652, 781, 869, 939 | – | – | – |
| MainWindow.NotebookWritingAids.cs | – | 33, 207, 404 | 162, 346, 599 | – | – | – |
| MainWindow.NotebookTemplates.cs | 27, 132 | 106, 178 | 84, 111, 182 | – | – | – |
| MainWindow.NotebookWorkspace.cs | 192, 217, 299, 484, 545 | 201, 241 | 203, 243, 262, 336, 344, 361, 536, 633 | 25, 27, 131, 667 | 285 | – |
| MainWindow.NotebookWritingTargets.cs | 122 | 198 | 202 | – | – | – |
| MainWindow.PlanningReview.cs | – | 27, 245, 314 | 22, 225, 242, 271, 282, 400 | – | – | – |
| MainWindow.ProgressDetails.cs | – | 34 | 49, 1029 | – | – | – |
| MainWindow.PuzzleStudio.cs | – | – | 49 | – | – | – |
| PuzzleStudioWindow.cs | 10 | 24, 972, 1014 | 19, 1037 | – | – | – |
| MainWindow.Notifications.cs | – | – | 74, 78, 148, 253 | 62, 63, 66, 235 | – | – |
| MainWindow.ReadingLinks.cs | 42 | 94 | 40, 96 | – | – | – |
| MainWindow.ReadingQueue.cs | – | 25 | 22, 207 | – | – | – |
| MainWindow.ReadingSources.cs | – | 208, 442, 487, 758 | 427, 477, 710, 991 | – | – | – |
| MainWindow.ReminderSpeech.cs | – | 72 | 107 | – | – | – |
| MainWindow.Research.cs | – | 36, 158, 243 | 32, 145, 228, 232, 270 | – | 261 | – |
| MainWindow.ResearchInbox.cs | 9 | – | 37, 387, 642, 667 | – | – | – |
| MainWindow.RetainedNoteSearch.cs | 11 | – | 38, 301, 479 | – | – | – |
| MainWindow.ResearchSynthesis.cs | – | 144, 274, 341, 639, 721, 895, 930 | 141, 246, 269, 324, 337, 537, 618, 627, 696, 715, 872, 881, 921, 945 | – | – | – |
| MainWindow.SessionPlanning.cs | 19 | 63 | 65 | – | – | – |
| MainWindow.SourceReview.cs | – | 21, 148 | 137, 165, 189 | – | 52 | – |
| MainWindow.StudyCards.cs | – | 30, 137, 595, 708 | 110, 128, 558, 577, 590, 696, 887 | – | 446, 492 | – |
| MainWindow.StudyTools.cs | – | 33, 345, 542, 803, 947, 1135, 1339, 1393 | 25, 324, 520, 537, 779, 885, 906, 919, 924, 942, 1116, 1330, 1385, 1504 | – | – | – |
| CabinetWorkshopWindow.cs | 11 | 229 | – | – | 398, 420 | – |
| MainWindow.StudyPlan.cs | 32, 67 | 96, 164 | 30, 97, 113, 166 | – | – | – |
| MainWindow.SystemStatus.cs | 98, 212 | 155 | 65, 160, 349 | 79, 81 | – | – |
| MainWindow.TaskOverview.cs | 42 | – | 301, 315 | 279, 281, 282 | – | – |
| MainWindow.WorkspaceFinders.cs | 24, 268 | – | 225, 237, 355 | – | – | – |
| MainWindow.WrapUp.cs | – | 21, 230, 397 | 195, 386, 456 | – | – | – |
| MainWindow.WriterTools.cs | 166, 168, 346 | 214, 378, 404, 449, 566 | 244, 306, 360, 391, 426, 471, 708, 794, 868, 880, 914, 923 | 512 | 279, 297, 706, 833 | – |
| MainWindow.xaml | 1, 8 | – | – | – | – | – |
| LocalDataSafetyWindow.cs | 11 | – | 376 | – | 466, 489, 543 | – |
| MainWindow.LocalDataSafety.cs | – | – | 22, 44 | – | – | – |
| MainWindow.xaml.cs | 17, 1152, 2065, 2483, 2737, 3212, 3520, 3820, 4095, 4217 | 1170, 2522, 2747, 3228, 3577, 3845 | 1172, 1196, 1399, 2118, 2138, 2252, 2525, 2541, 2749, 2896, 2926, 3147, 3229, 3237, 3581, 3839, 3846, 3876, 3923, 4163, 4230 | 1356, 2863, 2867, 3092 | 2554 | 3658 |
| RunningWindowPicker.cs | 9 | – | – | – | – | – |
| TaskConfigurationWindow.cs | 11 | – | 127 | – | – | – |
| TaskLibraryWindow.cs | 10 | 782, 854, 921, 986 | 843, 910, 975, 1040 | 513, 539, 594, 634, 658, 676, 1033 | – | – |
| MainWindow.TaskLibrary.cs | – | ShowReport | 48 | 29, 41 | – | – |
| ReadingDeskWindow.cs | 11 | 631, 697, 763 | 322, 383, 689, 755, 802 | – | 463, 484 | – |
| MainWindow.ReadingDesk.cs | – | – | 34 | – | – | – |
| WorkspaceDiagnosticsWindow.cs | 9 | – | 42 | – | 185 | – |
| WorkspaceCommandToolbarWindow.cs | 8 | – | – | – | – | – |
| MainWindow.WorkspaceChrome.cs | – | – | 70, 95, 121 | – | – | – |
| MainWindow.WritingExport.cs | 12 | 47, 202, 297, 509 | 264, 384, 398, 461, 505, 841, 879, 1017 | 444 | 962 | – |
| WorkspaceDialog.cs | 210, 730 | – | 593 | – | – | – |
| WorkspaceGroupPicker.cs | 8 | – | – | – | – | – |
| WorkspaceMarkdownEditor.cs | – | – | – | 43, 44, 241, 244, 259, 261 | – | – |
| WorkspacePalettePicker.cs | 668 | 776 | 779 | 793, 795 | – | – |
| WorkspacePicker.cs | – | – | – | 169, 171, 173, 174 | – | – |
| WorkspacePreferencesWindow.cs | 22 | – | 1295 | – | 816, 841 | – |
| WorkspaceTabManager.cs | 8 | – | 604, 639 | 794 | – | – |
| WorkspaceTextEditors.cs | – | – | – | 65, 106, 146, 152, 189 | – | – |

## Findings and required checks

- Character selection had a fixed 560 × 460 start and two unconstrained bands. The grid now takes the remaining height after bounded bands. Exercise the global copy route and each editor callback separately, including cancelled insertion and changes of task or page.
- Settings, task configuration, progress, history, search, tab management, executable and running-window pickers use shared ownership and work-area limits. Direct dock bands now have an overflow fallback. Check long validation errors, wrapped commands and empty lists. Independently verify custom grids and nested tabs. The budget does not resize arbitrary descendants.
- WriterDialog and short forms keep natural-height measurement and a scrollable draft. WriterActions inserts the footer ahead of the body. Verify expanding sections, validation, Save, Cancel and screen-reader traversal with the draft intact. Reports need particular attention because heading, search and footer all consume height.
- Check custom content in normal exit, end session and emergency separately. The initial shared bounds apply, while the staged controls still own their internal layout. Exercise cancellation at each stage and direct independent recovery. Typed declaration remains last.
- Context menus, native file dialogs, OS message boxes and WebView2 requests do not acquire a WPF window wrapper. Check theme, placement, arrow navigation and Escape on app menus, native ownership on file selection and retained in-app browser routing. No forced restyling of foreign UI.
- Check narrow and wide work areas, 75/100/125% workspace zoom, 100/150/200% system scaling, secondary monitor opening and display changes. Bounds are sampled on open. Resizable manually sized dialogs now remember validated logical size and usable position in `dialog-geometry-v1.json`, scale by current workspace zoom and clamp to the current owner work area with edge clearance on reopen; off-screen or disconnected-display positions fall back inside bounds, and reset returns centered defaults. Live monitor changes, mixed-DPI multi-monitor layouts and very small desktops still require Windows review. A band can scroll internally when even wrapped controls exceed the space available. No promise of simultaneous visibility on an arbitrarily small screen.
