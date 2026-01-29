using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using NAudio.Midi;

class Program
{
    const int INPUT_KEYBOARD = 1;
    const uint KEYEVENTF_SCANCODE = 0x0008;
    const uint KEYEVENTF_KEYUP = 0x0002;

    [StructLayout(LayoutKind.Sequential)]
    struct INPUT
    {
        public uint type;
        public InputUnion U;
    }


    // this layout is mandatory 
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
        public int dx;
        public int dy;
        public uint mouseData;
        public uint dwFlags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    [DllImport("user32.dll")]
    static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

    static void KeyDown(ushort scan)
    {
        INPUT input = new INPUT
        {
            type = INPUT_KEYBOARD,
            U = new InputUnion
            {
                ki = new KEYBDINPUT
                {
                    wScan = scan,
                    dwFlags = KEYEVENTF_SCANCODE
                }
            }
        };

        _ = SendInput(1, [input], Marshal.SizeOf(typeof(INPUT)));
    }

    static void KeyUp(ushort scan)
    {
        INPUT input = new INPUT
        {
            type = INPUT_KEYBOARD,
            U = new InputUnion
            {
                ki = new KEYBDINPUT
                {
                    wScan = scan,
                    dwFlags = KEYEVENTF_SCANCODE | KEYEVENTF_KEYUP
                }
            }
        };

        _ = SendInput(1, [input], Marshal.SizeOf(typeof(INPUT)));
    }


    static readonly Dictionary<int, ushort> midiScan = new()
    {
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
        {84, 0x17}  // i
    };

    static void Main()
    {
        Console.WriteLine("=== MIDI → TECLADO (FINAL) ===");

        Console.WriteLine($"Selected {MidiIn.DeviceInfo(0).ProductName}");

        using MidiIn midi = new(0);

        midi.MessageReceived += MidiMessage;

        midi.Start();

        Console.WriteLine("ENTER para sair");
        Console.ReadLine();

        midi.Stop();
    }


    static void MidiMessage(object? s, MidiInMessageEventArgs e)
    {

        if (e.MidiEvent.Channel != 1)
            return;

        if (e.MidiEvent is NoteEvent note)
        {
            Console.WriteLine($"Note: Number{note.NoteNumber} Nome: {note.NoteName} Command: {note.CommandCode}");

            if (!midiScan.TryGetValue(note.NoteNumber, out ushort scan))
                return;

            if (note.CommandCode == MidiCommandCode.NoteOn && ((NoteOnEvent)note).Velocity > 0)
                KeyDown(scan);
            else if (note.CommandCode == MidiCommandCode.NoteOff || (note.CommandCode == MidiCommandCode.NoteOn && ((NoteOnEvent)note).Velocity == 0))
                KeyUp(scan);
        }
    }


}
