using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace KeePassDarkMode.Decorators
{
    // Keep initial native child paints off screen; restore the original opacity
    // only after the synchronous paint and the theme's after-paint hooks return.
    internal sealed class FirstFrameDecorator : IDisposable
    {
        private const int WS_EX_LAYERED = 0x80000;

        private readonly Form _form;
        private int _originalStyle;
        private bool _armed;
        private bool _cloaked;
        private Timer _failsafe;

        [DllImport("user32.dll")]
        private static extern bool RedrawWindow(IntPtr window, IntPtr rectangle, IntPtr region, uint flags);

        [DllImport("user32.dll", ExactSpelling = true)]
        private static extern bool IsWindowVisible(IntPtr window);

        [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
        private static extern int GetWindowLong(IntPtr window, int index);
        [DllImport("user32.dll", EntryPoint = "SetWindowLongW")]
        private static extern int SetWindowLong(IntPtr window, int index, int value);
        [DllImport("user32.dll")]
        private static extern bool SetLayeredWindowAttributes(IntPtr window, uint key, byte alpha, uint flags);

        private const int DWMWA_CLOAK = 13;

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);
        [DllImport("dwmapi.dll")]
        private static extern int DwmFlush();

        // A cloaked window exists and paints normally, but is not composed on
        // screen. Unlike the layered bit this survives style updates that
        // KeePass triggers while the form is loading.
        private bool SetCloak(bool cloak)
        {
            try
            {
                int value = cloak ? 1 : 0;
                return DwmSetWindowAttribute(_form.Handle, DWMWA_CLOAK, ref value, sizeof(int)) == 0;
            }
            catch (DllNotFoundException) { return false; }
            catch (EntryPointNotFoundException) { return false; }
        }

        internal static bool IsNativeVisible(Form form)
        {
            // WinForms Visible is already true during KeePass Load/WindowAdded.
            // Do not create a handle just to test native presentation state.
            return form.IsHandleCreated && IsWindowVisible(form.Handle);
        }

        internal FirstFrameDecorator(Form form)
        {
            _form = form;
            if (IsNativeVisible(form)) return;
            // Preserve third-party transparency; this guard only owns opaque windows.
            if (form.Opacity != 1 || form.AllowTransparency) return;
            if (!form.IsHandleCreated) { form.HandleCreated += OnHandleCreated; return; }
            Arm();
        }

        private void OnHandleCreated(object sender, EventArgs e)
        {
            _form.HandleCreated -= OnHandleCreated;
            if (!IsNativeVisible(_form)) Arm();
        }

        private void Arm()
        {
            _form.Shown += OnShown;
            _cloaked = SetCloak(true);
            if (_cloaked)
            {
                // Never leave a window invisible, whatever happens in Load/Shown.
                _failsafe = new Timer { Interval = 2000 };
                _failsafe.Tick += delegate { Restore(); };
                _failsafe.Start();
                return;
            }

            _originalStyle = GetWindowLong(_form.Handle, -20);

            // No WS_EX_COMPOSITED here: the off-screen buffer starts black, so
            // dialogs whose children have not painted yet (e.g. the Options
            // form, built in Shown) appear as black blocks until repainted.
            // The layered alpha trick below covers the first frame instead.

            // Form.Opacity calls UpdateStyles while managed Visible is true during
            // Load. That can show the HWND before its final monitor position.
            // Native style/alpha changes must never call ShowWindow or SetWindowPos.
            // Skip the layered trick when someone else already owns the bit.
            if ((_originalStyle & WS_EX_LAYERED) == 0)
            {
                SetWindowLong(_form.Handle, -20, GetWindowLong(_form.Handle, -20) | WS_EX_LAYERED);
                _armed = SetLayeredWindowAttributes(_form.Handle, 0, 0, 2);
                if (!_armed)
                    SetWindowLong(_form.Handle, -20, GetWindowLong(_form.Handle, -20) & ~WS_EX_LAYERED);
            }
        }

        private void OnShown(object sender, EventArgs e)
        {
            _form.Shown -= OnShown;
            // Other Shown handlers still build controls (the options page of
            // this plugin, icon lists) - reveal the window after all of them.
            if (!_form.IsDisposed && _form.IsHandleCreated)
                _form.BeginInvoke(new MethodInvoker(Reveal));
        }

        private void Reveal()
        {
            try
            {
                // INVALIDATE | ERASE | ALLCHILDREN | UPDATENOW | FRAME.
                if (!_form.IsDisposed && _form.IsHandleCreated)
                {
                    RedrawWindow(_form.Handle, IntPtr.Zero, IntPtr.Zero, 0x0585);
                    if (_cloaked) DwmFlush();
                }
            }
            finally { Restore(); }
        }

        private void Restore()
        {
            if (_failsafe != null) { _failsafe.Dispose(); _failsafe = null; }
            if (_cloaked)
            {
                _cloaked = false;
                if (!_form.IsDisposed && !_form.Disposing && _form.IsHandleCreated) SetCloak(false);
            }
            if (!_armed) return;
            _armed = false;
            if (!_form.IsDisposed && !_form.Disposing && _form.IsHandleCreated)
            {
                SetLayeredWindowAttributes(_form.Handle, 0, 255, 2);
                // Restore only our bit; preserve changes made by KeePass in Load.
                int style = GetWindowLong(_form.Handle, -20);
                SetWindowLong(_form.Handle, -20, style & ~WS_EX_LAYERED);
            }
        }

        public void Dispose()
        {
            _form.Shown -= OnShown;
            _form.HandleCreated -= OnHandleCreated;
            Restore();
        }
    }
}
