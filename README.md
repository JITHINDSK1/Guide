# Guide

A floating Windows command bar for local Qwen 3.5 9B. It uses Comfy Desktop’s Python environment and model loader directly. ComfyUI does not need to be open.

![Guide](idle.png)

## Point and learn

Guide draws a click-through blue cursor with a pulsing ring and typed instructions. Your pointer stays free. The overlay does not accept clicks or keyboard focus.

1. Focus the app on your primary display, then summon Guide with **Ctrl + Alt + G**.
2. Try **Show me how to find the search button** or **/guide Find Search**. Qwen gets a local screenshot for each step. In coaching mode Guide waits for you to act. Click the indicated control yourself, then choose **Next**. Press **Esc** to stop. Check each suggestion before following it.
3. To ask about a specific spot, type a question, hover your mouse over the target without clicking and press **Ctrl + Shift + Enter**. A blank question asks what the control does. Only the screenshot sent locally to Qwen gets a magenta ring. A short answer appears at that spot for 12 seconds. The full answer stays in Guide.
4. **Point to Search** locates an exact visible accessible name. **Point to 640, 450** marks a primary-screen pixel position without a model call.

## Launch and search

Type **Brave** or **Open Brave and search for Windows keyboard shortcuts**. A plain **Search for city maps** also uses Brave and submits the query to the configured search provider. No model warm-up or slash command is required.

For other desktop apps try **Open** followed by the exact Start Menu shortcut name. Guide checks the search field, verifies a matching installed shortcut and uses the shortcut when Windows hides its result labels. A missing match prompts for a different name. Apps without a .lnk shortcut may be missed. Built-in quick launches still use direct paths.

For a multi-step search, try **Open Brave and search for Coursera and open my profile in it**. Guide searches for Coursera, checks that results appeared, then passes the remaining task to local Qwen with a primary-screen snapshot. Review each proposed click. Sign in yourself if prompted. Quote the full search phrase to keep action words inside it. The splitter recognizes common action phrases and can miss unfamiliar wording.

## Desktop actions

**/drive Find and click Search** moves and clicks the real pointer after approval. Focus the app, summon Guide and check the proposed target first. **/do Find the search button** previews each step and asks before acting. Guide uses Windows accessibility to invoke buttons, select items or focus editable controls. For unsupported controls it can ask you to click. Qwen may misidentify controls. Both modes work in one target window for up to six steps. This is not background multitasking. Changing focus can stop the task. Typing still uses the focused Windows field.

- **Click Search** physically clicks one exact accessible match. **Move mouse to center** and **Move to 640, 450** move the real Windows cursor immediately, even while Qwen is starting. Move the mouse yourself or press Esc to stop.
- **Type Hello there** types a single line in the previously focused field without pressing Enter.
- **Open Telegram in Brave** opens Telegram Web. **/telegram Study Team** tries to select a unique chat via accessible controls. Sign in yourself first. It cannot verify an inaccessible page or ambiguous results.


## Other controls

- **Enter** asks a text question. **Ctrl + Enter** sends a single primary-screen snapshot with a question and returns text only. Screenshots are processed locally in memory.
- Quick launches include Brave, Calculator, Notepad, Paint, Explorer, Downloads, Settings and VS Code.
- Drag the top-left grip. Right-click for examples, model warm-up, unload, minimize or quit. Cold startup can take over a minute. Qwen preloads at launch and stays warm until manual unload or quit. Cancellation discards results, so the next AI request may wait for an in-flight answer. A failed worker can restart. ComfyUI splits weights between GPU and RAM based on available memory. Right-click Unload Qwen to free memory before heavy GPU tasks. Each request is independent. Responses are capped at 96 generated tokens.

## Installation

Keep Guide.exe and worker.py together. Tested on 64-bit Windows with Comfy Desktop standalone NVIDIA ComfyUI v0.42.1. No model is included.

By default the app uses these paths under %LOCALAPPDATA%\Comfy-Desktop.

- GUIDE_COMFY defaults to ComfyUI-Installs\ComfyUI\ComfyUI containing .venv\Scripts\python.exe and comfy.
- GUIDE_MODEL defaults to ComfyUI-Shared\models\text_encoders\qwen3.5_9b_w4a8_gptq.safetensors.

Set those environment variables to absolute paths for other locations. Restart Guide after changing them. For a source build, close Guide and run build.cmd using .NET Framework 4.8.

## Tests

Run Guide.exe --test to render the previews and check the layout and launch mapping. Add --probe to run four real local model requests on a sample instruction and the rendered UI. The probe also requests a click prediction on the preview. It never clicks. Use --overlay-test to check the click-through pointer and invoke a temporary test button. The separate --input-test opens a temporary window, moves the real cursor, clicks and types sample text. Leave the mouse and keyboard idle during this test. See input-test.log. Check the exit code and probe.log for results. Failures write test.log.
