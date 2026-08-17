# DynamicIsland

Windows 11 desktop widget (a "dynamic island") that stashes open windows so the desktop stays tidy without closing them.

## Domain vocabulary

- **灵动岛 / island** — the always-on-top capsule at the top-center of the primary screen that hosts stashed windows.
- **收纳 / stash** — the action of minimizing the foreground window and adding it to the session list. A stashed window is never closed; its taskbar button stays.
- **收纳列表 / stash list** — the session-scoped, in-memory collection of stashed windows. Not persisted across restarts.
- **恢复 / restore** — bringing a stashed window back and focusing it. Restoring removes the entry from the stash list.
- **移出收纳 / unstash** — removing an entry from the stash list without touching the window state.
- **自动隐藏 / auto-hide** — fading the island out when the stash list is empty and revealing it when the mouse reaches the top-center.
- **窗口控制接口 / window controller** — the single seam where all Win32 calls converge (foreground query, minimize, restore, focus, icon, close). UI and session logic depend only on this interface.

## Key decisions

- WPF + .NET 10, pure C#, no third-party UI framework; developed with `dotnet run`.
- Hotkey `Ctrl+Alt+D` stashes the foreground window only.
- Stash list is session-scoped; island position and auto-hide toggle persist to `settings.json` under user AppData.

