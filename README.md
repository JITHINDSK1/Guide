# Guide

A floating Windows command bar for local Qwen 3.5 9B. It uses Comfy Desktop’s Python environment and model loader directly. ComfyUI does not need to be open.

![Guide](idle.png)

## Desktop input

Focus the target app on the primary monitor. Press **Ctrl + Alt + G**, type a command and press **Enter**. During a desktop task press **Esc** to stop. Moving the mouse during a glide or typing also interrupts it. Guide uses the real pointer and keyboard. Changes already made stay in the target app.

| Example | Behavior |
| --- | --- |
| `Open Telegram in Brave` | Opens Telegram Web in the installed Brave browser. |
| `/telegram Study Team` | Opens Telegram Web and tries to click Search, type the name, and click a unique exact visible result. Sign in yourself first. Depends on the browser exposing the page URL and controls to Windows accessibility. No message is sent. |
| `Move to 640, 450` | Glides to primary-screen pixel coordinates. |
| `Click Search` | Clicks one exact accessible control name in the previous window. Coordinates also work. |
| `Type Hello there` | Types a literal single line into the previously focused editable field without pressing Enter. |
| `/do Find and click the search icon` | Uses Qwen to inspect a primary-screen snapshot and propose a click or text. Review each step before pressing Click or Type. Up to six steps within the same window. |

Direct input commands act immediately. For /do, the pointer previews each proposed click. Verify the target before approving, especially on changing pages. Model predictions can be inaccurate. Stop if the target is wrong. Do not use sensitive information. Some apps hide controls or prevent input. If a task stops, refocus the target app and summon Guide again.

## Other controls

- **Enter** asks a text question. **Ctrl + Enter** sends a single primary-screen snapshot with a question and returns text only. Screenshots are processed locally in memory.
- Quick launches include Brave, Calculator, Notepad, Paint, Explorer, Downloads, Settings and VS Code.
- Drag the top-left grip. Right-click for examples, model warm-up, unload, minimize or quit. Cold startup can take over a minute. The model unloads after five idle minutes. Each request is independent. Responses are capped at 96 generated tokens.

## Installation

Keep Guide.exe and worker.py together. Tested on 64-bit Windows with Comfy Desktop standalone NVIDIA ComfyUI v0.42.1. No model is included.

By default the app uses these paths under %LOCALAPPDATA%\Comfy-Desktop.

- GUIDE_COMFY defaults to ComfyUI-Installs\ComfyUI\ComfyUI containing .venv\Scripts\python.exe and comfy.
- GUIDE_MODEL defaults to ComfyUI-Shared\models\text_encoders\qwen3.5_9b_w4a8_gptq.safetensors.

Set those environment variables to absolute paths for other locations. Restart Guide after changing them. For a source build, close Guide and run build.cmd using .NET Framework 4.8.

## Tests

Run Guide.exe --test to render the previews and check the layout and launch mapping. Add --probe to run two real local model requests on a sample instruction and the rendered UI. The probe also requests a click prediction on the preview. It never clicks. The separate --input-test opens a temporary window, moves the real cursor, clicks and types sample text. Leave the mouse and keyboard idle during this test. See input-test.log. Check the exit code and probe.log for results. Failures write test.log.
