using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using NAudio.Midi;

public partial class MainForm : Form
{
    // --- UI Controls ---
    private ComboBox cmbDevices;
    private Button btnToggle;
    private Button btnRefresh; // New Button
    private TextBox txtLog;

    // --- MIDI Variables ---
    private MidiIn midiIn;
    private bool isMonitoring = false;

    // --- Native / Input Simulator Definitions ---
    const int INPUT_KEYBOARD = 1;
    const uint KEYEVENTF_SCANCODE = 0x0008;
    const uint KEYEVENTF_KEYUP = 0x0002;

    [StructLayout(LayoutKind.Sequential)]
    struct INPUT
    {
        public uint type;
        public InputUnion U;
    }

    [StructLayout(LayoutKind.Explicit)]
    struct InputUnion
    {
        [FieldOffset(0)] public KEYBDINPUT ki;
        [FieldOffset(0)] public MOUSEINPUT mi;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct KEYBDINPUT
    {
        public ushort wVk;
        public ushort wScan;
        public uint dwFlags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct MOUSEINPUT
    {
        public int dx; public int dy; public uint mouseData; public uint dwFlags;
        public uint time; public IntPtr dwExtraInfo;
    }

    [DllImport("user32.dll")]
    static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

    // --- Note Mapping ---
    static readonly Dictionary<int, ushort> midiScan = new Dictionary<int, ushort>()
    {
        {36, 0x33}, // ,
        {37, 0x26}, // l
        {38, 0x34}, // .
        {39, 0x27}, // ç
        {40, 0x35}, // ;
        {41, 0x18}, // o
        {42, 0x0B}, // 0
        {43, 0x19}, // p
        {44, 0x0C}, // -
        {45, 0x1A}, // ´
        {46, 0x0D}, // =
        {47, 0x1B}, // [
        {48, 0x33}, // ,
        {49, 0x26}, // l
        {50, 0x34}, // .
        {51, 0x27}, // ç
        {52, 0x35}, // ;
        {53, 0x18}, // o
        {54, 0x0B}, // 0
        {55, 0x19}, // p
        {56, 0x0C}, // -
        {57, 0x1A}, // ´
        {58, 0x0D}, // =
        {59, 0x1B}, // [
        {60, 0x2C}, // z
        {61, 0x1F}, // s
        {62, 0x2D}, // x
        {63, 0x20}, // d
        {64, 0x2E}, // c
        {65, 0x2F}, // v
        {66, 0x22}, // g
        {67, 0x30}, // b
        {68, 0x23}, // h
        {69, 0x31}, // n
        {70, 0x24}, // j
        {71, 0x32}, // m
        {72, 0x10}, // q
        {73, 0x03}, // 2
        {74, 0x11}, // w
        {75, 0x04}, // 3
        {76, 0x12}, // e
        {77, 0x13}, // r
        {78, 0x06}, // 5
        {79, 0x14}, // t
        {80, 0x07}, // 6
        {81, 0x15}, // y
        {82, 0x08}, // 7
        {83, 0x16}, // u
        {84, 0x17}, // i
        {85, 0x03}, // 2
        {86, 0x11}, // w
        {87, 0x04}, // 3
        {88, 0x12}, // e
        {89, 0x13}, // r
        {90, 0x06}, // 5
        {91, 0x14}, // t
        {92, 0x07}, // 6
        {93, 0x15}, // y
        {94, 0x08}, // 7
        {95, 0x16}, // u
        {96, 0x17},  // i
    };


    public MainForm()
    {
        InitializeCustomUI();

        // Pass 'this' so the tray knows which form to hide/show
        SystemTray.InitializeTrayIcon(this);

        LoadMidiDevices();
    }

    private void InitializeCustomUI()
    {
        FormBorderStyle = FormBorderStyle.FixedSingle;
        Icon = new Icon("./Resources/icon.ico");
        MinimizeBox = false;
        MaximizeBox = false;

        // Width increased slightly to fit new button
        Size = new System.Drawing.Size(430, 300);
        Text = "MIDI to Keyboard";

        // Layout: [ComboBox 200px] [Refresh 80px] [Start 100px]
        cmbDevices = new ComboBox { Left = 10, Top = 10, Width = 200, DropDownStyle = ComboBoxStyle.DropDownList };
        btnRefresh = new Button { Left = 215, Top = 10, Width = 80, Text = "Refresh" };
        btnToggle = new Button { Left = 300, Top = 10, Width = 100, Text = "Start" };
        txtLog = new TextBox { Left = 10, Top = 50, Width = 390, Height = 200, Multiline = true, ScrollBars = ScrollBars.Vertical, ReadOnly = true };

        // Bind Events
        btnRefresh.Click += (s, e) => LoadMidiDevices();
        btnToggle.Click += BtnToggle_Click;
        FormClosing += MainForm_FormClosing;

        Controls.Add(cmbDevices);
        Controls.Add(btnRefresh);
        Controls.Add(btnToggle);
        Controls.Add(txtLog);
    }

    private void LoadMidiDevices()
    {
        // Try to remember what was selected
        string currentSelection = cmbDevices.SelectedItem as string;

        cmbDevices.Items.Clear();

        if (MidiIn.NumberOfDevices == 0)
        {
            cmbDevices.Items.Add("No MIDI devices found");
            cmbDevices.Enabled = false;
            btnToggle.Enabled = false;
            cmbDevices.SelectedIndex = 0;
            return;
        }

        for (int i = 0; i < MidiIn.NumberOfDevices; i++)
        {
            cmbDevices.Items.Add(MidiIn.DeviceInfo(i).ProductName);
        }

        cmbDevices.Enabled = true;
        btnToggle.Enabled = true;

        // Restore selection or pick first
        if (currentSelection != null && cmbDevices.Items.Contains(currentSelection))
            cmbDevices.SelectedItem = currentSelection;
        else
            cmbDevices.SelectedIndex = 0;

        Log("Devices refreshed.");
    }

    private void BtnToggle_Click(object sender, EventArgs e)
    {
        if (!isMonitoring)
            StartMidi();
        else
            StopMidi();
    }

    private void StartMidi()
    {
        try
        {
            if (cmbDevices.SelectedIndex < 0) return;

            int deviceIndex = cmbDevices.SelectedIndex;
            midiIn = new MidiIn(deviceIndex);
            midiIn.MessageReceived += MidiIn_MessageReceived;
            midiIn.Start();

            isMonitoring = true;
            btnToggle.Text = "Stop";
            cmbDevices.Enabled = false;
            btnRefresh.Enabled = false; // Disable refreshing while running
            Log("Started listening on: " + MidiIn.DeviceInfo(deviceIndex).ProductName);
        }
        catch (Exception ex)
        {
            MessageBox.Show("Error starting MIDI: " + ex.Message);
            StopMidi();
        }
    }

    private void StopMidi()
    {
        if (midiIn != null)
        {
            try
            {
                midiIn.Stop();
                midiIn.Dispose();
            }
            catch { }
            midiIn = null;
        }

        isMonitoring = false;
        btnToggle.Text = "Start";
        cmbDevices.Enabled = true;
        btnRefresh.Enabled = true;
        Log("Stopped listening.");
    }

    private void MidiIn_MessageReceived(object sender, MidiInMessageEventArgs e)
    {
        if (e.MidiEvent.Channel != 1) return;

        if (e.MidiEvent is NoteEvent note)
        {
            // Thread-safe UI logging
            Invoke(new Action(() =>
            {
                Log($"Note: {note.NoteNumber} ({note.NoteName}) Cmd: {note.CommandCode}");
            }));

            if (!midiScan.TryGetValue(note.NoteNumber, out ushort scan))
                return;

            bool isNoteOn = note.CommandCode == MidiCommandCode.NoteOn && ((NoteOnEvent)note).Velocity > 0;

            SendKey(scan, isNoteOn);
        }
    }

    static void SendKey(ushort scan, bool down)
    {
        INPUT input = new INPUT
        {
            type = INPUT_KEYBOARD,
            U = new InputUnion
            {
                ki = new KEYBDINPUT
                {
                    wScan = scan,
                    dwFlags = KEYEVENTF_SCANCODE | (down ? 0u : KEYEVENTF_KEYUP)
                }
            }
        };

        SendInput(1, new[] { input }, Marshal.SizeOf(typeof(INPUT)));
    }

    private void Log(string msg)
    {
        if (txtLog.IsDisposed) return;
        txtLog.AppendText($"{DateTime.Now:HH:mm:ss} - {msg}\r\n");
    }

    // --- Intercept Close Event to Minimize to Tray ---
    private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
    {
        // If user clicked "X", CANCEL close and HIDE instead
        if (e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            Hide();
        }
        else
        {
            // If Application.Exit() was called (from Tray), actually close
            StopMidi();
        }
    }
}