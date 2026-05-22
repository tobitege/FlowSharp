---
name: flowsharp-repl
description: Use FlowSharp's local PowerShell REPL, runtime-control API, and .flow macro scripts. Use when driving or verifying the running FlowSharp WinForms app through WebSocket, HTTP, tools/FlowSharpRepl.ps1, or tools/repl-scripts.
---

# FlowSharp REPL

## Purpose

Use this skill to control a live FlowSharp instance through the repository's runtime-control interface. The REPL is useful for bug verification, smoke tests, diagram automation, and inspecting the live WinForms app state.

## Prerequisites

- Work from the repository root.
- Use PowerShell on Windows.
- Build first when binaries may be stale:

```powershell
dotnet build FlowSharp.sln -c Debug
```

## Start FlowSharp With Runtime Control

The default app launch does not enable runtime-control listeners. Start FlowSharp with the runtime-control module set:

```powershell
$env:FLOWSHARP_MACRO_STEP_DELAY_MS = "0"
.\bin\Debug\net8.0-windows\FlowSharp.exe .\FlowSharpRuntimeControlModules.xml
```

Runtime endpoints:

- HTTP: `http://localhost:8001/flowsharp`
- WebSocket: `ws://localhost:1100/flowsharp/`

## Start The REPL

Launch the included local REPL client:

```powershell
powershell -ExecutionPolicy Bypass -File tools\FlowSharpRepl.ps1
```

The REPL defaults to `ws://localhost:1100/flowsharp/`. To target another runtime, pass `-Uri`, set `FLOWSHARP_REPL_URI`, or set `FLOWSHARP_WEBSOCKET_PORT`.

## REPL Workflow

1. Start FlowSharp with `FlowSharpRuntimeControlModules.xml`.
2. Start `tools\FlowSharpRepl.ps1`.
3. Send one command per line.
4. Prefer inspection commands after state-changing commands.
5. Use `.flow` macro files for repeatable scenarios.

Useful forms:

```text
:load C:\temp\verify.flow
listcanvases
newcanvas Name="Verification"
dropshape ShapeName=Box Name=Start X=100 Y=120 Text="Start"
selectshapes Name=Start
inspectshape Name=Start Properties=TextAlign,DisplayRectangle
getselection
listshapes IncludeConnectors=true
```

## Macro Scripts

Reusable regression scripts live in:

```text
tools\repl-scripts\bug-review\
```

Run the feature-surface verifier when the broad runtime command surface needs checking:

```powershell
powershell -ExecutionPolicy Bypass -File tools\repl-scripts\bug-review\Test-RuntimeFeatureSurfaces.ps1
```

With no URI supplied, the verifier starts FlowSharp with `FlowSharpRuntimeControlModules.xml` on dynamic ports, runs the macro, and shuts FlowSharp down.

## Command Notes

- Commands are query-string style command text using `cmd=<command>` on HTTP and the raw command text in the REPL.
- `listcanvases`, `listshapes`, `getselection`, `inspectshape`, and `runmacro` return JSON.
- Most other successful HTTP commands return `OK`; WebSocket commands may return an empty payload unless they fail.
- Command aliases and legacy `Cmd` prefixes are accepted. `listcanvases`, `list-canvases`, `list_canvases`, and `CmdListCanvases` resolve to the same command type.
- Macro playback uses a default delay unless `FLOWSHARP_MACRO_STEP_DELAY_MS` is set before launching FlowSharp.

## Verification Pattern

For a bug or behavior check:

1. Reproduce or construct the state with REPL commands.
2. Inspect state with `inspectshape`, `listshapes`, `getselection`, or `getcanvasview`.
3. Save or export only when the scenario requires persisted or visual output.
4. Prefer existing `.flow` files when they already cover the behavior.
5. Report the exact commands used and the relevant JSON fields observed.
