// Permission is hereby granted, free of charge, to any person obtaining
// a copy of this software and associated documentation files (the
// "Software"), to deal in the Software without restriction, including
// without limitation the rights to use, copy, modify, merge, publish,
// distribute, sublicense, and/or sell copies of the Software, and to
// permit persons to whom the Software is furnished to do so, subject to
// the following conditions:
//
// The above copyright notice and this permission notice shall be
// included in all copies or substantial portions of the Software.
//
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND,
// EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF
// MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND
// NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT HOLDERS BE
// LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION
// OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION
// WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.
//
// Copyright (c) 2024 The Mono Project
//
// Authors:
//	SDL3 Backend Implementation
//

using System;
using System.Runtime.InteropServices;

namespace System.Windows.Forms.SDL3Internal
{
	internal static class SDL3
	{
		private const string LibName = "SDL3";

		#region Initialization
		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern bool SDL_Init(SDL_InitFlags flags);

		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern void SDL_Quit();

		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern bool SDL_InitSubSystem(SDL_InitFlags flags);

		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern void SDL_QuitSubSystem(SDL_InitFlags flags);
		#endregion

		#region Error Handling
		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern IntPtr SDL_GetError();

		public static string GetError()
		{
			IntPtr ptr = SDL_GetError();
			return ptr != IntPtr.Zero ? Marshal.PtrToStringAnsi(ptr) : string.Empty;
		}

		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern void SDL_ClearError();
		#endregion

		#region Window Management
		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Ansi)]
		public static extern IntPtr SDL_CreateWindow(string title, int w, int h, UInt64 flags);

		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern void SDL_DestroyWindow(IntPtr window);

		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern uint SDL_GetWindowID(IntPtr window);

		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern IntPtr SDL_GetWindowFromID(uint id);

		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Ansi)]
		public static extern bool SDL_SetWindowTitle(IntPtr window, string title);

		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern IntPtr SDL_GetWindowTitle(IntPtr window);

		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern bool SDL_SetWindowPosition(IntPtr window, int x, int y);

		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern bool SDL_GetWindowPosition(IntPtr window, out int x, out int y);

		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern bool SDL_SetWindowSize(IntPtr window, int w, int h);

		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern bool SDL_GetWindowSize(IntPtr window, out int w, out int h);

		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern bool SDL_ShowWindow(IntPtr window);

		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern bool SDL_HideWindow(IntPtr window);

		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern bool SDL_RaiseWindow(IntPtr window);

		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern bool SDL_MaximizeWindow(IntPtr window);

		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern bool SDL_MinimizeWindow(IntPtr window);

		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern bool SDL_RestoreWindow(IntPtr window);

		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern SDL_WindowFlags SDL_GetWindowFlags(IntPtr window);

		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern bool SDL_SetWindowResizable(IntPtr window, bool resizable);

		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern bool SDL_SetWindowBordered(IntPtr window, bool bordered);

		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern bool SDL_SetWindowAlwaysOnTop(IntPtr window, bool on_top);

		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern bool SDL_SetWindowOpacity(IntPtr window, float opacity);

		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern float SDL_GetWindowOpacity(IntPtr window);

		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern bool SDL_SetWindowMinimumSize(IntPtr window, int min_w, int min_h);

		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern bool SDL_SetWindowMaximumSize(IntPtr window, int max_w, int max_h);

		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern bool SDL_SetWindowModal(IntPtr window, bool modal);

		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern bool SDL_SetWindowParent(IntPtr window, IntPtr parent);

		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern IntPtr SDL_GetWindowParent(IntPtr window);

		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern IntPtr SDL_GetWindowSurface(IntPtr window);

		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern bool SDL_UpdateWindowSurface(IntPtr window);

		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern bool SDL_SetWindowFocusable(IntPtr window, bool focusable);
		#endregion

		#region Display
		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern IntPtr SDL_GetDisplays(out int count);

		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern uint SDL_GetPrimaryDisplay();

		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern bool SDL_GetDisplayBounds(uint displayID, out SDL_Rect rect);

		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern bool SDL_GetDisplayUsableBounds(uint displayID, out SDL_Rect rect);

		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern IntPtr SDL_GetCurrentDisplayMode(uint displayID);
		#endregion

		#region Events
		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern bool SDL_PollEvent(out SDL_Event e);

		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern bool SDL_WaitEvent(out SDL_Event e);

		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern bool SDL_WaitEventTimeout(out SDL_Event e, int timeoutMS);

		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern bool SDL_PushEvent(ref SDL_Event e);

		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern bool SDL_PeepEvents(out SDL_Event events, int numevents, SDL_EventAction action, uint minType, uint maxType);

		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern void SDL_PumpEvents();
		#endregion

		#region Keyboard
		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern IntPtr SDL_GetKeyboardState(out int numkeys);

		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern SDL_Keymod SDL_GetModState();

		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern void SDL_SetModState(SDL_Keymod modstate);

		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern IntPtr SDL_GetKeyboardFocus();

		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern SDL_Keycode SDL_GetKeyFromScancode(SDL_Scancode scancode, SDL_Keymod modstate, bool key_event);

		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern SDL_Scancode SDL_GetScancodeFromKey(SDL_Keycode key, out SDL_Keymod modstate);
		#endregion

		#region Mouse
		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern SDL_MouseButtonFlags SDL_GetMouseState(out float x, out float y);

		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern SDL_MouseButtonFlags SDL_GetGlobalMouseState(out float x, out float y);

		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern void SDL_WarpMouseInWindow(IntPtr window, float x, float y);

		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern bool SDL_WarpMouseGlobal(float x, float y);

		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern bool SDL_SetWindowMouseGrab(IntPtr window, bool grabbed);

		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern bool SDL_GetWindowMouseGrab(IntPtr window);

		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern IntPtr SDL_GetMouseFocus();

		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern bool SDL_CaptureMouse(bool enabled);
		#endregion

		#region Cursor
		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern IntPtr SDL_CreateSystemCursor(SDL_SystemCursor id);

		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern IntPtr SDL_CreateCursor(IntPtr data, IntPtr mask, int w, int h, int hot_x, int hot_y);

		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern IntPtr SDL_CreateColorCursor(IntPtr surface, int hot_x, int hot_y);

		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern void SDL_DestroyCursor(IntPtr cursor);

		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern bool SDL_SetCursor(IntPtr cursor);

		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern IntPtr SDL_GetCursor();

		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern IntPtr SDL_GetDefaultCursor();

		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern bool SDL_ShowCursor();

		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern bool SDL_HideCursor();

		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern bool SDL_CursorVisible();
		#endregion

		#region Clipboard
		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Ansi)]
		public static extern bool SDL_SetClipboardText(string text);

		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern IntPtr SDL_GetClipboardText();

		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern bool SDL_HasClipboardText();

		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern bool SDL_ClearClipboardData();
		#endregion

		#region Timer
		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern ulong SDL_GetTicks();

		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern ulong SDL_GetTicksNS();

		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern void SDL_Delay(uint ms);
		#endregion

		#region Surface
		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern IntPtr SDL_CreateSurface(int width, int height, SDL_PixelFormat format);

		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern IntPtr SDL_CreateSurfaceFrom(int width, int height, SDL_PixelFormat format, IntPtr pixels, int pitch);

		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern void SDL_DestroySurface(IntPtr surface);

		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern bool SDL_LockSurface(IntPtr surface);

		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern void SDL_UnlockSurface(IntPtr surface);

		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern bool SDL_BlitSurface(IntPtr src, IntPtr srcrect, IntPtr dst, IntPtr dstrect);

		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern bool SDL_FillSurfaceRect(IntPtr dst, IntPtr rect, uint color);
		#endregion

		#region Memory
		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern void SDL_free(IntPtr mem);
		#endregion

		#region Text Input
		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern bool SDL_StartTextInput(IntPtr window);

		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl)]
		public static extern bool SDL_StopTextInput(IntPtr window);
		#endregion

		#region Message Box
		[DllImport(LibName, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Ansi)]
		public static extern bool SDL_ShowSimpleMessageBox(SDL_MessageBoxFlags flags, string title, string message, IntPtr window);
		#endregion
	}

	#region Enums
	[Flags]
	internal enum SDL_InitFlags : uint
	{
		SDL_INIT_AUDIO = 0x00000010,
		SDL_INIT_VIDEO = 0x00000020,
		SDL_INIT_JOYSTICK = 0x00000200,
		SDL_INIT_HAPTIC = 0x00001000,
		SDL_INIT_GAMEPAD = 0x00002000,
		SDL_INIT_EVENTS = 0x00004000,
		SDL_INIT_SENSOR = 0x00008000,
		SDL_INIT_CAMERA = 0x00010000
	}

	[Flags]
	internal enum SDL_WindowFlags : ulong
	{
		SDL_WINDOW_FULLSCREEN = 0x0000000000000001,
		SDL_WINDOW_OPENGL = 0x0000000000000002,
		SDL_WINDOW_OCCLUDED = 0x0000000000000004,
		SDL_WINDOW_HIDDEN = 0x0000000000000008,
		SDL_WINDOW_BORDERLESS = 0x0000000000000010,
		SDL_WINDOW_RESIZABLE = 0x0000000000000020,
		SDL_WINDOW_MINIMIZED = 0x0000000000000040,
		SDL_WINDOW_MAXIMIZED = 0x0000000000000080,
		SDL_WINDOW_MOUSE_GRABBED = 0x0000000000000100,
		SDL_WINDOW_INPUT_FOCUS = 0x0000000000000200,
		SDL_WINDOW_MOUSE_FOCUS = 0x0000000000000400,
		SDL_WINDOW_EXTERNAL = 0x0000000000000800,
		SDL_WINDOW_MODAL = 0x0000000000001000,
		SDL_WINDOW_HIGH_PIXEL_DENSITY = 0x0000000000002000,
		SDL_WINDOW_MOUSE_CAPTURE = 0x0000000000004000,
		SDL_WINDOW_MOUSE_RELATIVE_MODE = 0x0000000000008000,
		SDL_WINDOW_ALWAYS_ON_TOP = 0x0000000000010000,
		SDL_WINDOW_UTILITY = 0x0000000000020000,
		SDL_WINDOW_TOOLTIP = 0x0000000000040000,
		SDL_WINDOW_POPUP_MENU = 0x0000000000080000,
		SDL_WINDOW_KEYBOARD_GRABBED = 0x0000000000100000,
		SDL_WINDOW_VULKAN = 0x0000000010000000,
		SDL_WINDOW_METAL = 0x0000000020000000,
		SDL_WINDOW_TRANSPARENT = 0x0000000040000000,
		SDL_WINDOW_NOT_FOCUSABLE = 0x0000000080000000
	}

	internal enum SDL_EventType : uint
	{
		SDL_EVENT_FIRST = 0,
		SDL_EVENT_QUIT = 0x100,
		SDL_EVENT_TERMINATING = 0x101,
		SDL_EVENT_LOW_MEMORY = 0x102,
		SDL_EVENT_WILL_ENTER_BACKGROUND = 0x103,
		SDL_EVENT_DID_ENTER_BACKGROUND = 0x104,
		SDL_EVENT_WILL_ENTER_FOREGROUND = 0x105,
		SDL_EVENT_DID_ENTER_FOREGROUND = 0x106,

		// Window events
		SDL_EVENT_WINDOW_FIRST = 0x202,
		SDL_EVENT_WINDOW_SHOWN = 0x202,
		SDL_EVENT_WINDOW_HIDDEN = 0x203,
		SDL_EVENT_WINDOW_EXPOSED = 0x204,
		SDL_EVENT_WINDOW_MOVED = 0x205,
		SDL_EVENT_WINDOW_RESIZED = 0x206,
		SDL_EVENT_WINDOW_PIXEL_SIZE_CHANGED = 0x207,
		SDL_EVENT_WINDOW_METAL_VIEW_RESIZED = 0x208,
		SDL_EVENT_WINDOW_MINIMIZED = 0x209,
		SDL_EVENT_WINDOW_MAXIMIZED = 0x20A,
		SDL_EVENT_WINDOW_RESTORED = 0x20B,
		SDL_EVENT_WINDOW_MOUSE_ENTER = 0x20C,
		SDL_EVENT_WINDOW_MOUSE_LEAVE = 0x20D,
		SDL_EVENT_WINDOW_FOCUS_GAINED = 0x20E,
		SDL_EVENT_WINDOW_FOCUS_LOST = 0x20F,
		SDL_EVENT_WINDOW_CLOSE_REQUESTED = 0x210,
		SDL_EVENT_WINDOW_HIT_TEST = 0x211,
		SDL_EVENT_WINDOW_ICCPROF_CHANGED = 0x212,
		SDL_EVENT_WINDOW_DISPLAY_CHANGED = 0x213,
		SDL_EVENT_WINDOW_DISPLAY_SCALE_CHANGED = 0x214,
		SDL_EVENT_WINDOW_SAFE_AREA_CHANGED = 0x215,
		SDL_EVENT_WINDOW_OCCLUDED = 0x216,
		SDL_EVENT_WINDOW_ENTER_FULLSCREEN = 0x217,
		SDL_EVENT_WINDOW_LEAVE_FULLSCREEN = 0x218,
		SDL_EVENT_WINDOW_DESTROYED = 0x219,
		SDL_EVENT_WINDOW_HDR_STATE_CHANGED = 0x21A,
		SDL_EVENT_WINDOW_LAST = 0x21A,

		// Keyboard events
		SDL_EVENT_KEY_DOWN = 0x300,
		SDL_EVENT_KEY_UP = 0x301,
		SDL_EVENT_TEXT_EDITING = 0x302,
		SDL_EVENT_TEXT_INPUT = 0x303,
		SDL_EVENT_KEYMAP_CHANGED = 0x304,
		SDL_EVENT_KEYBOARD_ADDED = 0x305,
		SDL_EVENT_KEYBOARD_REMOVED = 0x306,
		SDL_EVENT_TEXT_EDITING_CANDIDATES = 0x307,

		// Mouse events
		SDL_EVENT_MOUSE_MOTION = 0x400,
		SDL_EVENT_MOUSE_BUTTON_DOWN = 0x401,
		SDL_EVENT_MOUSE_BUTTON_UP = 0x402,
		SDL_EVENT_MOUSE_WHEEL = 0x403,
		SDL_EVENT_MOUSE_ADDED = 0x404,
		SDL_EVENT_MOUSE_REMOVED = 0x405,

		// User events
		SDL_EVENT_USER = 0x8000
	}

	internal enum SDL_EventAction
	{
		SDL_ADDEVENT,
		SDL_PEEKEVENT,
		SDL_GETEVENT
	}

	internal enum SDL_SystemCursor
	{
		SDL_SYSTEM_CURSOR_DEFAULT,
		SDL_SYSTEM_CURSOR_TEXT,
		SDL_SYSTEM_CURSOR_WAIT,
		SDL_SYSTEM_CURSOR_CROSSHAIR,
		SDL_SYSTEM_CURSOR_PROGRESS,
		SDL_SYSTEM_CURSOR_NWSE_RESIZE,
		SDL_SYSTEM_CURSOR_NESW_RESIZE,
		SDL_SYSTEM_CURSOR_EW_RESIZE,
		SDL_SYSTEM_CURSOR_NS_RESIZE,
		SDL_SYSTEM_CURSOR_MOVE,
		SDL_SYSTEM_CURSOR_NOT_ALLOWED,
		SDL_SYSTEM_CURSOR_POINTER,
		SDL_SYSTEM_CURSOR_NW_RESIZE,
		SDL_SYSTEM_CURSOR_N_RESIZE,
		SDL_SYSTEM_CURSOR_NE_RESIZE,
		SDL_SYSTEM_CURSOR_E_RESIZE,
		SDL_SYSTEM_CURSOR_SE_RESIZE,
		SDL_SYSTEM_CURSOR_S_RESIZE,
		SDL_SYSTEM_CURSOR_SW_RESIZE,
		SDL_SYSTEM_CURSOR_W_RESIZE,
		SDL_SYSTEM_CURSOR_COUNT
	}

	[Flags]
	internal enum SDL_Keymod : ushort
	{
		SDL_KMOD_NONE = 0x0000,
		SDL_KMOD_LSHIFT = 0x0001,
		SDL_KMOD_RSHIFT = 0x0002,
		SDL_KMOD_LEVEL5 = 0x0004,
		SDL_KMOD_LCTRL = 0x0040,
		SDL_KMOD_RCTRL = 0x0080,
		SDL_KMOD_LALT = 0x0100,
		SDL_KMOD_RALT = 0x0200,
		SDL_KMOD_LGUI = 0x0400,
		SDL_KMOD_RGUI = 0x0800,
		SDL_KMOD_NUM = 0x1000,
		SDL_KMOD_CAPS = 0x2000,
		SDL_KMOD_MODE = 0x4000,
		SDL_KMOD_SCROLL = 0x8000,
		SDL_KMOD_CTRL = SDL_KMOD_LCTRL | SDL_KMOD_RCTRL,
		SDL_KMOD_SHIFT = SDL_KMOD_LSHIFT | SDL_KMOD_RSHIFT,
		SDL_KMOD_ALT = SDL_KMOD_LALT | SDL_KMOD_RALT,
		SDL_KMOD_GUI = SDL_KMOD_LGUI | SDL_KMOD_RGUI
	}

	[Flags]
	internal enum SDL_MouseButtonFlags : uint
	{
		SDL_BUTTON_LMASK = 1 << 0,
		SDL_BUTTON_MMASK = 1 << 1,
		SDL_BUTTON_RMASK = 1 << 2,
		SDL_BUTTON_X1MASK = 1 << 3,
		SDL_BUTTON_X2MASK = 1 << 4
	}

	internal enum SDL_MessageBoxFlags : uint
	{
		SDL_MESSAGEBOX_ERROR = 0x00000010,
		SDL_MESSAGEBOX_WARNING = 0x00000020,
		SDL_MESSAGEBOX_INFORMATION = 0x00000040,
		SDL_MESSAGEBOX_BUTTONS_LEFT_TO_RIGHT = 0x00000080,
		SDL_MESSAGEBOX_BUTTONS_RIGHT_TO_LEFT = 0x00000100
	}

	internal enum SDL_PixelFormat : uint
	{
		SDL_PIXELFORMAT_UNKNOWN = 0,
		SDL_PIXELFORMAT_ARGB8888 = 0x16362004,
		SDL_PIXELFORMAT_RGBA8888 = 0x16462004,
		SDL_PIXELFORMAT_ABGR8888 = 0x16762004,
		SDL_PIXELFORMAT_BGRA8888 = 0x16862004,
		SDL_PIXELFORMAT_RGB24 = 0x17101803,
		SDL_PIXELFORMAT_BGR24 = 0x17401803
	}
	#endregion

	#region Scancode Enum
	internal enum SDL_Scancode
	{
		SDL_SCANCODE_UNKNOWN = 0,
		SDL_SCANCODE_A = 4,
		SDL_SCANCODE_B = 5,
		SDL_SCANCODE_C = 6,
		SDL_SCANCODE_D = 7,
		SDL_SCANCODE_E = 8,
		SDL_SCANCODE_F = 9,
		SDL_SCANCODE_G = 10,
		SDL_SCANCODE_H = 11,
		SDL_SCANCODE_I = 12,
		SDL_SCANCODE_J = 13,
		SDL_SCANCODE_K = 14,
		SDL_SCANCODE_L = 15,
		SDL_SCANCODE_M = 16,
		SDL_SCANCODE_N = 17,
		SDL_SCANCODE_O = 18,
		SDL_SCANCODE_P = 19,
		SDL_SCANCODE_Q = 20,
		SDL_SCANCODE_R = 21,
		SDL_SCANCODE_S = 22,
		SDL_SCANCODE_T = 23,
		SDL_SCANCODE_U = 24,
		SDL_SCANCODE_V = 25,
		SDL_SCANCODE_W = 26,
		SDL_SCANCODE_X = 27,
		SDL_SCANCODE_Y = 28,
		SDL_SCANCODE_Z = 29,
		SDL_SCANCODE_1 = 30,
		SDL_SCANCODE_2 = 31,
		SDL_SCANCODE_3 = 32,
		SDL_SCANCODE_4 = 33,
		SDL_SCANCODE_5 = 34,
		SDL_SCANCODE_6 = 35,
		SDL_SCANCODE_7 = 36,
		SDL_SCANCODE_8 = 37,
		SDL_SCANCODE_9 = 38,
		SDL_SCANCODE_0 = 39,
		SDL_SCANCODE_RETURN = 40,
		SDL_SCANCODE_ESCAPE = 41,
		SDL_SCANCODE_BACKSPACE = 42,
		SDL_SCANCODE_TAB = 43,
		SDL_SCANCODE_SPACE = 44,
		SDL_SCANCODE_MINUS = 45,
		SDL_SCANCODE_EQUALS = 46,
		SDL_SCANCODE_LEFTBRACKET = 47,
		SDL_SCANCODE_RIGHTBRACKET = 48,
		SDL_SCANCODE_BACKSLASH = 49,
		SDL_SCANCODE_SEMICOLON = 51,
		SDL_SCANCODE_APOSTROPHE = 52,
		SDL_SCANCODE_GRAVE = 53,
		SDL_SCANCODE_COMMA = 54,
		SDL_SCANCODE_PERIOD = 55,
		SDL_SCANCODE_SLASH = 56,
		SDL_SCANCODE_CAPSLOCK = 57,
		SDL_SCANCODE_F1 = 58,
		SDL_SCANCODE_F2 = 59,
		SDL_SCANCODE_F3 = 60,
		SDL_SCANCODE_F4 = 61,
		SDL_SCANCODE_F5 = 62,
		SDL_SCANCODE_F6 = 63,
		SDL_SCANCODE_F7 = 64,
		SDL_SCANCODE_F8 = 65,
		SDL_SCANCODE_F9 = 66,
		SDL_SCANCODE_F10 = 67,
		SDL_SCANCODE_F11 = 68,
		SDL_SCANCODE_F12 = 69,
		SDL_SCANCODE_PRINTSCREEN = 70,
		SDL_SCANCODE_SCROLLLOCK = 71,
		SDL_SCANCODE_PAUSE = 72,
		SDL_SCANCODE_INSERT = 73,
		SDL_SCANCODE_HOME = 74,
		SDL_SCANCODE_PAGEUP = 75,
		SDL_SCANCODE_DELETE = 76,
		SDL_SCANCODE_END = 77,
		SDL_SCANCODE_PAGEDOWN = 78,
		SDL_SCANCODE_RIGHT = 79,
		SDL_SCANCODE_LEFT = 80,
		SDL_SCANCODE_DOWN = 81,
		SDL_SCANCODE_UP = 82,
		SDL_SCANCODE_NUMLOCKCLEAR = 83,
		SDL_SCANCODE_KP_DIVIDE = 84,
		SDL_SCANCODE_KP_MULTIPLY = 85,
		SDL_SCANCODE_KP_MINUS = 86,
		SDL_SCANCODE_KP_PLUS = 87,
		SDL_SCANCODE_KP_ENTER = 88,
		SDL_SCANCODE_KP_1 = 89,
		SDL_SCANCODE_KP_2 = 90,
		SDL_SCANCODE_KP_3 = 91,
		SDL_SCANCODE_KP_4 = 92,
		SDL_SCANCODE_KP_5 = 93,
		SDL_SCANCODE_KP_6 = 94,
		SDL_SCANCODE_KP_7 = 95,
		SDL_SCANCODE_KP_8 = 96,
		SDL_SCANCODE_KP_9 = 97,
		SDL_SCANCODE_KP_0 = 98,
		SDL_SCANCODE_KP_PERIOD = 99,
		SDL_SCANCODE_LCTRL = 224,
		SDL_SCANCODE_LSHIFT = 225,
		SDL_SCANCODE_LALT = 226,
		SDL_SCANCODE_LGUI = 227,
		SDL_SCANCODE_RCTRL = 228,
		SDL_SCANCODE_RSHIFT = 229,
		SDL_SCANCODE_RALT = 230,
		SDL_SCANCODE_RGUI = 231,
		SDL_SCANCODE_COUNT = 512
	}
	#endregion

	#region Keycode Enum
	internal enum SDL_Keycode : uint
	{
		SDLK_UNKNOWN = 0,
		SDLK_RETURN = '\r',
		SDLK_ESCAPE = 0x1B,
		SDLK_BACKSPACE = '\b',
		SDLK_TAB = '\t',
		SDLK_SPACE = ' ',
		SDLK_DELETE = 0x7F,
		SDLK_A = 'a',
		SDLK_B = 'b',
		SDLK_C = 'c',
		SDLK_D = 'd',
		SDLK_E = 'e',
		SDLK_F = 'f',
		SDLK_G = 'g',
		SDLK_H = 'h',
		SDLK_I = 'i',
		SDLK_J = 'j',
		SDLK_K = 'k',
		SDLK_L = 'l',
		SDLK_M = 'm',
		SDLK_N = 'n',
		SDLK_O = 'o',
		SDLK_P = 'p',
		SDLK_Q = 'q',
		SDLK_R = 'r',
		SDLK_S = 's',
		SDLK_T = 't',
		SDLK_U = 'u',
		SDLK_V = 'v',
		SDLK_W = 'w',
		SDLK_X = 'x',
		SDLK_Y = 'y',
		SDLK_Z = 'z',
		SDLK_0 = '0',
		SDLK_1 = '1',
		SDLK_2 = '2',
		SDLK_3 = '3',
		SDLK_4 = '4',
		SDLK_5 = '5',
		SDLK_6 = '6',
		SDLK_7 = '7',
		SDLK_8 = '8',
		SDLK_9 = '9'
	}
	#endregion

	#region Structs
	[StructLayout(LayoutKind.Sequential)]
	internal struct SDL_Rect
	{
		public int x, y, w, h;
	}

	[StructLayout(LayoutKind.Sequential)]
	internal struct SDL_FRect
	{
		public float x, y, w, h;
	}

	[StructLayout(LayoutKind.Sequential)]
	internal struct SDL_Point
	{
		public int x, y;
	}

	[StructLayout(LayoutKind.Sequential)]
	internal struct SDL_Surface
	{
		public uint flags;
		public SDL_PixelFormat format;
		public int w, h;
		public int pitch;
		public IntPtr pixels;
		public int refcount;
		public IntPtr reserved;
	}

	[StructLayout(LayoutKind.Explicit, Size = 128)]
	internal struct SDL_Event
	{
		[FieldOffset(0)] public SDL_EventType type;
		[FieldOffset(0)] public SDL_CommonEvent common;
		[FieldOffset(0)] public SDL_WindowEvent window;
		[FieldOffset(0)] public SDL_KeyboardEvent key;
		[FieldOffset(0)] public SDL_TextInputEvent text;
		[FieldOffset(0)] public SDL_MouseMotionEvent motion;
		[FieldOffset(0)] public SDL_MouseButtonEvent button;
		[FieldOffset(0)] public SDL_MouseWheelEvent wheel;
		[FieldOffset(0)] public SDL_QuitEvent quit;
		[FieldOffset(0)] public SDL_UserEvent user;
	}

	[StructLayout(LayoutKind.Sequential)]
	internal struct SDL_CommonEvent
	{
		public SDL_EventType type;
		public uint reserved;
		public ulong timestamp;
	}

	[StructLayout(LayoutKind.Sequential)]
	internal struct SDL_WindowEvent
	{
		public SDL_EventType type;
		public uint reserved;
		public ulong timestamp;
		public uint windowID;
		public int data1;
		public int data2;
	}

	[StructLayout(LayoutKind.Sequential)]
	internal struct SDL_KeyboardEvent
	{
		public SDL_EventType type;
		public uint reserved;
		public ulong timestamp;
		public uint windowID;
		public uint which;
		public SDL_Scancode scancode;
		public SDL_Keycode key;
		public SDL_Keymod mod;
		public ushort raw;
		public byte down;
		public byte repeat;
	}

	[StructLayout(LayoutKind.Sequential)]
	internal unsafe struct SDL_TextInputEvent
	{
		public SDL_EventType type;
		public uint reserved;
		public ulong timestamp;
		public uint windowID;
		public IntPtr text;
	}

	[StructLayout(LayoutKind.Sequential)]
	internal struct SDL_MouseMotionEvent
	{
		public SDL_EventType type;
		public uint reserved;
		public ulong timestamp;
		public uint windowID;
		public uint which;
		public SDL_MouseButtonFlags state;
		public float x;
		public float y;
		public float xrel;
		public float yrel;
	}

	[StructLayout(LayoutKind.Sequential)]
	internal struct SDL_MouseButtonEvent
	{
		public SDL_EventType type;
		public uint reserved;
		public ulong timestamp;
		public uint windowID;
		public uint which;
		public byte button;
		public byte down;
		public byte clicks;
		public byte padding;
		public float x;
		public float y;
	}

	[StructLayout(LayoutKind.Sequential)]
	internal struct SDL_MouseWheelEvent
	{
		public SDL_EventType type;
		public uint reserved;
		public ulong timestamp;
		public uint windowID;
		public uint which;
		public float x;
		public float y;
		public int direction;
		public float mouse_x;
		public float mouse_y;
	}

	[StructLayout(LayoutKind.Sequential)]
	internal struct SDL_QuitEvent
	{
		public SDL_EventType type;
		public uint reserved;
		public ulong timestamp;
	}

	[StructLayout(LayoutKind.Sequential)]
	internal struct SDL_UserEvent
	{
		public SDL_EventType type;
		public uint reserved;
		public ulong timestamp;
		public uint windowID;
		public int code;
		public IntPtr data1;
		public IntPtr data2;
	}

	[StructLayout(LayoutKind.Sequential)]
	internal struct SDL_DisplayMode
	{
		public uint displayID;
		public SDL_PixelFormat format;
		public int w;
		public int h;
		public float pixel_density;
		public float refresh_rate;
		public int refresh_rate_numerator;
		public int refresh_rate_denominator;
		public IntPtr @internal;
	}
	#endregion
}
