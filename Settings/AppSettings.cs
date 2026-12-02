namespace EndfieldCharge.Settings;

public sealed record AppSettings
{
    public double GlobalScale { get; init; } = 0.8;

    /// <summary>旧版显示时长兼容值，同时用于内部动画时间线。</summary>
    public double DisplayDurationSeconds { get; init; } = 6.0;

    /// <summary>未点击的关闭倒计时；null 继承旧版时长，0 表示不超时。</summary>
    public double? UnclickedTimeoutSeconds { get; init; }

    /// <summary>最近一次点击后的关闭倒计时；0 表示不超时。</summary>
    public double ClickedTimeoutSeconds { get; init; } = 0;

    /// <summary>回弹强度 0~0.5。映射到 KS_BackOut 第二控制点 Y = 1 + 值，越大过冲越明显。</summary>
    public double BounceStrength { get; init; } = 0.275;

    /// <summary>波纹强度倍率 0~2。乘到各圈波纹峰值透明度上。</summary>
    public double RippleIntensity { get; init; } = 1.0;

    /// <summary>波纹幅度倍率 0.5~1.5。乘到各圈波纹最终扩散 scale 上。</summary>
    public double RippleSpread { get; init; } = 1.0;

    public HudPosition HudPosition { get; init; } = HudPosition.TopCenter;

    /// HUD 所在显示器：-1 => 主显示器（默认）。
    public int MonitorIndex { get; init; } = -1;
    public string Language { get; init; } = "auto";
    public int LowBatteryThreshold { get; init; } = 20;
    public bool EnableLowBatteryAlert { get; init; } = true;
    public bool EnableFullChargeAlert { get; init; } = true;
    public bool EnablePowerSaverNotify { get; init; } = true;
    public bool EnableAutoStart { get; init; } = false;

    /// <summary>启用全局快捷键唤起 HUD。</summary>
    public bool EnableHotkey { get; init; } = true;

    /// <summary>快捷键修饰键位掩码（MOD_CONTROL|MOD_ALT|MOD_SHIFT|MOD_WIN）。默认 Ctrl + Alt。</summary>
    public uint HotkeyModifiers { get; init; } = 3;

    /// <summary>快捷键虚键码（Win32 VK）。默认 0x48 = H，即 Ctrl + Alt + H。</summary>
    public int HotkeyKey { get; init; } = 0x48;
}

public enum HudPosition
{
    TopCenter,
    TopRight,
    TopLeft,
}
