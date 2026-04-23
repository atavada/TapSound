using System.ComponentModel;
using System.Runtime.InteropServices;
using TapSound.Core.Contracts;
using TapSound.Core.Domain;

namespace TapSound.Infrastructure.Input;

public sealed class GlobalHotkeyService : IGlobalHotkeyService
{
    public event EventHandler<KeyChord>? HotkeyPressed;

    private readonly object _sync = new();
    private readonly HashSet<int> _pressedKeys = new();

    private Thread? _hookThread;
    private uint _hookThreadId;
    private IntPtr _hookHandle;
    private HookProc? _hookProc;
    private ManualResetEventSlim? _hookReadySignal;
    private Exception? _startupException;
    private bool _started;

    public ValueTask StartAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException("GlobalHotkeyService hanya didukung di Windows.");
        }

        lock (_sync)
        {
            if (_started)
            {
                return ValueTask.CompletedTask;
            }

            _hookReadySignal = new ManualResetEventSlim(false);
            _startupException = null;

            _hookThread = new Thread(HookThreadMain)
            {
                IsBackground = true,
                Name = "TapSound-KeyboardHook"
            };

            _hookThread.Start();
        }

        _hookReadySignal!.Wait(cancellationToken);

        if (_startupException is not null)
        {
            throw new InvalidOperationException("Gagal memulai keyboard hook global.", _startupException);
        }

        lock (_sync)
        {
            _started = true;
        }

        return ValueTask.CompletedTask;
    }

    public ValueTask StopAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        Thread? threadToJoin;
        uint threadId;

        lock (_sync)
        {
            if (!_started && _hookThread is null)
            {
                return ValueTask.CompletedTask;
            }

            threadToJoin = _hookThread;
            threadId = _hookThreadId;
            _started = false;
        }

        if (threadId != 0)
        {
            NativeMethods.PostThreadMessage(threadId, NativeMethods.WmQuit, IntPtr.Zero, IntPtr.Zero);
        }

        if (threadToJoin is not null && threadToJoin.IsAlive)
        {
            threadToJoin.Join(TimeSpan.FromSeconds(2));
        }

        lock (_sync)
        {
            _pressedKeys.Clear();
            _hookThread = null;
            _hookThreadId = 0;
            _hookReadySignal?.Dispose();
            _hookReadySignal = null;
        }

        return ValueTask.CompletedTask;
    }

    public void Dispose()
    {
        _ = StopAsync();
    }

    private void HookThreadMain()
    {
        _hookThreadId = NativeMethods.GetCurrentThreadId();
        _hookProc = HookCallback;

        _hookHandle = NativeMethods.SetWindowsHookEx(
            NativeMethods.WhKeyboardLl,
            _hookProc,
            IntPtr.Zero,
            0);

        if (_hookHandle == IntPtr.Zero)
        {
            _startupException = new Win32Exception(Marshal.GetLastWin32Error());
            _hookReadySignal?.Set();
            return;
        }

        _hookReadySignal?.Set();

        while (NativeMethods.GetMessage(out var message, IntPtr.Zero, 0, 0) > 0)
        {
            NativeMethods.TranslateMessage(ref message);
            NativeMethods.DispatchMessage(ref message);
        }

        if (_hookHandle != IntPtr.Zero)
        {
            NativeMethods.UnhookWindowsHookEx(_hookHandle);
            _hookHandle = IntPtr.Zero;
        }
    }

    private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            var message = unchecked((int)(long)wParam);
            var keyData = Marshal.PtrToStructure<KbdLlHookStruct>(lParam);
            var virtualKey = (int)keyData.VkCode;

            if (message is NativeMethods.WmKeyDown or NativeMethods.WmSysKeyDown)
            {
                bool firstPress;
                lock (_sync)
                {
                    firstPress = _pressedKeys.Add(virtualKey);
                }

                if (firstPress)
                {
                    var chord = BuildKeyChord(virtualKey);
                    ThreadPool.UnsafeQueueUserWorkItem(static state =>
                    {
                        var payload = ((GlobalHotkeyService Service, KeyChord Chord))state!;
                        payload.Service.HotkeyPressed?.Invoke(payload.Service, payload.Chord);
                    }, (this, chord));
                }
            }
            else if (message is NativeMethods.WmKeyUp or NativeMethods.WmSysKeyUp)
            {
                lock (_sync)
                {
                    _pressedKeys.Remove(virtualKey);
                }
            }
        }

        return NativeMethods.CallNextHookEx(_hookHandle, nCode, wParam, lParam);
    }

    private static KeyChord BuildKeyChord(int virtualKey)
    {
        var modifiers = KeyModifiers.None;

        if (NativeMethods.IsKeyDown(NativeMethods.VkControl))
        {
            modifiers |= KeyModifiers.Control;
        }

        if (NativeMethods.IsKeyDown(NativeMethods.VkMenu))
        {
            modifiers |= KeyModifiers.Alt;
        }

        if (NativeMethods.IsKeyDown(NativeMethods.VkShift))
        {
            modifiers |= KeyModifiers.Shift;
        }

        if (NativeMethods.IsKeyDown(NativeMethods.VkLWin) || NativeMethods.IsKeyDown(NativeMethods.VkRWin))
        {
            modifiers |= KeyModifiers.Win;
        }

        return new KeyChord(virtualKey, modifiers);
    }
}
