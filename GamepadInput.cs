using System;
using System.Runtime.InteropServices;

namespace GreyEmu
{
    /// <summary>
    /// Zero-dependency Win32 XInput wrapper (supports Xbox / XInput controllers on Port 0).
    /// </summary>
    public sealed class GamepadInput
    {
        private const ushort XINPUT_GAMEPAD_DPAD_UP = 0x0001;
        private const ushort XINPUT_GAMEPAD_DPAD_DOWN = 0x0002;
        private const ushort XINPUT_GAMEPAD_DPAD_LEFT = 0x0004;
        private const ushort XINPUT_GAMEPAD_DPAD_RIGHT = 0x0008;
        private const ushort XINPUT_GAMEPAD_START = 0x0010;
        private const ushort XINPUT_GAMEPAD_BACK = 0x0020;
        private const ushort XINPUT_GAMEPAD_LEFT_THUMB = 0x0040;
        private const ushort XINPUT_GAMEPAD_RIGHT_THUMB = 0x0080;
        private const ushort XINPUT_GAMEPAD_LEFT_SHOULDER = 0x0100;
        private const ushort XINPUT_GAMEPAD_RIGHT_SHOULDER = 0x0200;
        private const ushort XINPUT_GAMEPAD_A = 0x1000;
        private const ushort XINPUT_GAMEPAD_B = 0x2000;
        private const ushort XINPUT_GAMEPAD_X = 0x4000;
        private const ushort XINPUT_GAMEPAD_Y = 0x8000;

        private const short STICK_DEADZONE = 7849;
        private const byte TRIGGER_THRESHOLD = 40;

        [StructLayout(LayoutKind.Sequential)]
        private struct XINPUT_GAMEPAD
        {
            public ushort wButtons;
            public byte bLeftTrigger;
            public byte bRightTrigger;
            public short sThumbLX;
            public short sThumbLY;
            public short sThumbRX;
            public short sThumbRY;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct XINPUT_STATE
        {
            public uint dwPacketNumber;
            public XINPUT_GAMEPAD Gamepad;
        }

        [DllImport("xinput1_4.dll", EntryPoint = "XInputGetState")]
        private static extern uint XInputGetState14(uint dwUserIndex, out XINPUT_STATE pState);

        [DllImport("xinput9_1_0.dll", EntryPoint = "XInputGetState")]
        private static extern uint XInputGetState910(uint dwUserIndex, out XINPUT_STATE pState);

        private XINPUT_GAMEPAD _pad;
        private bool _connected;
        private int _xinputVersion; // 0 = unknown, 14 = 1_4, 9 = 9_1_0, -1 = unavailable

        public bool IsConnected => _connected;

        public void Poll()
        {
            if (_xinputVersion == -1) { _connected = false; return; }

            try
            {
                uint res;
                if (_xinputVersion == 0 || _xinputVersion == 14)
                {
                    res = XInputGetState14(0, out var state);
                    _xinputVersion = 14;
                    _connected = res == 0;
                    _pad = _connected ? state.Gamepad : default;
                    return;
                }
            }
            catch (DllNotFoundException) { _xinputVersion = 9; }
            catch { _connected = false; return; }

            try
            {
                uint res = XInputGetState910(0, out var state);
                _xinputVersion = 9;
                _connected = res == 0;
                _pad = _connected ? state.Gamepad : default;
            }
            catch
            {
                _xinputVersion = -1;
                _connected = false;
            }
        }

        private static short ApplyDeadzone(short value) =>
            Math.Abs((int)value) < STICK_DEADZONE ? (short)0 : value;

        private static short InvertAxis(short value) =>
            value == short.MinValue ? short.MaxValue : (short)-value;

        public bool IsJoypadPressed(uint joypadId)
        {
            if (!_connected) return false;
            ushort b = _pad.wButtons;

            return joypadId switch
            {
                LibretroEngine.JOYPAD_UP => (b & XINPUT_GAMEPAD_DPAD_UP) != 0 || _pad.sThumbLY > 16000,
                LibretroEngine.JOYPAD_DOWN => (b & XINPUT_GAMEPAD_DPAD_DOWN) != 0 || _pad.sThumbLY < -16000,
                LibretroEngine.JOYPAD_LEFT => (b & XINPUT_GAMEPAD_DPAD_LEFT) != 0 || _pad.sThumbLX < -16000,
                LibretroEngine.JOYPAD_RIGHT => (b & XINPUT_GAMEPAD_DPAD_RIGHT) != 0 || _pad.sThumbLX > 16000,
                // Standard RetroPad layout: Xbox A = South (B), Xbox B = East (A), Xbox X = West (Y), Xbox Y = North (X)
                LibretroEngine.JOYPAD_B => (b & XINPUT_GAMEPAD_A) != 0,
                LibretroEngine.JOYPAD_A => (b & XINPUT_GAMEPAD_B) != 0,
                LibretroEngine.JOYPAD_Y => (b & XINPUT_GAMEPAD_X) != 0,
                LibretroEngine.JOYPAD_X => (b & XINPUT_GAMEPAD_Y) != 0,
                LibretroEngine.JOYPAD_L => (b & XINPUT_GAMEPAD_LEFT_SHOULDER) != 0,
                LibretroEngine.JOYPAD_R => (b & XINPUT_GAMEPAD_RIGHT_SHOULDER) != 0,
                LibretroEngine.JOYPAD_L2 => _pad.bLeftTrigger > TRIGGER_THRESHOLD,
                LibretroEngine.JOYPAD_R2 => _pad.bRightTrigger > TRIGGER_THRESHOLD,
                LibretroEngine.JOYPAD_L3 => (b & XINPUT_GAMEPAD_LEFT_THUMB) != 0,
                LibretroEngine.JOYPAD_R3 => (b & XINPUT_GAMEPAD_RIGHT_THUMB) != 0,
                LibretroEngine.JOYPAD_START => (b & XINPUT_GAMEPAD_START) != 0,
                LibretroEngine.JOYPAD_SELECT => (b & XINPUT_GAMEPAD_BACK) != 0,
                _ => false
            };
        }

        public short GetAnalog(uint index, uint axisId)
        {
            if (!_connected) return 0;
            if (index == 0) // Left Stick
                return axisId == 0 ? ApplyDeadzone(_pad.sThumbLX) : InvertAxis(ApplyDeadzone(_pad.sThumbLY));
            if (index == 1) // Right Stick
                return axisId == 0 ? ApplyDeadzone(_pad.sThumbRX) : InvertAxis(ApplyDeadzone(_pad.sThumbRY));
            return 0;
        }
    }
}