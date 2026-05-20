# FlowSharp Demos

This folder contains FlowSharp `.fsd` diagrams that range from simple shape/control examples to FlowSharpCode, Python, runtime-control, and HOPE demos.

## Launch Modes

Build first:

```powershell
dotnet build D:\github\FlowSharp\FlowSharp.sln
```

From the repository root, start FlowSharp with one of these module sets:

```powershell
.\bin\Debug\net8.0-windows\FlowSharp.exe .\Demos\<demo>.fsd
.\bin\Debug\net8.0-windows\FlowSharp.exe .\FlowSharpCodeModules.xml .\Demos\<demo>.fsd
.\bin\Debug\net8.0-windows\FlowSharp.exe .\FlowSharpRuntimeControlModules.xml .\Demos\<demo>.fsd
```

- Default `modules.xml`: normal canvas, toolbox, editor, property grid, FlowSharpCode editor/compiler/output services.
- `FlowSharpCodeModules.xml`: default app plus REST, WebSocket, and HOPE services. Use this for FlowSharpCode, HOPE, and service-backed demos.
- `FlowSharpRuntimeControlModules.xml`: runtime-control REST/WebSocket services without FlowSharpCode/HOPE editor services. Use this for automation-only checks.

For demos that compile and run generated executables, launch from the repository root so generated executables can find repo-root support files such as `htwmodules.xml` and `soundPlayerModules.xml`.

## Root Demos

### `btntest.fsd`

Purpose: Shows Windows-control shapes driven through the FlowSharp REST runtime-control API.

Visible after load: Two text URL examples, a checkbox named `ck1`, and a button named `btnTest`.

Run steps:

1. Launch with REST support:

   ```powershell
   .\bin\Debug\net8.0-windows\FlowSharp.exe .\FlowSharpCodeModules.xml .\Demos\btntest.fsd
   ```

2. Open the URLs shown on the canvas, or call equivalent URLs:

   ```text
   http://localhost:8001/flowsharp?cmd=CmdUpdateProperty&ShapeName=btnTest&PropertyName=Text&Value=Hello+World!
   http://localhost:8001/flowsharp?cmd=CmdUpdateProperty&ShapeName=ck1&PropertyName=Text&Value=Option+3
   ```

Prerequisites: REST service from `FlowSharpCodeModules.xml` or `FlowSharpRuntimeControlModules.xml`.

Verification: All-demo deserialization test covers loading this file. Parser coverage verifies the legacy `ShapeName` query parameter maps to the current `Name` property for `CmdUpdateProperty`.

### `Hello FlowSharpCode.fsd`

Purpose: Minimal embedded C# demo.

Visible after load: A single box labeled `Hello FlowSharpCode!`.

Run steps:

1. Launch normally or with FlowSharpCode modules.
2. Select the box to show its embedded C# in the C# editor panel.
3. Use `C# > Compile`.
4. Use `C# > Run`; the output panel should show `Hello FlowSharpCode!`.
5. Use `C# > Stop` because the demo code waits on `Console.ReadLine()`.

Prerequisites: FlowSharpCode compiler/editor/output services. These are in the default `modules.xml`.

Verification: Demo load/manipulation tests cover this file, and editor-panel tests verify the embedded C# appears when the shape is selected.

### `websockettest.fsd`

Purpose: Minimal embedded C# WebSocket client that sends a runtime-control command back into FlowSharp.

Visible after load: One unnamed-looking box with internal name `box`; its embedded C# connects to `ws://127.0.0.1:1100/flowsharp` and sends an update-property command.

Run steps:

1. Launch with WebSocket and FlowSharpCode services:

   ```powershell
   .\bin\Debug\net8.0-windows\FlowSharp.exe .\FlowSharpCodeModules.xml .\Demos\websockettest.fsd
   ```

2. Select the box to view the code.
3. Use `C# > Compile`.
4. Use `C# > Run`.
5. The box text should update to `Hello World`.
6. Use `C# > Stop` because the demo code waits on `Console.ReadLine()`.

Prerequisites: WebSocket service listening on port `1100`. Override with `FLOWSHARP_WEBSOCKET_PORT` only if you also update the embedded code or test endpoint.

Verification: All-demo deserialization covers loading this file. Runtime-control WebSocket integration tests verify the live WebSocket command channel.

### `winctrl-test.fsd`

Purpose: Legacy Windows-control plugin demo.

Visible after load: A button labeled `Foobar` and checkboxes labeled `ABC` and `Fizbin`.

Run steps:

1. Launch normally:

   ```powershell
   .\bin\Debug\net8.0-windows\FlowSharp.exe .\Demos\winctrl-test.fsd
   ```

2. Interact with the controls directly on the canvas.

Prerequisites: `FlowSharpWindowsControlShapes.dll` plugin from `plugins.txt`.

Verification: All-demo deserialization initially exposed legacy persisted `PluginExample.ButtonShape` and `PluginExample.CheckboxShape` type names. The resolver now maps those to current Windows-control shape types, and focused demo tests pass.

### `http vs websocket.fsd`

Purpose: Demonstrates equivalent HTTP and WebSocket paths for publishing runtime-control data and updating UI state.

Visible after load: Groups labeled `HTTP Server`, `WebSocket Server`, `Semantic Publisher / Subscriber`, `Bootstrap`, and `UI`, plus buttons `Send Via HTTP` and `Send Via WebSocket`.

Run steps:

1. Launch from the repository root with FlowSharpCode modules:

   ```powershell
   .\bin\Debug\net8.0-windows\FlowSharp.exe .\FlowSharpCodeModules.xml ".\Demos\http vs websocket.fsd"
   ```

2. Review the diagram sections from left to right.
3. Use `C# > Compile` to build the embedded code.
4. Use `C# > Run` to start the generated service demo.
5. Use the `Send Via HTTP` and `Send Via WebSocket` buttons to publish messages through the two transports.

Prerequisites: REST/WebSocket services from `FlowSharpCodeModules.xml`; generated runtime support file `htwmodules.xml` in the working directory.

Verification: All-demo deserialization and legacy HOPE-shape load coverage verify the diagram loads. Runtime-control HTTP/WebSocket integration tests verify the app-level command channels.

### `HuntTheWumpus.fsd`

Purpose: Interactive Hunt the Wumpus game implemented as a FlowSharpCode/semantic-processing demo.

Visible after load: A large `Game UI` group with hazard indicators, cave text, `Move To ...`, `Shoot Into ...`, and `Play Again` buttons, plus surrounding explanatory code and workflow sections.

Run steps:

1. Launch from the repository root with FlowSharpCode modules:

   ```powershell
   .\bin\Debug\net8.0-windows\FlowSharp.exe .\FlowSharpCodeModules.xml .\Demos\HuntTheWumpus.fsd
   ```

2. Use `C# > Compile`.
3. Use `C# > Run`.
4. Use the move/shoot/play-again buttons in the `Game UI` group.

Prerequisites: FlowSharpCode compiler services and repo-root `htwmodules.xml`.

Verification: All-demo deserialization covers loading this file. Dedicated layout coverage verifies the demo no longer loads with content left of the visible canvas origin.

### `soundPlayer.fsd`

Purpose: Interactive sound generation/player demo using FlowSharpCode workflows and Windows controls.

Visible after load: A `Play` button and `Frequency` trackbar connected to waveform-generation and playback code sections.

Run steps:

1. Launch from the repository root with FlowSharpCode modules:

   ```powershell
   .\bin\Debug\net8.0-windows\FlowSharp.exe .\FlowSharpCodeModules.xml .\Demos\soundPlayer.fsd
   ```

2. Use `C# > Compile`.
3. Use `C# > Run`.
4. Use `Play` and adjust the `Frequency` trackbar.

Prerequisites: FlowSharpCode compiler services and repo-root `soundPlayerModules.xml`. Audio output requires a local audio device.

Verification: All-demo deserialization and legacy HOPE-shape load coverage verify the diagram loads.

## Python Demos

### `Python\HelloWorld.fsd`

Purpose: Minimal embedded Python demo.

Visible after load: A Python file shape labeled `HelloWorld.py`.

Run steps:

1. Launch normally:

   ```powershell
   .\bin\Debug\net8.0-windows\FlowSharp.exe .\Demos\Python\HelloWorld.fsd
   ```

2. Select `HelloWorld.py` to show the Python code.
3. Use `Python > Run`; output should be `Hello World`.

Prerequisites: `python` available on `PATH`. `Python > Compile` runs `pylint.exe`, so linting also requires Pylint.

Verification: All-demo deserialization covers loading this file. The embedded Python was extracted and run with local `python`, producing `Hello World`.

## HOPE Demos

Use `FlowSharpCodeModules.xml` for all HOPE demos because it includes `FlowSharpHopeService.dll`, FlowSharpCode services, and REST/WebSocket services.

Common run steps:

1. Launch with:

   ```powershell
   .\bin\Debug\net8.0-windows\FlowSharp.exe .\FlowSharpCodeModules.xml .\Demos\Hope\<demo>.fsd
   ```

2. Inspect/select code-bearing shapes to view embedded C# or Python.
3. Use the `Hope` menu to build/run HOPE assemblies where the demo is intended to execute.
4. Use `Hope > Stop` when done.

Common prerequisites:

- HOPE and FlowSharpCode services from `FlowSharpCodeModules.xml`.
- `python` on `PATH` for demos containing `PythonLauncher.cs` / Python file shapes.
- Windows speech support for demos using `System.Speech.dll`.
- Network access for demos that call external HTTP resources.

Verification common to HOPE demos: All-demo deserialization covers loading every HOPE `.fsd`. Metadata-reference tests verify legacy bare `Newtonsoft.Json.dll` `AssyRef` values from the affected HOPE demos resolve through package output instead of the removed tracked DLL.

### `Hope\HelloWorld.fsd`

Purpose: Basic HOPE semantic-processing example with timer/text/person-of-interest flow and Python launcher code.

Visible after load: Agent and receptor shapes for timer, text, and person-of-interest flows, plus file/code shapes such as `PythonLauncher.cs`, `Runner.cs`, and `personOfInterest.py`.

Run steps: Use the common HOPE steps above. Start with `Hope > Build`, then `Hope > Run`.

Prerequisites: HOPE services, Python, and speech support if using the speech receptor path.

### `Hope\FFDemo.fsd`

Purpose: HOPE flow demo around USPS address validation request/response semantic types and text display.

Visible after load: Semantic type shapes such as `ST_USPSAddressResponse`, `ST_HttpGet`, `ST_Xml`, and receptor/agent shapes for address verification and display.

Run steps: Use the common HOPE steps above.

Prerequisites: HOPE services, Python, speech/forms refs, and `Newtonsoft.Json.dll` resolved from package output.

### `Hope\FFDemo2.fsd`

Purpose: Larger HOPE flow demo expanding the previous flow with HTML parsing, image display, driver extraction, and vehicle/driver-related semantic types.

Visible after load: Larger agent/receptor graph with labels including `USPS Address Confirm`, `SpeakText`, `Show Image`, `Get Vehicle Image`, `Extract Drivers`, and `ST_Driver`.

Run steps: Use the common HOPE steps above.

Prerequisites: HOPE services, Python, speech/forms refs, `Newtonsoft.Json.dll`, and `HtmlAgilityPack.dll`. `HtmlAgilityPack.dll` is still a legacy DLL dependency in `Libs`.

### `Hope\InsDemo.fsd`

Purpose: Insurance/weather-oriented HOPE demo based on the larger FFDemo2-style graph.

Visible after load: HOPE graph with labels including `Weather Forecast`, `USPS Address Confirm`, `Show Image`, `Extract Drivers`, and navigation shapes.

Run steps: Use the common HOPE steps above.

Prerequisites: HOPE services, Python, speech/forms refs, `Newtonsoft.Json.dll`, `HtmlAgilityPack.dll`, and any external HTTP endpoints used by the weather/lookup code.

### `Hope\StandAlone.fsd`

Purpose: HOPE standalone runner/web-server demo.

Visible after load: File/code shapes such as `WebServer.cs`, `RouteHandlers.cs`, `Program.cs`, `HttpGet.cs`, plus semantic/receptor shapes for birthday/date/text/person-of-interest flows.

Run steps:

1. Launch with `FlowSharpCodeModules.xml`.
2. Use `Hope > Build`.
3. Use `Hope > Run`; standalone runner code uses local HTTP ports `5001` and `5002`.
4. Use `Hope > Stop` when done.

Prerequisites: HOPE services, Python, speech/forms refs, `Newtonsoft.Json.dll`, and free localhost ports `5001` and `5002`.

Verification: Legacy `Newtonsoft.Json.dll` reference resolution is covered for this demo, and HTTP helper integration tests cover the standalone runner HTTP helper path.

## Verification Summary

Current automated evidence:

- Every `.fsd` in this folder deserializes and contains elements.
- Legacy `winctrl-test.fsd` PluginExample control names resolve to current Windows-control shapes.
- `btntest.fsd` legacy `ShapeName` runtime-control URLs map to current `CmdUpdateProperty.Name`.
- `Hello FlowSharpCode.fsd` loads, remains editable on the canvas, and exposes embedded C# in the C# editor.
- Dedicated embedded-code `.fsd` fixtures compile and run through FlowSharpCode and HOPE compiler paths.
- Legacy `Newtonsoft.Json.dll` references from affected HOPE demos resolve through package output.
- `htwmodules.xml` and `soundPlayerModules.xml` parse as demo support module files.
- Runtime-control HTTP/WebSocket integration tests cover live command channels.
- `Python\HelloWorld.fsd` embedded Python runs and prints `Hello World`.
