using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

// Owns the mutex before Roblox can. Ownership is per thread, so always call from the same thread.
public sealed class MutexGuard : IDisposable
{
    readonly Mutex mutex;
    public bool Owned { get; private set; }

    public MutexGuard(string name) { mutex = new Mutex(false, name); }

    public bool TryAcquire()
    {
        if (Owned) return true;
        try { Owned = mutex.WaitOne(0); }
        catch (AbandonedMutexException) { Owned = true; } // previous owner was killed; ownership still passed to us
        return Owned;
    }

    public void Dispose()
    {
        if (Owned) mutex.ReleaseMutex();
        Owned = false;
        mutex.Dispose();
    }
}

public class MainForm : Form
{
    const string Title = "MultiRoblox";
    readonly MutexGuard guard = new MutexGuard("ROBLOX_singletonMutex");
    readonly Label status = new Label();
    readonly Label detail = new Label();
    readonly Label count = new Label();
    readonly Button open = new Button();
    readonly Button arrange = new Button();
    readonly Button closeAll = new Button();
    readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();

    public MainForm()
    {
        Text = Title;
        Font = new Font("Segoe UI", 10f);
        AutoScaleDimensions = new SizeF(96f, 96f);
        AutoScaleMode = AutoScaleMode.Dpi;
        BackColor = Color.White;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(420, 376);

        status.SetBounds(0, 0, 420, 64);
        status.Font = new Font("Segoe UI", 16f, FontStyle.Bold);
        status.ForeColor = Color.White;
        status.TextAlign = ContentAlignment.MiddleCenter;

        detail.SetBounds(20, 76, 380, 66);
        count.SetBounds(20, 144, 380, 24);
        count.Font = new Font(Font, FontStyle.Bold);

        open.SetBounds(20, 176, 380, 46);
        open.Text = "Open &new Roblox window";
        open.Click += delegate { OpenRoblox(); };

        arrange.SetBounds(20, 230, 380, 38);
        arrange.Text = "&Arrange windows";
        arrange.Click += delegate { ArrangeWindows(); };

        closeAll.SetBounds(20, 276, 380, 38);
        closeAll.Text = "&Close all Roblox";
        closeAll.Click += delegate { CloseAllRoblox(); };

        var tip = new Label();
        tip.SetBounds(20, 322, 396, 50);
        tip.ForeColor = Color.DimGray;
        tip.Font = new Font("Segoe UI", 8.5f);
        tip.Text = "For different accounts, use a separate browser profile\nfor each one and press Play on the Roblox website.";

        Controls.AddRange(new Control[] { status, detail, count, open, arrange, closeAll, tip });

        timer.Interval = 1000;
        timer.Tick += delegate { RefreshState(); };
        timer.Start();
        RefreshState();
    }

    static Process[] Players()
    {
        int session;
        using (var me = Process.GetCurrentProcess()) session = me.SessionId;
        return Array.FindAll(Process.GetProcessesByName("RobloxPlayerBeta"), p => p.SessionId == session);
    }

    void RefreshState()
    {
        int total = 0, windows = 0;
        foreach (var p in Players())
            using (p)
            {
                total++;
                try { if (p.MainWindowHandle != IntPtr.Zero) windows++; }
                catch (InvalidOperationException) { total--; } // just exited
            }

        bool on = guard.TryAcquire();
        status.Text = on ? "Multi-instance is ON" : "Not active yet";
        status.BackColor = on ? Color.FromArgb(22, 128, 61) : Color.FromArgb(180, 83, 9);
        detail.Text = on
            ? "You can open several Roblox windows now.\nKeep this window open (minimizing is fine)."
            : total > 0
                ? "Roblox was already running.\nClose all Roblox and this turns on by itself."
                : "Another multi-instance tool seems to be running.\nClose it and this turns on by itself.";
        count.Text = "Roblox windows: " + windows +
            (total > windows ? "  (+" + (total - windows) + " in background)" : "");
        open.Enabled = on;
        arrange.Enabled = windows > 0;
        closeAll.Enabled = total > 0;
    }

    void OpenRoblox()
    {
        try { using (Process.Start("roblox://")) { } }
        catch (Win32Exception ex) { Warn("Could not open Roblox. Check that it is installed.\n\n" + ex.Message); }
    }

    // Grid cell number `index` when `count` windows share `area`.
    public static Rectangle Cell(Rectangle area, int count, int index)
    {
        int cols = (int)Math.Ceiling(Math.Sqrt(count));
        int rows = (count + cols - 1) / cols;
        int w = area.Width / cols, h = area.Height / rows;
        return new Rectangle(area.X + index % cols * w, area.Y + index / cols * h, w, h);
    }

    void ArrangeWindows()
    {
        var handles = new List<IntPtr>();
        foreach (var p in Players())
            using (p)
            {
                try { if (p.MainWindowHandle != IntPtr.Zero) handles.Add(p.MainWindowHandle); }
                catch (InvalidOperationException) { } // just exited
            }
        // shortcut: Roblox enforces a minimum window size, so cells overlap once they get smaller than that
        var area = Screen.FromControl(this).WorkingArea;
        for (int i = 0; i < handles.Count; i++)
        {
            var c = Cell(area, handles.Count, i);
            ShowWindow(handles[i], 9); // SW_RESTORE: a minimized or maximized window ignores its new size
            MoveWindow(handles[i], c.X, c.Y, c.Width, c.Height, true);
        }
    }

    [DllImport("user32.dll")]
    static extern bool ShowWindow(IntPtr window, int command);
    [DllImport("user32.dll")]
    static extern bool MoveWindow(IntPtr window, int x, int y, int width, int height, bool repaint);

    void CloseAllRoblox()
    {
        if (!Confirm("This force-closes every Roblox window,\nincluding games in progress. Continue?")) return;
        string error = null;
        foreach (var p in Players())
            using (p)
            {
                try { p.Kill(); }
                catch (InvalidOperationException) { } // already exited
                catch (Win32Exception ex) { error = ex.Message; }
            }
        if (error != null) Warn("Some Roblox processes could not be closed.\n\n" + error);
        RefreshState();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (e.CloseReason == CloseReason.UserClosing && guard.Owned)
        {
            var players = Players();
            foreach (var p in players) p.Dispose();
            if (players.Length > 1 &&
                !Confirm("If you exit now, all Roblox windows except one may close.\nExit anyway?"))
                e.Cancel = true;
        }
        base.OnFormClosing(e);
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        timer.Stop();
        guard.Dispose();
        base.OnFormClosed(e);
    }

    bool Confirm(string text)
    {
        return MessageBox.Show(this, text, Title, MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) == DialogResult.Yes;
    }

    void Warn(string text) { MessageBox.Show(this, text, Title, MessageBoxButtons.OK, MessageBoxIcon.Warning); }
}

static class Program
{
    [DllImport("user32.dll")]
    static extern bool SetProcessDPIAware();

    [STAThread]
    static void Main()
    {
        SetProcessDPIAware();
        Application.EnableVisualStyles();
        bool first;
        using (new Mutex(false, "MultiRobloxUI_running", out first))
        {
            if (!first) { MessageBox.Show("MultiRoblox is already running.", "MultiRoblox"); return; }
            Application.Run(new MainForm());
        }
    }
}
