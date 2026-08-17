using DynamicIsland.Core;

namespace DynamicIsland.Core.Tests;

public class WindowExclusionRulesTests
{
    private static WindowInfo Info(
        int handle = 1,
        string className = "Standard",
        bool isVisible = true,
        bool isToolWindow = false) =>
        new(
            Handle: (IntPtr)handle,
            Title: "Window",
            ClassName: className,
            ProcessName: "app.exe",
            ProcessPath: @"C:\app.exe",
            IsVisible: isVisible,
            IsToolWindow: isToolWindow);

    [Fact]
    public void Ordinary_visible_window_is_not_excluded()
    {
        Assert.False(WindowExclusionRules.ShouldExclude(Info(), selfHandle: (IntPtr)999));
    }

    [Fact]
    public void Island_itself_is_excluded_by_handle()
    {
        Assert.True(WindowExclusionRules.ShouldExclude(Info(handle: 42), selfHandle: (IntPtr)42));
    }

    [Fact]
    public void Invisible_window_is_excluded()
    {
        Assert.True(WindowExclusionRules.ShouldExclude(Info(isVisible: false), selfHandle: (IntPtr)999));
    }

    [Fact]
    public void Tool_window_is_excluded()
    {
        Assert.True(WindowExclusionRules.ShouldExclude(Info(isToolWindow: true), selfHandle: (IntPtr)999));
    }

    [Theory]
    [InlineData("Progman")]
    [InlineData("WorkerW")]
    [InlineData("Shell_TrayWnd")]
    public void System_shell_window_classes_are_excluded(string className)
    {
        Assert.True(WindowExclusionRules.ShouldExclude(Info(className: className), selfHandle: (IntPtr)999));
    }
}

