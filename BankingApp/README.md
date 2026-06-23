# Banking Application (ATM Simulator)

A console-based ATM simulator built in C# (.NET 8) for the Introduction to
Programming final project.

## How to run

You need the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
installed.

```bash
cd BankingApp
dotnet run
```

On first run it creates `Data/account.json` automatically with a demo
account, so you can log in immediately with:

- **Card number:** `1234-5678-9012-3456`
- **CVC:** `123`
- **Expiration date:** whatever `dotnet run` prints is valid — the app
  generates an expiration 3 years in the future every time the data file is
  first created, so it never starts out expired. Check `Data/account.json`
  after the first run to see the exact value, or just enter `01/30`-style
  dates further out if you want to test rejection.
- **PIN:** `1234`

Logs are written to `Data/logs/app.log`.

## Project structure

```
Models/          Plain data classes: Account, CardDetails, Transaction, enums
Services/
  Authentication/  Card + PIN validation rules
  Banking/         Deposit, withdraw, convert, change PIN — the actual business logic
  Storage/         Reads/writes Account to/from the JSON file
  Logging/         Tiny file-based logger behind an ILogger interface
Exceptions/        Custom exceptions for "expected" failures (bad amount, insufficient funds...)
UI/AtmConsole.cs   The only class that touches Console.* — drives the menu loop
Program.cs         Composition root: creates everything and wires it together
```

The split exists so each piece can be explained and tested on its own:
`BankingService` doesn't know it's a console app, `AtmConsole` doesn't know
how data is persisted, and `JsonAccountRepository` doesn't know what a PIN
even is.

## Design decisions worth knowing for the interview

- **Card/PIN retry limit (3 attempts each).** The assignment's flow diagram
  shows looping back on bad input, but the written spec says a failed
  verification "kicks the user out." Both are satisfied: you get 3 tries at
  the card, then 3 tries at the PIN, then the session ends — like a real ATM
  retaining your card.
- **One `Transaction` model with a `Currency` + `Amount` field**, instead of
  copying the sample JSON's `amountGEL`/`amountUSD`/`amountEUR` fields
  (where two of the three are always zero on every entry). Same
  information, no redundant fields.
- **Every mutating action is wrapped in a try/catch in `AtmConsole`.**
  Expected problems (`BankingException` and its subclasses) show a friendly
  message; anything truly unexpected is logged with full detail and shown
  as a generic message — the user never sees a stack trace.
- **The JSON file is written via a temp file + atomic replace**, so a crash
  mid-save can't leave a half-written, corrupt data file.
- **A corrupt or missing data file never crashes the app.** Missing → a
  fresh demo account is created. Corrupt → the bad file is backed up
  (`account.json.corrupt-<timestamp>.bak`) and a fresh account takes its
  place, with both cases logged.
- **Exchange rates are fixed constants** in `ExchangeRateService` (no
  internet call), kept in one small class so a real rate source could
  replace it later without touching anything else.
- **PINs are stored as plain text**, matching the sample JSON in the
  assignment. In a real system you'd hash this (e.g. with PBKDF2/bcrypt) —
  worth mentioning if asked, even though it wasn't required here.

## Manually testing edge cases

```bash
dotnet run
```

Then try: wrong card 3 times in a row, correct card + wrong PIN 3 times,
withdrawing more than your balance, entering a negative amount, entering
letters instead of a number at any prompt, and converting currency. None of
these should ever crash the app or print a stack trace — all are handled
and bring you back to the menu (or, for repeated auth failures, end the
session) with a plain-English message.
