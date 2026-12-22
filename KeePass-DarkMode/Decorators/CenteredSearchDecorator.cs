using System;
using System.Windows.Forms;
using System.Drawing;
using System.Runtime.InteropServices;
using KeePassDarkMode.Theme;

namespace KeePassDarkMode.Decorators
{
    internal sealed class CenteredSearchDecorator : System.ComponentModel.Component
    {
        // All chrome colors are derived from the active theme so the search box
        // and its native overlays (combo arrow, calendar, field borders) stay
        // correct for any custom theme, dark or light.
        internal struct SearchColors
        {
            public Color Back;      // field background
            public Color Fore;      // field text
            public Color Disabled;  // field text when disabled
            public Color Edge;      // chrome fill (button, seams, overlays)
            public Color Border;    // 1px outlines
            public Color Arrow;     // dropdown triangle, weekday labels

            public static SearchColors From(ITheme theme)
            {
                var back = theme.Control.BackColor;
                var fore = theme.Control.ForeColor;
                if (back.IsEmpty) back = Color.FromArgb(51, 51, 51);
                if (fore.IsEmpty) fore = Color.FromArgb(227, 227, 227);

                var dark = back.R < 128;
                var c = new SearchColors
                {
                    Back = back,
                    Fore = fore,
                    Disabled = Blend(fore, back, 0.25f),
                    Edge = Blend(back, dark ? Color.Black : Color.White, 0.25f),
                    // Dark themes: slightly lighter than the field; light themes:
                    // clearly darker, so the outline stays visible on white.
                    Border = dark ? Lift(back, 14) : Lift(back, -40),
                    Arrow = Blend(fore, back, 0.35f)
                };
                return c;
            }

            // Native GDI expects 0x00BBGGRR.
            public int BackBgr { get { return ToBgr(Back); } }
            public int ForeBgr { get { return ToBgr(Fore); } }
            public int DisabledBgr { get { return ToBgr(Disabled); } }
            public int EdgeBgr { get { return ToBgr(Edge); } }

            private static int ToBgr(Color c) { return (c.B << 16) | (c.G << 8) | c.R; }
            private static Color Lift(Color c, int amount)
            {
                return Color.FromArgb(Clamp(c.R + amount), Clamp(c.G + amount), Clamp(c.B + amount));
            }
            private static Color Blend(Color a, Color b, float t)
            {
                return Color.FromArgb(
                    (int)(a.R + (b.R - a.R) * t),
                    (int)(a.G + (b.G - a.G) * t),
                    (int)(a.B + (b.B - a.B) * t));
            }
            private static int Clamp(int v) { return v < 0 ? 0 : (v > 255 ? 255 : v); }
        }

        private readonly ToolStrip _strip;
        private readonly ToolStripComboBox _search;
        private readonly ToolStripLabel _space = new ToolStripLabel();
        private bool _layingOut;
        private readonly SearchBorderWindow _border;
        internal CenteredSearchDecorator(ToolStrip strip, ToolStripComboBox search, ITheme theme)
        {
            _strip = strip; _search = search;
            _border = new SearchBorderWindow(search.ComboBox, SearchColors.From(theme));
            _space.Name = "KeeThemeCenterSearchSpacer";
            _space.AutoSize = false;
            _space.Margin = Padding.Empty;
            _space.Size = new System.Drawing.Size(0, 1);
            strip.Disposed += OnStripDisposed;
            strip.Items.Insert(strip.Items.IndexOf(search), _space);
            strip.Layout += OnLayout;
            Reposition();
        }
        private void OnStripDisposed(object sender, EventArgs e) { Dispose(); }
        private void OnLayout(object sender, LayoutEventArgs e) { Reposition(); }
        private void Reposition()
        {
            if (_layingOut || _search.IsDisposed) return;
            _layingOut = true;
            try
            {
                int before = _strip.Padding.Left + (_strip.GripStyle == ToolStripGripStyle.Visible ? _strip.GripRectangle.Width : 0);
                int after = _strip.Padding.Right + 18;
                bool passed = false;
                foreach (ToolStripItem item in _strip.Items)
                {
                    if (item == _search) { passed = true; continue; }
                    if (item == _space || !item.Available) continue;
                    int width = item.GetPreferredSize(System.Drawing.Size.Empty).Width + item.Margin.Horizontal;
                    if (passed) after += width; else before += width;
                }
                int wanted = _strip.ImageScalingSize.Width * 20;
                int widthSearch = Math.Min(wanted, Math.Max(100, _strip.ClientSize.Width-before-after-_search.Margin.Horizontal));
                int target = (_strip.ClientSize.Width-widthSearch)/2;
                int spacer = Math.Max(0, Math.Min(target-before-_search.Margin.Left,
                    _strip.ClientSize.Width-before-after-widthSearch-_search.Margin.Horizontal));
                _search.Width = widthSearch;
                _space.Width = spacer;
            }
            finally { _layingOut = false; }
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _strip.Layout -= OnLayout;
                _strip.Disposed -= OnStripDisposed;
                if (!_strip.IsDisposed) _strip.Items.Remove(_space);
                _space.Dispose();
                _border.Dispose();
            }
            base.Dispose(disposing);
        }

        internal sealed class SearchBorderWindow : NativeWindow, IDisposable
        {
            private readonly Control _combo;
            private readonly SearchColors _colors;
            private IntPtr _backgroundBrush;
            private ComboEditEdgeWindow _comboEditEdge;
            [DllImport("gdi32.dll")] private static extern IntPtr CreateSolidBrush(int color);
            [DllImport("gdi32.dll")] private static extern bool DeleteObject(IntPtr obj);
            [DllImport("gdi32.dll")] private static extern int SetBkColor(IntPtr dc, int color);
            [DllImport("gdi32.dll")] private static extern int SetTextColor(IntPtr dc, int color);
            [DllImport("user32.dll")] private static extern IntPtr GetWindowDC(IntPtr hwnd);
            [DllImport("user32.dll")] private static extern int ReleaseDC(IntPtr hwnd, IntPtr dc);
            [StructLayout(LayoutKind.Sequential)] private struct PaintInfo
            {
                public IntPtr Dc; public int Erase; public RectangleNative Rect;
                public int Restore, IncUpdate;
                [MarshalAs(UnmanagedType.ByValArray, SizeConst=32)] public byte[] Reserved;
            }
            [DllImport("user32.dll")] private static extern IntPtr BeginPaint(IntPtr hwnd, out PaintInfo paint);
            [DllImport("user32.dll")] private static extern bool EndPaint(IntPtr hwnd, ref PaintInfo paint);
            [StructLayout(LayoutKind.Sequential)] internal struct ComboInfo
            {
                public int Size;
                public RectangleNative Item, Button;
                public int State;
                public IntPtr Combo, Edit, List;
            }
            [StructLayout(LayoutKind.Sequential)] internal struct RectangleNative { public int Left, Top, Right, Bottom; }
            [DllImport("user32.dll")] internal static extern bool GetComboBoxInfo(IntPtr hwnd, ref ComboInfo info);
            internal SearchBorderWindow(Control combo, SearchColors colors)
            {
                _combo = combo;
                _colors = colors;
                _backgroundBrush = CreateSolidBrush(_colors.EdgeBgr);
                combo.HandleCreated += OnCreated;
                combo.HandleDestroyed += OnDestroyed;
                combo.GotFocus += OnFocus;
                combo.LostFocus += OnFocus;
                IntPtr handle = combo.Handle;
                if (Handle == IntPtr.Zero) AssignHandle(handle);
                AttachComboEditEdge();
            }
            private void AttachComboEditEdge()
            {
                var combo=_combo as ComboBox;
                if (combo == null || combo.DropDownStyle == ComboBoxStyle.DropDownList) return;
                var info = new ComboInfo(); info.Size=Marshal.SizeOf(typeof(ComboInfo));
                if (GetComboBoxInfo(_combo.Handle,ref info) && info.Edit != IntPtr.Zero &&
                    (_comboEditEdge == null || _comboEditEdge.Handle != info.Edit))
                {
                    if (_comboEditEdge != null) _comboEditEdge.Dispose();
                    _comboEditEdge = new ComboEditEdgeWindow(info.Edit, _colors);
                }
            }
            private void OnCreated(object sender, EventArgs e) { AssignHandle(_combo.Handle); AttachComboEditEdge(); }
            private void OnDestroyed(object sender, EventArgs e) { if(_comboEditEdge!=null){_comboEditEdge.Dispose();_comboEditEdge=null;} ReleaseHandle(); }
            private void OnFocus(object sender, EventArgs e) { _combo.Invalidate(); }
            protected override void WndProc(ref Message m)
            {
                // The toolbar's flat adapter paints a light hover/focus frame.
                // Compose native chrome and our dark chrome off screen instead of
                // exposing that intermediate frame and covering it afterwards.
                if (_combo is ComboBox && m.Msg == 0x000F)
                {
                    PaintSearch(ref m);
                    return;
                }
                if (_combo is ComboBox && (m.Msg == 0x0085 || m.Msg == 0x0014))
                { m.Result = new IntPtr(1); return; }
                // The disabled edit child of a ComboBox asks its parent for colors.
                // Returning a dark brush also covers the modal login/locked state.
                if (_combo is ComboBox && (m.Msg == 0x0133 || m.Msg == 0x0138))
                {
                    SetBkColor(m.WParam, _colors.EdgeBgr);
                    SetTextColor(m.WParam, _combo.Enabled ? _colors.ForeBgr : _colors.DisabledBgr);
                    m.Result = _backgroundBrush;
                    return;
                }
                base.WndProc(ref m);
                // Native ComboBox button redraws during mouse/focus changes without
                // necessarily sending another WM_PAINT (notably in KeyPromptForm).
                bool comboInteraction = _combo is ComboBox && (m.Msg == 0x0007 || m.Msg == 0x0008 || m.Msg == 0x0100 || m.Msg == 0x0101 ||
                    m.Msg == 0x0200 || m.Msg == 0x0201 || m.Msg == 0x0202 || m.Msg == 0x014F || m.Msg == 0x0111);
                if (m.Msg != 0x000F && m.Msg != 0x0085 && !comboInteraction) return;
                IntPtr dc = GetWindowDC(m.HWnd);
                if (dc == IntPtr.Zero) return;
                try
                {
                    using (var graphics = Graphics.FromHdc(dc))
                    {
                        if (_combo is ComboBox)
                        {
                            var info = new ComboInfo(); info.Size = Marshal.SizeOf(typeof(ComboInfo));
                            if (GetComboBoxInfo(m.HWnd, ref info))
                            {
                                // The edit and arrow may have a native raised edge between them.
                                using(var brush=new SolidBrush(_colors.Edge))
                                    graphics.FillRectangle(brush,info.Item.Right-2,info.Item.Top,Math.Max(2,info.Button.Left-info.Item.Right+2),info.Item.Bottom-info.Item.Top);
                                DrawComboButton(graphics, Rectangle.FromLTRB(info.Button.Left, info.Button.Top, info.Button.Right, info.Button.Bottom), _colors);
                            }
                        }
                        DrawSearchBorder(graphics, _combo.Size, _colors);
                    }
                }
                finally { ReleaseDC(m.HWnd, dc); }
            }
            private void PaintSearch(ref Message message)
            {
                PaintInfo paint;
                IntPtr dc=BeginPaint(message.HWnd,out paint);
                try
                {
                    if(dc==IntPtr.Zero || _combo.Width<2 || _combo.Height<2)return;
                    using(var bitmap=new Bitmap(_combo.Width,_combo.Height))
                    using(var graphics=Graphics.FromImage(bitmap))
                    {
                        graphics.Clear(_colors.Edge);
                        IntPtr buffer=graphics.GetHdc();
                        try
                        {
                            Message native=Message.Create(message.HWnd,0x0318,buffer,new IntPtr(4));
                            base.WndProc(ref native); // WM_PRINTCLIENT / PRF_CLIENT
                        }
                        finally { graphics.ReleaseHdc(buffer); }
                        using(var pen=new Pen(_colors.Edge,4))
                            graphics.DrawRectangle(pen,0,0,bitmap.Width-1,bitmap.Height-1);
                        var info=new ComboInfo();info.Size=Marshal.SizeOf(typeof(ComboInfo));
                        if(GetComboBoxInfo(message.HWnd,ref info))
                            DrawComboButton(graphics,Rectangle.FromLTRB(info.Button.Left,info.Button.Top,info.Button.Right,info.Button.Bottom), _colors);
                        DrawSearchBorder(graphics,_combo.Size, _colors);
                        using(var target=Graphics.FromHdc(dc))target.DrawImageUnscaled(bitmap,0,0);
                    }
                }
                finally { EndPaint(message.HWnd,ref paint); }
                message.Result=IntPtr.Zero;
            }
            public void Dispose()
            {
                _combo.HandleCreated -= OnCreated;
                _combo.HandleDestroyed -= OnDestroyed;
                _combo.GotFocus -= OnFocus;
                _combo.LostFocus -= OnFocus;
                if(_comboEditEdge!=null){_comboEditEdge.Dispose();_comboEditEdge=null;}
                if (_backgroundBrush != IntPtr.Zero) { DeleteObject(_backgroundBrush); _backgroundBrush = IntPtr.Zero; }
                ReleaseHandle();
                if (!_combo.IsDisposed) _combo.Invalidate(true);
            }
        }

        private sealed class ComboEditEdgeWindow : NativeWindow, IDisposable
        {
            private readonly SearchColors _colors;
            [StructLayout(LayoutKind.Sequential)] private struct Rect { public int Left,Top,Right,Bottom; }
            [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr hwnd,out Rect rect);
            [DllImport("user32.dll")] private static extern IntPtr GetWindowDC(IntPtr hwnd);
            [DllImport("user32.dll")] private static extern int ReleaseDC(IntPtr hwnd,IntPtr dc);
            internal ComboEditEdgeWindow(IntPtr handle, SearchColors colors){_colors=colors;AssignHandle(handle);}
            protected override void WndProc(ref Message m)
            {
                base.WndProc(ref m);
                if(m.Msg!=0xF && m.Msg!=0x85 && m.Msg!=0x7 && m.Msg!=0x8 && m.Msg!=0x201 && m.Msg!=0x202 && m.Msg!=0x100 && m.Msg!=0x101)return;
                Rect rect; if(!GetWindowRect(m.HWnd,out rect))return;
                IntPtr dc=GetWindowDC(m.HWnd);if(dc==IntPtr.Zero)return;
                try {using(var graphics=Graphics.FromHdc(dc))using(var brush=new SolidBrush(_colors.Edge))
                    graphics.FillRectangle(brush,Math.Max(0,rect.Right-rect.Left-2),0,2,rect.Bottom-rect.Top);
                }finally{ReleaseDC(m.HWnd,dc);}
            }
            public void Dispose(){ReleaseHandle();}
        }

        internal static void DrawSearchBorder(Graphics graphics, Size size, SearchColors colors)
        {
            if (size.Width < 2 || size.Height < 2) return;
            using (var pen = new Pen(colors.Border))
                graphics.DrawRectangle(pen, 0, 0, size.Width - 1, size.Height - 1);
        }
        internal static void DrawComboButton(Graphics graphics, Rectangle bounds, SearchColors colors)
        {
            if (bounds.Width < 4 || bounds.Height < 4) return;
            using (var brush = new SolidBrush(colors.Edge)) graphics.FillRectangle(brush, bounds);
            using (var pen = new Pen(colors.Border))
                graphics.DrawLine(pen, bounds.Left, bounds.Top, bounds.Left, bounds.Bottom-1);
            int x = bounds.Left + bounds.Width/2, y = bounds.Top + bounds.Height/2;
            using (var brush = new SolidBrush(colors.Arrow))
                graphics.FillPolygon(brush, new Point[] { new Point(x-3,y-1), new Point(x+3,y-1), new Point(x,y+2) });
        }
    }
}
