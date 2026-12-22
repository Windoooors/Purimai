# AGENTS.md

Guidelines for AI coding agents working on **Purimai**.

## Project Overview

- **Purimai** is a maimai simulator recreating maimai FiNALE with 3simai (`MajSimai`) chart support.
- **Engines & Targets**:
  - **Unity `6000.5.7f1`** — Android and iOS
  - **Tuanjie `1.11.2`** — OpenHarmony (guard platform-divergent code with `#if UNITY_OPENHARMONY` / `#if !UNITY_OPENHARMONY`)
- **Language Version**: **C# 9.0** (`<LangVersion>9.0</LangVersion>`). Do **not** use C# 10+ syntax (such as file-scoped namespaces, `global using`, `required` members, or C# 12 collection expressions `[]`).
- **Key Directories**:
  - `Assets/Scripts/` — Core C# source organized by namespace (`Game`, `UI`, `IO`, `Logging`, `Platform`, `EditorScript`)
  - `Docs/` — Documentation site source
  - `Packages/` & `ProjectSettings/` — Unity package manifest and project configuration

---

## Coding Style & Optimization

### 1. Eliminate Warnings Proactively
- Strive for **zero warnings** across the C# compiler, IDE/Roslyn inspections, and Unity analyzers.
- Clean up unused `using` directives, unused variables/fields, redundant casts, unreachable branches, and deprecated Unity 6 APIs whenever touching a file.
- Fix the underlying cause rather than suppressing warnings with `#pragma warning disable` unless strictly required by external interop or serialization.

### 2. Modern C# 9 Idioms & Readability Optimizations
Prefer concise, expressive C# 9 constructs whenever they improve clarity and maintainability:
- **`var`**: Prefer `var` for local variables whenever the type is clear from the right-hand side or context (including `for (var i = 0; ...)` and `using var`).
- **LINQ**: Prefer LINQ (`Where`, `Select`, `FirstOrDefault`, `Any`, `All`, `ToDictionary`, etc.) over verbose manual loops and temporary lists in initialization, UI, settings, and IO paths.
  - *Hot-path caveat*: Avoid per-frame LINQ or closure allocations inside gameplay judgment, `Update`/`LateUpdate`, and real-time audio callbacks.
- **Pattern Matching**: Use `is` / `is not`, type and property patterns, relational patterns, and `switch` expressions to flatten nested conditionals and type casts.
- **Resource & Object Syntax**: Use `using var` declarations, target-typed `new()`, expression-bodied members for single-expression methods/properties, and null-coalescing operators (`??`, `??=`).
  - *Unity lifetime caveat*: Do **not** use `?.` or `??` on `UnityEngine.Object` subclasses where a destroyed-object check (`obj == null` / `obj != null`) is intended.
- **Control Flow**: Prefer guard clauses and early returns over deep nesting. Refactor opportunistically when modifying surrounding code to remove duplication and dead code.

### 3. Self-Explanatory Code & Minimal English Comments
- **Self-Explanatory First**: Code must document itself through precise identifier names, domain terminology, and small, single-purpose methods. If a block needs a comment to explain *what* it does, extract a well-named method or local variable instead.
- **English Comments Only**: All code comments must be written in **English**.
- **Minimal Comments**: Keep comments sparse. Only comment on **why** — non-obvious invariants, simai format quirks, Unity/UI Toolkit caveats, or native BASS/platform workarounds. Never write redundant comments that restate the code, avoid boilerplate XML docblocks on self-explanatory members, and delete commented-out code.

### 4. Naming & Formatting Conventions
Match the existing codebase layout:
- **Indentation & Braces**: 4 spaces (no tabs), Allman style (`{` on a new line), block-scoped `namespace` matching the folder under `Assets/Scripts/`. Omit braces only for single-line guard/loop statements when it stays clean and unambiguous.
- **Casing**:
  - `PascalCase`: Classes, structs, interfaces (`I...`), enums, methods, properties, constants, events, and `public`/`internal` fields.
  - `_camelCase`: `private` instance fields (e.g., `_songPath`, `_sourceStream`).
  - `camelCase`: Parameters and local variables.

### 5. Unity & Architecture Notes
- Keep `.meta` files paired whenever adding, moving, renaming, or deleting assets under `Assets/`.
- UI uses Unity 6 **UI Toolkit** (`PanelRenderer` and `[UxmlElement]` `partial` custom controls).
- Audio playback uses `ManagedBass` / `BassMix` behind `AudioHandlerBase` on non-OpenHarmony targets; preserve platform abstraction boundaries.

---

## Commit Message Convention

All Git commits must follow the structured **Header + Body + Footer** format (in English):

```text
<type>(<optional scope>): <subject>

<body>

<footer>
```

### Structure Rules
1. **Header** (`<type>(<optional scope>): <subject>`) — *Required*
   - **`<type>`**:
     - `feat`: New user-facing or gameplay feature
     - `fix`: Bug fix
     - `refactor`: Code restructuring without changing external behavior
     - `perf`: Performance or memory optimization
     - `style`: Formatting, warning cleanup, or non-functional style improvements
     - `docs`: Documentation changes (`README.md`, `AGENTS.md`, `Docs/`)
     - `test`: Adding or updating tests
     - `build`: Build pipeline, Unity packages, NuGet, or platform target configuration
     - `ci`: CI/CD configuration
     - `chore`: Maintenance, asset/submodule updates, or tooling tasks
   - **`<optional scope>`**: Affected module or area (e.g., `Game`, `UI`, `Audio`, `IO`, `Platform`, `Editor`, `Docs`). Omit parentheses when a change spans the whole repository.
   - **`<subject>`**: Concise summary in imperative mood (under ~72 characters).

2. **Body** — *Include whenever the header alone does not capture the full context*
   - Separated from the Header by a blank line.
   - Explain **what** changed and **why** (prefer bullet points `- ` for multi-part changes).

3. **Footer** — *Include when applicable*
   - Separated from the Body by a blank line.
   - Record breaking changes (`BREAKING CHANGE: <description>`) and issue/PR references (e.g., `Closes #42`, `Refs #18`).

### Example
```text
refactor(UI): Simplify maidata metadata parsing with pattern matching

- Replace nested null/whitespace checks with switch expressions and LINQ
- Remove unused local variables and resolve Unity analyzer warnings

Refs #42
```
