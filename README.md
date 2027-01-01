# Modern Calculator

A modern, dark calculator for Windows. It works completely offline, needs no account and ships as one small EXE file.
Written in C# and WPF without any third-party libraries.

## Screenshots

<!-- Replace the files in docs/screenshots to update these images. -->

| Calculator | History panel | Wide window with sidebar |
| --- | --- | --- |
| ![Calculator](docs/screenshots/main.png) | ![History panel](docs/screenshots/history.png) | ![Sidebar](docs/screenshots/wide.png) |

## Features

- **Basic operations:** addition, subtraction, multiplication, division, percent, sign change, decimals
- **Advanced functions:** square root, square, power, reciprocal, parentheses, π
- **Operator precedence:** `2 + 3 × 4` is 14; powers are evaluated from right to left
- **Precise results:** numbers are stored as fractions, so `0.1 + 0.2` is exactly `0.3` and `1 ÷ 3 × 3` is exactly `1`. Irrational results are calculated with 100 digits; 20 are displayed.
- **History:** the last 200 calculations are kept after a restart. Click an entry to use it again, or insert its result into the expression you are typing.
- **Clear messages** for division by zero, invalid input, numbers that are too large, and incomplete expressions
- **Responsive layout:** the history is a sidebar in wide windows and a fold-out panel in narrow ones

### Percent

After `+` or `−`, a percentage refers to the value on the left: `200 + 10%` is 220.
Everywhere else it simply means "divided by 100": `200 × 10%` is 20.

### Keyboard shortcuts

| Key | Action |
| --- | --- |
| `0`–`9` | Digits |
| `+` `-` `*` `/` | Operators |
| `.` or `,` | Decimal point |
| `Enter` or `=` | Calculate (press again to repeat the last operation) |
| `Esc` | Clear everything |
| `Backspace` | Delete the last digit or undo the last step |
| `Delete` | Clear entry (CE) |
| `(` `)` `%` | Parentheses, percent |
| `^` or `Y` | Power |
| `Q` / `S` / `R` | Square / square root / reciprocal |
| `P` / `N` | π / change sign |
| `Ctrl+C` / `Ctrl+V` | Copy the result / paste a number |
| `Ctrl+H` | Show or hide the history |

## System requirements

- Windows 10 version 1903 or later, or Windows 11 (64-bit)
- .NET Framework 4.8, which is already part of these Windows versions

## Installation

1. Download `ModernCalculator.exe` from the **Releases** page of this repository, or build it yourself (see below).
2. Put the file in any folder you like.

There is no installer. To uninstall, delete the EXE and the folder `%LOCALAPPDATA%\ModernCalculator`, which contains the history.

## Building

### Without Visual Studio

Windows already contains the required compiler. Run this in the project folder:

```bat
.\build.cmd
```

The script runs the unit tests, builds the release version and creates `dist\ModernCalculator.exe`.

### With Visual Studio

1. Install Visual Studio 2019 or 2022 with the **.NET desktop development** workload and the **.NET Framework 4.8 targeting pack**.
2. Open `ModernCalculator.sln`, select **Release** and choose **Build > Build Solution**.

## Running

Double-click `dist\ModernCalculator.exe`, or run:

```bat
.\dist\ModernCalculator.exe
```

## Tests

`build.cmd` runs the unit tests. The UI tests operate the finished EXE (all buttons, keyboard, history, errors and window sizes):

```bat
powershell -ExecutionPolicy Bypass -File tests\UiTests.ps1
```

## Project structure

```text
src/ModernCalculator/
  Core/         Calculation logic, independent of the user interface
  Services/     Saving and loading the history
  ViewModels/   Connects the logic to the user interface
  Views/        Window, keypad and history panel
  Themes/       Colors, fonts and button styles
tests/          Unit tests and UI tests
build.cmd       Tests, release build and finished EXE
```

## License

[MIT](LICENSE)
