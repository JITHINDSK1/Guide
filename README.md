# Guide

A small Windows command bar for local Qwen 3.5 9B. It uses Comfy Desktop’s Python environment and model loader directly. ComfyUI does not need to be open.

![Guide](idle.png)

## Use

- Type a question and press **Enter**. Each request is independent. Answers are capped at 96 generated tokens.
- **Ctrl + Enter** sends one primary-screen snapshot with the prompt to the local worker. Guide hides during capture. This mode only displays text. Screenshots stay in memory.
- Try **Open Calculator**, **Open Notepad**, **Open Paint**, **Open Explorer**, **Open Downloads**, **Open Settings** or **Open VS Code**. Exact supported launch commands bypass inference. For a launch inferred by Qwen, review the proposed app and click **Open**. Guide does not execute arbitrary commands or automate clicks.
- **Esc** stops the current request or dismisses the reply. When idle it minimizes Guide. **Ctrl + Alt + G** restores it if the shortcut is available. Drag the two diagonal marks to move it.
- Right-click for examples, model warm-up, unloading, minimize or quit. Cold startup can take a minute or more. The worker exits after five idle minutes, on cancellation, or when you quit. Unload it before running large ComfyUI workflows.

## Installation

Keep Guide.exe and worker.py together. Tested on 64-bit Windows with Comfy Desktop standalone NVIDIA ComfyUI v0.42.1. No model is included.

By default the app uses these paths under %LOCALAPPDATA%\Comfy-Desktop.

- GUIDE_COMFY defaults to ComfyUI-Installs\ComfyUI\ComfyUI containing .venv\Scripts\python.exe and comfy.
- GUIDE_MODEL defaults to ComfyUI-Shared\models\text_encoders\qwen3.5_9b_w4a8_gptq.safetensors.

Set those environment variables to absolute paths for other locations. Restart Guide after changing them. For a source build, close Guide and run build.cmd using .NET Framework 4.8.

## Tests

Run Guide.exe --test to render the previews and check the layout and launch mapping. Add --probe to run two real local model requests on a sample instruction and the rendered UI. Tests do not launch apps or capture your desktop. Check the exit code and probe.log for results. Failures write test.log.
