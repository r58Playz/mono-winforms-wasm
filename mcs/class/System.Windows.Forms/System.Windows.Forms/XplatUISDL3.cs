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
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms.SDL3Internal;

namespace System.Windows.Forms
{
	internal class XplatUISDL3 : XplatUIDriver
	{
		#region Local Variables
		private static volatile XplatUISDL3 Instance;
		private static int RefCount;
		private static object lockobj = new object();
		private static bool themes_enabled;

		// Window management
		private static Dictionary<uint, Hwnd> windowIdToHwnd = new Dictionary<uint, Hwnd>();
		private static Dictionary<IntPtr, uint> hwndToWindowId = new Dictionary<IntPtr, uint>();
		private static IntPtr FosterParent;
		
		// Virtual window handle generation (for child windows without SDL windows)
		private static int virtualHandleCounter = 0x10000000; // Start at a high number to avoid conflicts

		// Focus tracking
		private static IntPtr ActiveWindow;
		private static IntPtr FocusWindow;

		// Modality support
		private static Stack ModalWindows = new Stack();

		// Cursor state
		private static IntPtr LastCursorWindow;
		private static IntPtr LastCursorHandle;
		private static IntPtr OverrideCursorHandle;
		private static Dictionary<StdCursor, IntPtr> stdCursors = new Dictionary<StdCursor, IntPtr>();

		// Caret
		private static CaretStruct Caret;

		// Mouse state
		private static Point mousePosition;
		private static MouseButtons mouseButtons;
		private static IntPtr grabbedWindow;

		// Keyboard state
		private static Keys modifierKeys;

		// Message queue
		private static Queue<MSG> messageQueue = new Queue<MSG>();
		private static ArrayList timerList = new ArrayList();

		// Display info
		private static Size displaySize;
		private static Rectangle workingArea;

		// Clipboard
		private static int clipboardSerial;
		private static object clipboardData;

		// Idle event
		private bool idle;
		internal override event EventHandler Idle;
		#endregion

		#region Caret Struct
		private struct CaretStruct
		{
			public Timer Timer;
			public IntPtr Hwnd;
			public int X;
			public int Y;
			public int Width;
			public int Height;
			public bool On;
			public bool Visible;
			public bool Paused;
		}
		#endregion

		#region Constructor
		private XplatUISDL3()
		{
			// Initialize SDL3
			if (!SDL3.SDL_Init(SDL_InitFlags.SDL_INIT_VIDEO | SDL_InitFlags.SDL_INIT_EVENTS))
			{
				throw new Exception("Failed to initialize SDL3: " + SDL3.GetError());
			}

			// Get display info
			uint primaryDisplay = SDL3.SDL_GetPrimaryDisplay();
			if (SDL3.SDL_GetDisplayBounds(primaryDisplay, out SDL_Rect bounds))
			{
				displaySize = new Size(bounds.w, bounds.h);
			}
			else
			{
				displaySize = new Size(1920, 1080);
			}

			if (SDL3.SDL_GetDisplayUsableBounds(primaryDisplay, out SDL_Rect usable))
			{
				workingArea = new Rectangle(usable.x, usable.y, usable.w, usable.h);
			}
			else
			{
				workingArea = new Rectangle(0, 0, displaySize.Width, displaySize.Height);
			}

			// Create a hidden foster parent window for orphaned windows
			IntPtr fosterWindow = IntPtr.Zero; //SDL3.SDL_CreateWindow("MWF Foster Parent", 1, 1, (ulong)SDL_WindowFlags.SDL_WINDOW_HIDDEN);
			if (fosterWindow != IntPtr.Zero)
			{
				Hwnd hwnd = new Hwnd();
				hwnd.WholeWindow = fosterWindow;
				hwnd.ClientWindow = fosterWindow;
				uint id = SDL3.SDL_GetWindowID(fosterWindow);
				hwndToWindowId[hwnd.Handle] = id;
				windowIdToHwnd[id] = hwnd;
				FosterParent = hwnd.Handle;
			}
			else
			{
				Console.Error.WriteLine("SDL3: Failed to create foster parent window: " + SDL3.GetError());
				// Create a dummy foster parent handle so initialization can proceed
				Hwnd hwnd = new Hwnd();
				hwnd.WholeWindow = (IntPtr)1;
				hwnd.ClientWindow = (IntPtr)1;
				FosterParent = hwnd.Handle;
			}

			// Initialize caret timer
			Caret.Timer = new Timer();
			Caret.Timer.Interval = 500;
			Caret.Timer.Tick += CaretCallback;

			// Initialize system cursors
			InitializeSystemCursors();
		}

		~XplatUISDL3()
		{
			SDL3.SDL_Quit();
		}
		#endregion

		#region Singleton
		public static XplatUISDL3 GetInstance()
		{
			lock (lockobj)
			{
				if (Instance == null)
				{
					Instance = new XplatUISDL3();
				}
				RefCount++;
			}
			return Instance;
		}

		public int Reference
		{
			get { return RefCount; }
		}
		#endregion

		#region Private Methods
		private void InitializeSystemCursors()
		{
			stdCursors[StdCursor.Default] = SDL3.SDL_CreateSystemCursor(SDL_SystemCursor.SDL_SYSTEM_CURSOR_DEFAULT);
			stdCursors[StdCursor.AppStarting] = SDL3.SDL_CreateSystemCursor(SDL_SystemCursor.SDL_SYSTEM_CURSOR_PROGRESS);
			stdCursors[StdCursor.Arrow] = SDL3.SDL_CreateSystemCursor(SDL_SystemCursor.SDL_SYSTEM_CURSOR_DEFAULT);
			stdCursors[StdCursor.Cross] = SDL3.SDL_CreateSystemCursor(SDL_SystemCursor.SDL_SYSTEM_CURSOR_CROSSHAIR);
			stdCursors[StdCursor.Hand] = SDL3.SDL_CreateSystemCursor(SDL_SystemCursor.SDL_SYSTEM_CURSOR_POINTER);
			stdCursors[StdCursor.Help] = SDL3.SDL_CreateSystemCursor(SDL_SystemCursor.SDL_SYSTEM_CURSOR_DEFAULT);
			stdCursors[StdCursor.HSplit] = SDL3.SDL_CreateSystemCursor(SDL_SystemCursor.SDL_SYSTEM_CURSOR_NS_RESIZE);
			stdCursors[StdCursor.IBeam] = SDL3.SDL_CreateSystemCursor(SDL_SystemCursor.SDL_SYSTEM_CURSOR_TEXT);
			stdCursors[StdCursor.No] = SDL3.SDL_CreateSystemCursor(SDL_SystemCursor.SDL_SYSTEM_CURSOR_NOT_ALLOWED);
			stdCursors[StdCursor.NoMove2D] = SDL3.SDL_CreateSystemCursor(SDL_SystemCursor.SDL_SYSTEM_CURSOR_MOVE);
			stdCursors[StdCursor.NoMoveHoriz] = SDL3.SDL_CreateSystemCursor(SDL_SystemCursor.SDL_SYSTEM_CURSOR_EW_RESIZE);
			stdCursors[StdCursor.NoMoveVert] = SDL3.SDL_CreateSystemCursor(SDL_SystemCursor.SDL_SYSTEM_CURSOR_NS_RESIZE);
			stdCursors[StdCursor.PanEast] = SDL3.SDL_CreateSystemCursor(SDL_SystemCursor.SDL_SYSTEM_CURSOR_E_RESIZE);
			stdCursors[StdCursor.PanNE] = SDL3.SDL_CreateSystemCursor(SDL_SystemCursor.SDL_SYSTEM_CURSOR_NE_RESIZE);
			stdCursors[StdCursor.PanNorth] = SDL3.SDL_CreateSystemCursor(SDL_SystemCursor.SDL_SYSTEM_CURSOR_N_RESIZE);
			stdCursors[StdCursor.PanNW] = SDL3.SDL_CreateSystemCursor(SDL_SystemCursor.SDL_SYSTEM_CURSOR_NW_RESIZE);
			stdCursors[StdCursor.PanSE] = SDL3.SDL_CreateSystemCursor(SDL_SystemCursor.SDL_SYSTEM_CURSOR_SE_RESIZE);
			stdCursors[StdCursor.PanSouth] = SDL3.SDL_CreateSystemCursor(SDL_SystemCursor.SDL_SYSTEM_CURSOR_S_RESIZE);
			stdCursors[StdCursor.PanSW] = SDL3.SDL_CreateSystemCursor(SDL_SystemCursor.SDL_SYSTEM_CURSOR_SW_RESIZE);
			stdCursors[StdCursor.PanWest] = SDL3.SDL_CreateSystemCursor(SDL_SystemCursor.SDL_SYSTEM_CURSOR_W_RESIZE);
			stdCursors[StdCursor.SizeAll] = SDL3.SDL_CreateSystemCursor(SDL_SystemCursor.SDL_SYSTEM_CURSOR_MOVE);
			stdCursors[StdCursor.SizeNESW] = SDL3.SDL_CreateSystemCursor(SDL_SystemCursor.SDL_SYSTEM_CURSOR_NESW_RESIZE);
			stdCursors[StdCursor.SizeNS] = SDL3.SDL_CreateSystemCursor(SDL_SystemCursor.SDL_SYSTEM_CURSOR_NS_RESIZE);
			stdCursors[StdCursor.SizeNWSE] = SDL3.SDL_CreateSystemCursor(SDL_SystemCursor.SDL_SYSTEM_CURSOR_NWSE_RESIZE);
			stdCursors[StdCursor.SizeWE] = SDL3.SDL_CreateSystemCursor(SDL_SystemCursor.SDL_SYSTEM_CURSOR_EW_RESIZE);
			stdCursors[StdCursor.UpArrow] = SDL3.SDL_CreateSystemCursor(SDL_SystemCursor.SDL_SYSTEM_CURSOR_N_RESIZE);
			stdCursors[StdCursor.VSplit] = SDL3.SDL_CreateSystemCursor(SDL_SystemCursor.SDL_SYSTEM_CURSOR_EW_RESIZE);
			stdCursors[StdCursor.WaitCursor] = SDL3.SDL_CreateSystemCursor(SDL_SystemCursor.SDL_SYSTEM_CURSOR_WAIT);
		}

		private IntPtr GetSDLWindow(IntPtr handle)
		{
			Hwnd hwnd = Hwnd.ObjectFromHandle(handle);
			if (hwnd != null && hwnd.whole_window != IntPtr.Zero)
				return hwnd.whole_window;
			return IntPtr.Zero;
		}

		private Hwnd GetHwndFromWindowId(uint windowId)
		{
			if (windowIdToHwnd.TryGetValue(windowId, out Hwnd hwnd))
				return hwnd;
			return null;
		}

		private void RegisterWindow(Hwnd hwnd, IntPtr sdlWindow)
		{
			uint id = SDL3.SDL_GetWindowID(sdlWindow);
			windowIdToHwnd[id] = hwnd;
			hwndToWindowId[hwnd.Handle] = id;
		}

		private void UnregisterWindow(Hwnd hwnd)
		{
			if (hwndToWindowId.TryGetValue(hwnd.Handle, out uint id))
			{
				windowIdToHwnd.Remove(id);
				hwndToWindowId.Remove(hwnd.Handle);
			}
		}

		// Hit-test: find the deepest visible virtual child at the given position
		// relative to the top-level window. Returns the child hwnd.
		// outX/outY are the coordinates relative to the returned child.
		private Hwnd HitTestVirtualChildren(Hwnd topLevel, int x, int y, out int outX, out int outY)
		{
			Hwnd result = HitTestRecursive(topLevel, x, y, 0, 0);
			if (result == topLevel)
			{
				outX = x;
				outY = y;
			}
			else
			{
				// Compute absolute position of result by walking up parent chain
				int absX = 0, absY = 0;
				Hwnd walk = result;
				while (walk != null && walk != topLevel)
				{
					absX += walk.x;
					absY += walk.y;
					walk = walk.parent;
				}
				outX = x - absX;
				outY = y - absY;
			}
			return result;
		}

		private Hwnd HitTestRecursive(Hwnd parent, int x, int y, int parentAbsX, int parentAbsY)
		{
			if (parent.children == null)
				return parent;

			// Iterate children in Z-order (last child = top = check first)
			for (int i = parent.children.Count - 1; i >= 0; i--)
			{
				Hwnd child = (Hwnd)parent.children[i];
				if (!child.visible || child.whole_window == IntPtr.Zero)
					continue;

				int childAbsX = parentAbsX + child.x;
				int childAbsY = parentAbsY + child.y;

				if (x >= childAbsX && x < childAbsX + child.width &&
				    y >= childAbsY && y < childAbsY + child.height)
				{
					// Recurse to find deepest child
					return HitTestRecursive(child, x, y, childAbsX, childAbsY);
				}
			}

			return parent;
		}

		private void CaretCallback(object sender, EventArgs e)
		{
			if (Caret.Paused)
				return;

			Caret.On = !Caret.On;

			if (Caret.Hwnd != IntPtr.Zero && Caret.Visible)
			{
				// Use Invalidate instead of posting WM_PAINT directly.
				// Invalidate coalesces repaints via expose_pending flag,
				// preventing excessive WM_PAINT messages from caret blink.
				Invalidate(Caret.Hwnd, new Rectangle(Caret.X, Caret.Y, Caret.Width, Caret.Height), false);
			}
		}

		private void PostQuitMessage()
		{
			MSG msg = new MSG();
			msg.message = Msg.WM_QUIT;
			msg.hwnd = IntPtr.Zero;
			msg.wParam = IntPtr.Zero;
			msg.lParam = IntPtr.Zero;
			lock (messageQueue)
			{
				messageQueue.Enqueue(msg);
			}
		}

		private Keys ModifiersFromSDL(SDL_Keymod mod)
		{
			Keys keys = Keys.None;
			if ((mod & SDL_Keymod.SDL_KMOD_SHIFT) != 0)
				keys |= Keys.Shift;
			if ((mod & SDL_Keymod.SDL_KMOD_CTRL) != 0)
				keys |= Keys.Control;
			if ((mod & SDL_Keymod.SDL_KMOD_ALT) != 0)
				keys |= Keys.Alt;
			return keys;
		}

		private Keys KeyFromSDL(SDL_Scancode scancode, SDL_Keymod mod)
		{
			Keys key = Keys.None;

			switch (scancode)
			{
				case SDL_Scancode.SDL_SCANCODE_A: key = Keys.A; break;
				case SDL_Scancode.SDL_SCANCODE_B: key = Keys.B; break;
				case SDL_Scancode.SDL_SCANCODE_C: key = Keys.C; break;
				case SDL_Scancode.SDL_SCANCODE_D: key = Keys.D; break;
				case SDL_Scancode.SDL_SCANCODE_E: key = Keys.E; break;
				case SDL_Scancode.SDL_SCANCODE_F: key = Keys.F; break;
				case SDL_Scancode.SDL_SCANCODE_G: key = Keys.G; break;
				case SDL_Scancode.SDL_SCANCODE_H: key = Keys.H; break;
				case SDL_Scancode.SDL_SCANCODE_I: key = Keys.I; break;
				case SDL_Scancode.SDL_SCANCODE_J: key = Keys.J; break;
				case SDL_Scancode.SDL_SCANCODE_K: key = Keys.K; break;
				case SDL_Scancode.SDL_SCANCODE_L: key = Keys.L; break;
				case SDL_Scancode.SDL_SCANCODE_M: key = Keys.M; break;
				case SDL_Scancode.SDL_SCANCODE_N: key = Keys.N; break;
				case SDL_Scancode.SDL_SCANCODE_O: key = Keys.O; break;
				case SDL_Scancode.SDL_SCANCODE_P: key = Keys.P; break;
				case SDL_Scancode.SDL_SCANCODE_Q: key = Keys.Q; break;
				case SDL_Scancode.SDL_SCANCODE_R: key = Keys.R; break;
				case SDL_Scancode.SDL_SCANCODE_S: key = Keys.S; break;
				case SDL_Scancode.SDL_SCANCODE_T: key = Keys.T; break;
				case SDL_Scancode.SDL_SCANCODE_U: key = Keys.U; break;
				case SDL_Scancode.SDL_SCANCODE_V: key = Keys.V; break;
				case SDL_Scancode.SDL_SCANCODE_W: key = Keys.W; break;
				case SDL_Scancode.SDL_SCANCODE_X: key = Keys.X; break;
				case SDL_Scancode.SDL_SCANCODE_Y: key = Keys.Y; break;
				case SDL_Scancode.SDL_SCANCODE_Z: key = Keys.Z; break;
				case SDL_Scancode.SDL_SCANCODE_0: key = Keys.D0; break;
				case SDL_Scancode.SDL_SCANCODE_1: key = Keys.D1; break;
				case SDL_Scancode.SDL_SCANCODE_2: key = Keys.D2; break;
				case SDL_Scancode.SDL_SCANCODE_3: key = Keys.D3; break;
				case SDL_Scancode.SDL_SCANCODE_4: key = Keys.D4; break;
				case SDL_Scancode.SDL_SCANCODE_5: key = Keys.D5; break;
				case SDL_Scancode.SDL_SCANCODE_6: key = Keys.D6; break;
				case SDL_Scancode.SDL_SCANCODE_7: key = Keys.D7; break;
				case SDL_Scancode.SDL_SCANCODE_8: key = Keys.D8; break;
				case SDL_Scancode.SDL_SCANCODE_9: key = Keys.D9; break;
				case SDL_Scancode.SDL_SCANCODE_F1: key = Keys.F1; break;
				case SDL_Scancode.SDL_SCANCODE_F2: key = Keys.F2; break;
				case SDL_Scancode.SDL_SCANCODE_F3: key = Keys.F3; break;
				case SDL_Scancode.SDL_SCANCODE_F4: key = Keys.F4; break;
				case SDL_Scancode.SDL_SCANCODE_F5: key = Keys.F5; break;
				case SDL_Scancode.SDL_SCANCODE_F6: key = Keys.F6; break;
				case SDL_Scancode.SDL_SCANCODE_F7: key = Keys.F7; break;
				case SDL_Scancode.SDL_SCANCODE_F8: key = Keys.F8; break;
				case SDL_Scancode.SDL_SCANCODE_F9: key = Keys.F9; break;
				case SDL_Scancode.SDL_SCANCODE_F10: key = Keys.F10; break;
				case SDL_Scancode.SDL_SCANCODE_F11: key = Keys.F11; break;
				case SDL_Scancode.SDL_SCANCODE_F12: key = Keys.F12; break;
				case SDL_Scancode.SDL_SCANCODE_RETURN: key = Keys.Return; break;
				case SDL_Scancode.SDL_SCANCODE_ESCAPE: key = Keys.Escape; break;
				case SDL_Scancode.SDL_SCANCODE_BACKSPACE: key = Keys.Back; break;
				case SDL_Scancode.SDL_SCANCODE_TAB: key = Keys.Tab; break;
				case SDL_Scancode.SDL_SCANCODE_SPACE: key = Keys.Space; break;
				case SDL_Scancode.SDL_SCANCODE_INSERT: key = Keys.Insert; break;
				case SDL_Scancode.SDL_SCANCODE_HOME: key = Keys.Home; break;
				case SDL_Scancode.SDL_SCANCODE_PAGEUP: key = Keys.PageUp; break;
				case SDL_Scancode.SDL_SCANCODE_DELETE: key = Keys.Delete; break;
				case SDL_Scancode.SDL_SCANCODE_END: key = Keys.End; break;
				case SDL_Scancode.SDL_SCANCODE_PAGEDOWN: key = Keys.PageDown; break;
				case SDL_Scancode.SDL_SCANCODE_RIGHT: key = Keys.Right; break;
				case SDL_Scancode.SDL_SCANCODE_LEFT: key = Keys.Left; break;
				case SDL_Scancode.SDL_SCANCODE_DOWN: key = Keys.Down; break;
				case SDL_Scancode.SDL_SCANCODE_UP: key = Keys.Up; break;
				case SDL_Scancode.SDL_SCANCODE_LCTRL: key = Keys.LControlKey; break;
				case SDL_Scancode.SDL_SCANCODE_LSHIFT: key = Keys.LShiftKey; break;
				case SDL_Scancode.SDL_SCANCODE_LALT: key = Keys.LMenu; break;
				case SDL_Scancode.SDL_SCANCODE_RCTRL: key = Keys.RControlKey; break;
				case SDL_Scancode.SDL_SCANCODE_RSHIFT: key = Keys.RShiftKey; break;
				case SDL_Scancode.SDL_SCANCODE_RALT: key = Keys.RMenu; break;
				case SDL_Scancode.SDL_SCANCODE_KP_0: key = Keys.NumPad0; break;
				case SDL_Scancode.SDL_SCANCODE_KP_1: key = Keys.NumPad1; break;
				case SDL_Scancode.SDL_SCANCODE_KP_2: key = Keys.NumPad2; break;
				case SDL_Scancode.SDL_SCANCODE_KP_3: key = Keys.NumPad3; break;
				case SDL_Scancode.SDL_SCANCODE_KP_4: key = Keys.NumPad4; break;
				case SDL_Scancode.SDL_SCANCODE_KP_5: key = Keys.NumPad5; break;
				case SDL_Scancode.SDL_SCANCODE_KP_6: key = Keys.NumPad6; break;
				case SDL_Scancode.SDL_SCANCODE_KP_7: key = Keys.NumPad7; break;
				case SDL_Scancode.SDL_SCANCODE_KP_8: key = Keys.NumPad8; break;
				case SDL_Scancode.SDL_SCANCODE_KP_9: key = Keys.NumPad9; break;
				case SDL_Scancode.SDL_SCANCODE_KP_ENTER: key = Keys.Return; break;
				case SDL_Scancode.SDL_SCANCODE_KP_PLUS: key = Keys.Add; break;
				case SDL_Scancode.SDL_SCANCODE_KP_MINUS: key = Keys.Subtract; break;
				case SDL_Scancode.SDL_SCANCODE_KP_MULTIPLY: key = Keys.Multiply; break;
				case SDL_Scancode.SDL_SCANCODE_KP_DIVIDE: key = Keys.Divide; break;
				case SDL_Scancode.SDL_SCANCODE_MINUS: key = Keys.OemMinus; break;
				case SDL_Scancode.SDL_SCANCODE_EQUALS: key = Keys.Oemplus; break;
				case SDL_Scancode.SDL_SCANCODE_LEFTBRACKET: key = Keys.OemOpenBrackets; break;
				case SDL_Scancode.SDL_SCANCODE_RIGHTBRACKET: key = Keys.OemCloseBrackets; break;
				case SDL_Scancode.SDL_SCANCODE_BACKSLASH: key = Keys.OemPipe; break;
				case SDL_Scancode.SDL_SCANCODE_SEMICOLON: key = Keys.OemSemicolon; break;
				case SDL_Scancode.SDL_SCANCODE_APOSTROPHE: key = Keys.OemQuotes; break;
				case SDL_Scancode.SDL_SCANCODE_GRAVE: key = Keys.Oemtilde; break;
				case SDL_Scancode.SDL_SCANCODE_COMMA: key = Keys.Oemcomma; break;
				case SDL_Scancode.SDL_SCANCODE_PERIOD: key = Keys.OemPeriod; break;
				case SDL_Scancode.SDL_SCANCODE_SLASH: key = Keys.OemQuestion; break;
				case SDL_Scancode.SDL_SCANCODE_CAPSLOCK: key = Keys.CapsLock; break;
				case SDL_Scancode.SDL_SCANCODE_NUMLOCKCLEAR: key = Keys.NumLock; break;
				case SDL_Scancode.SDL_SCANCODE_SCROLLLOCK: key = Keys.Scroll; break;
				case SDL_Scancode.SDL_SCANCODE_PRINTSCREEN: key = Keys.PrintScreen; break;
				case SDL_Scancode.SDL_SCANCODE_PAUSE: key = Keys.Pause; break;
			}

			return key | ModifiersFromSDL(mod);
		}

		private MouseButtons MouseButtonFromSDL(byte button)
		{
			switch (button)
			{
				case 1: return MouseButtons.Left;
				case 2: return MouseButtons.Middle;
				case 3: return MouseButtons.Right;
				case 4: return MouseButtons.XButton1;
				case 5: return MouseButtons.XButton2;
				default: return MouseButtons.None;
			}
		}

		private int MakeMouseLParam(float x, float y)
		{
			return (int)((ushort)x | ((ushort)y << 16));
		}

		private IntPtr MakeMouseWParam(MouseButtons buttons, Keys modifiers)
		{
			int wParam = 0;
			if ((buttons & MouseButtons.Left) != 0) wParam |= (int)MsgButtons.MK_LBUTTON;
			if ((buttons & MouseButtons.Right) != 0) wParam |= (int)MsgButtons.MK_RBUTTON;
			if ((buttons & MouseButtons.Middle) != 0) wParam |= (int)MsgButtons.MK_MBUTTON;
			if ((buttons & MouseButtons.XButton1) != 0) wParam |= (int)MsgButtons.MK_XBUTTON1;
			if ((buttons & MouseButtons.XButton2) != 0) wParam |= (int)MsgButtons.MK_XBUTTON2;
			if ((modifiers & Keys.Control) != 0) wParam |= (int)MsgButtons.MK_CONTROL;
			if ((modifiers & Keys.Shift) != 0) wParam |= (int)MsgButtons.MK_SHIFT;
			return (IntPtr)wParam;
		}

		private void ProcessTimers()
		{
			ArrayList expired = new ArrayList();
			long now = Timer.StopWatchNowMilliseconds;

			lock (timerList)
			{
				foreach (Timer timer in timerList)
				{
					if (timer.Enabled && now >= timer.Expires)
					{
						expired.Add(timer);
					}
				}
			}

			foreach (Timer timer in expired)
			{
				timer.Update(now);
				timer.FireTick();
			}
		}

		private void UpdateModifierKeys()
		{
			SDL_Keymod mod = SDL3.SDL_GetModState();
			modifierKeys = ModifiersFromSDL(mod);
		}

		private void UpdateMouseState()
		{
			float x, y;
			SDL_MouseButtonFlags state = SDL3.SDL_GetGlobalMouseState(out x, out y);
			mousePosition = new Point((int)x, (int)y);
			
			mouseButtons = MouseButtons.None;
			if ((state & SDL_MouseButtonFlags.SDL_BUTTON_LMASK) != 0) mouseButtons |= MouseButtons.Left;
			if ((state & SDL_MouseButtonFlags.SDL_BUTTON_MMASK) != 0) mouseButtons |= MouseButtons.Middle;
			if ((state & SDL_MouseButtonFlags.SDL_BUTTON_RMASK) != 0) mouseButtons |= MouseButtons.Right;
			if ((state & SDL_MouseButtonFlags.SDL_BUTTON_X1MASK) != 0) mouseButtons |= MouseButtons.XButton1;
			if ((state & SDL_MouseButtonFlags.SDL_BUTTON_X2MASK) != 0) mouseButtons |= MouseButtons.XButton2;
		}
		#endregion

		#region XplatUIDriver Implementation

		internal override IntPtr InitializeDriver()
		{
			return IntPtr.Zero;
		}

		internal override void ShutdownDriver(IntPtr token)
		{
			lock (lockobj)
			{
				RefCount--;
				if (RefCount <= 0)
				{
					SDL3.SDL_Quit();
					Instance = null;
				}
			}
		}

		#region Window Creation/Destruction
		internal override IntPtr CreateWindow(CreateParams cp)
		{
			Hwnd hwnd = new Hwnd();

			SDL_WindowFlags flags = 0;
			
			// Handle window styles
			bool isTopLevel = (cp.Style & (int)WindowStyles.WS_CHILD) == 0;
			
			// For child windows, don't create an actual SDL window.
			// They will be rendered within the parent window.
			// Also handles orphan child controls (WS_CHILD with no parent),
			// like WindowsFormsSynchronizationContext's invoke_control.
			if (!isTopLevel)
			{
				// Generate a unique virtual handle for this child window
				IntPtr virtualHandle = new IntPtr(System.Threading.Interlocked.Increment(ref virtualHandleCounter));
				
				// Setup Hwnd without SDL window (virtual child control)
				hwnd.x = cp.X;
				hwnd.y = cp.Y;
				hwnd.width = Math.Max(1, cp.Width);
				hwnd.height = Math.Max(1, cp.Height);
				hwnd.visible = (cp.Style & (int)WindowStyles.WS_VISIBLE) != 0;
				hwnd.initial_style = (WindowStyles)cp.Style;
				hwnd.initial_ex_style = (WindowExStyles)cp.ExStyle;
				
				// Set WholeWindow and ClientWindow to the virtual handle
				// This ensures Handle property works
				hwnd.WholeWindow = virtualHandle;
				hwnd.ClientWindow = virtualHandle;
				
				// Register via reflection since Hwnd.windows is private
				System.Reflection.FieldInfo windowsField = typeof(Hwnd).GetField("windows", 
					System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
				if (windowsField != null)
				{
					System.Collections.Hashtable windows = (System.Collections.Hashtable)windowsField.GetValue(null);
					lock (windows)
					{
						windows[virtualHandle] = hwnd;
					}
				}

				// Setup parent relationship
				Hwnd parentHwnd = Hwnd.ObjectFromHandle(cp.Parent);
				if (parentHwnd != null)
				{
					hwnd.parent = parentHwnd;
					parentHwnd.children.Add(hwnd);
				}

				// Set window style properties
				SetHwndStyles(hwnd, cp);

				// Send creation messages
				SendMessage(hwnd.Handle, Msg.WM_CREATE, IntPtr.Zero, IntPtr.Zero);

				// Virtual child windows need explicit invalidation since there's
				// no OS window to generate expose events
				if ((cp.Style & (int)WindowStyles.WS_VISIBLE) != 0)
				{
					hwnd.visible = true;
					Invalidate(hwnd.Handle, new Rectangle(0, 0, hwnd.width, hwnd.height), false);
				}

				return hwnd.Handle;
			}
			
			if ((cp.Style & (int)WindowStyles.WS_VISIBLE) == 0)
				flags |= SDL_WindowFlags.SDL_WINDOW_HIDDEN;
			
			if ((cp.ExStyle & (int)WindowExStyles.WS_EX_TOPMOST) != 0)
				flags |= SDL_WindowFlags.SDL_WINDOW_ALWAYS_ON_TOP;
			
			if ((cp.Style & (int)WindowStyles.WS_THICKFRAME) != 0)
				flags |= SDL_WindowFlags.SDL_WINDOW_RESIZABLE;
			
			if ((cp.ExStyle & (int)WindowExStyles.WS_EX_TOOLWINDOW) != 0)
				flags |= SDL_WindowFlags.SDL_WINDOW_UTILITY;
			
			if ((cp.Style & (int)WindowStyles.WS_POPUP) != 0 && 
			    (cp.Style & (int)WindowStyles.WS_CAPTION) == 0)
				flags |= SDL_WindowFlags.SDL_WINDOW_BORDERLESS;

			int x = cp.X;
			int y = cp.Y;
			int width = Math.Max(1, cp.Width);
			int height = Math.Max(1, cp.Height);

			string title = cp.Caption ?? "";

			// At this point, we only create SDL windows for top-level windows
			// (child windows returned early above)
			IntPtr sdlWindow = SDL3.SDL_CreateWindow(title, width, height, (ulong)flags);
			if (sdlWindow == IntPtr.Zero)
			{
				Console.Error.WriteLine("Failed to create SDL window: " + SDL3.GetError());
				return IntPtr.Zero;
			}

			// Set position if specified
			if (x != int.MinValue && y != int.MinValue)
			{
				SDL3.SDL_SetWindowPosition(sdlWindow, x, y);
			}

			// Setup Hwnd (for top-level windows only at this point)
			hwnd.x = x;
			hwnd.y = y;
			hwnd.width = width;
			hwnd.height = height;
			hwnd.WholeWindow = sdlWindow;
			hwnd.ClientWindow = sdlWindow;
			hwnd.visible = (cp.Style & (int)WindowStyles.WS_VISIBLE) != 0;
			hwnd.initial_style = (WindowStyles)cp.Style;
			hwnd.initial_ex_style = (WindowExStyles)cp.ExStyle;

			uint windowId = SDL3.SDL_GetWindowID(sdlWindow);

			// Set window style properties
			SetHwndStyles(hwnd, cp);

			// Register the window
			RegisterWindow(hwnd, sdlWindow);

			// Enable text input for this window
			SDL3.SDL_StartTextInput(sdlWindow);

			// Send creation messages
			SendMessage(hwnd.Handle, Msg.WM_CREATE, IntPtr.Zero, IntPtr.Zero);

			// Show the window if WS_VISIBLE
			if ((cp.Style & (int)WindowStyles.WS_VISIBLE) != 0)
			{
				SDL3.SDL_ShowWindow(sdlWindow);
				SendMessage(hwnd.Handle, Msg.WM_SHOWWINDOW, (IntPtr)1, IntPtr.Zero);
			}

			return hwnd.Handle;
		}

		internal override IntPtr CreateWindow(IntPtr Parent, int X, int Y, int Width, int Height)
		{
			CreateParams cp = new CreateParams();
			cp.X = X;
			cp.Y = Y;
			cp.Width = Width;
			cp.Height = Height;
			cp.Parent = Parent;
			cp.Style = (int)WindowStyles.WS_VISIBLE;
			if (Parent != IntPtr.Zero)
				cp.Style |= (int)WindowStyles.WS_CHILD;

			return CreateWindow(cp);
		}

		internal override void DestroyWindow(IntPtr handle)
		{
			Hwnd hwnd = Hwnd.ObjectFromHandle(handle);
			if (hwnd == null)
				return;

			// Destroy children first
			ArrayList children = new ArrayList(hwnd.children);
			foreach (Hwnd child in children)
			{
				DestroyWindow(child.Handle);
			}

			// Send destroy message
			SendMessage(handle, Msg.WM_DESTROY, IntPtr.Zero, IntPtr.Zero);

			// Remove from parent's children list
			if (hwnd.parent != null)
			{
				hwnd.parent.children.Remove(hwnd);
			}

			// Unregister
			UnregisterWindow(hwnd);

			// Destroy SDL window
			if (hwnd.whole_window != IntPtr.Zero && hwnd.whole_window != FosterParent)
			{
				SDL3.SDL_DestroyWindow(hwnd.whole_window);
			}

			hwnd.Dispose();
		}

		private void SetHwndStyles(Hwnd hwnd, CreateParams cp)
		{
			hwnd.border_style = FormBorderStyle.None;
			hwnd.title_style = TitleStyle.None;

			bool hasCaption = (cp.Style & (int)WindowStyles.WS_CAPTION) != 0;
			bool hasThickFrame = (cp.Style & (int)WindowStyles.WS_THICKFRAME) != 0;
			bool isToolWindow = (cp.ExStyle & (int)WindowExStyles.WS_EX_TOOLWINDOW) != 0;
			bool isChild = (cp.Style & (int)WindowStyles.WS_CHILD) != 0;

			if (hasCaption)
			{
				hwnd.title_style = isToolWindow ? TitleStyle.Tool : TitleStyle.Normal;
				hwnd.caption_height = isToolWindow ? 16 : 22;
			}

			if (!isChild)
			{
				if (hasThickFrame)
				{
					hwnd.border_style = isToolWindow ? FormBorderStyle.SizableToolWindow : FormBorderStyle.Sizable;
				}
				else if (hasCaption)
				{
					if (isToolWindow)
						hwnd.border_style = FormBorderStyle.FixedToolWindow;
					else if ((cp.ExStyle & (int)WindowExStyles.WS_EX_DLGMODALFRAME) != 0)
						hwnd.border_style = FormBorderStyle.FixedDialog;
					else
						hwnd.border_style = FormBorderStyle.FixedSingle;
				}
			}
		}
		#endregion

		#region Window State and Style
		internal override FormWindowState GetWindowState(IntPtr handle)
		{
			Hwnd hwnd = Hwnd.ObjectFromHandle(handle);
			if (hwnd == null)
				return FormWindowState.Normal;

			IntPtr sdlWindow = hwnd.whole_window;
			if (sdlWindow == IntPtr.Zero)
				return FormWindowState.Normal;

			SDL_WindowFlags flags = SDL3.SDL_GetWindowFlags(sdlWindow);

			if ((flags & SDL_WindowFlags.SDL_WINDOW_MINIMIZED) != 0)
				return FormWindowState.Minimized;
			if ((flags & SDL_WindowFlags.SDL_WINDOW_MAXIMIZED) != 0)
				return FormWindowState.Maximized;

			return FormWindowState.Normal;
		}

		internal override void SetWindowState(IntPtr handle, FormWindowState state)
		{
			Hwnd hwnd = Hwnd.ObjectFromHandle(handle);
			if (hwnd == null)
				return;

			IntPtr sdlWindow = hwnd.whole_window;
			if (sdlWindow == IntPtr.Zero)
				return;

			switch (state)
			{
				case FormWindowState.Normal:
					SDL3.SDL_RestoreWindow(sdlWindow);
					break;
				case FormWindowState.Minimized:
					SDL3.SDL_MinimizeWindow(sdlWindow);
					break;
				case FormWindowState.Maximized:
					SDL3.SDL_MaximizeWindow(sdlWindow);
					break;
			}
		}

		internal override void SetWindowMinMax(IntPtr handle, Rectangle maximized, Size min, Size max)
		{
			Hwnd hwnd = Hwnd.ObjectFromHandle(handle);
			if (hwnd == null)
				return;

			IntPtr sdlWindow = hwnd.whole_window;
			if (sdlWindow == IntPtr.Zero)
				return;

			if (min.Width > 0 && min.Height > 0)
				SDL3.SDL_SetWindowMinimumSize(sdlWindow, min.Width, min.Height);
			if (max.Width > 0 && max.Height > 0)
				SDL3.SDL_SetWindowMaximumSize(sdlWindow, max.Width, max.Height);
		}

		internal override void SetWindowStyle(IntPtr handle, CreateParams cp)
		{
			Hwnd hwnd = Hwnd.ObjectFromHandle(handle);
			if (hwnd == null)
				return;

			IntPtr sdlWindow = hwnd.whole_window;
			if (sdlWindow == IntPtr.Zero)
				return;

			bool resizable = (cp.Style & (int)WindowStyles.WS_THICKFRAME) != 0;
			bool bordered = (cp.Style & (int)WindowStyles.WS_POPUP) == 0 || 
			                (cp.Style & (int)WindowStyles.WS_CAPTION) != 0;

			SDL3.SDL_SetWindowResizable(sdlWindow, resizable);
			SDL3.SDL_SetWindowBordered(sdlWindow, bordered);

			SetHwndStyles(hwnd, cp);
		}

		internal override double GetWindowTransparency(IntPtr handle)
		{
			Hwnd hwnd = Hwnd.ObjectFromHandle(handle);
			if (hwnd?.whole_window == IntPtr.Zero)
				return 1.0;

			return SDL3.SDL_GetWindowOpacity(hwnd.whole_window);
		}

		internal override void SetWindowTransparency(IntPtr handle, double transparency, Color key)
		{
			Hwnd hwnd = Hwnd.ObjectFromHandle(handle);
			if (hwnd?.whole_window == IntPtr.Zero)
				return;

			SDL3.SDL_SetWindowOpacity(hwnd.whole_window, (float)transparency);
		}

		internal override TransparencySupport SupportsTransparency()
		{
			return TransparencySupport.Set;
		}

		internal override void SetBorderStyle(IntPtr handle, FormBorderStyle border_style)
		{
			Hwnd hwnd = Hwnd.ObjectFromHandle(handle);
			if (hwnd == null)
				return;

			hwnd.border_style = border_style;

			IntPtr sdlWindow = hwnd.whole_window;
			if (sdlWindow == IntPtr.Zero)
				return;

			switch (border_style)
			{
				case FormBorderStyle.None:
					SDL3.SDL_SetWindowBordered(sdlWindow, false);
					SDL3.SDL_SetWindowResizable(sdlWindow, false);
					break;
				case FormBorderStyle.Sizable:
				case FormBorderStyle.SizableToolWindow:
					SDL3.SDL_SetWindowBordered(sdlWindow, true);
					SDL3.SDL_SetWindowResizable(sdlWindow, true);
					break;
				default:
					SDL3.SDL_SetWindowBordered(sdlWindow, true);
					SDL3.SDL_SetWindowResizable(sdlWindow, false);
					break;
			}
		}

		internal override void SetMenu(IntPtr handle, Menu menu)
		{
			Hwnd hwnd = Hwnd.ObjectFromHandle(handle);
			if (hwnd != null)
			{
				hwnd.menu = menu;
			}
		}
		#endregion

		#region Window Properties
		internal override bool GetText(IntPtr handle, out string text)
		{
			Hwnd hwnd = Hwnd.ObjectFromHandle(handle);
			if (hwnd?.whole_window == IntPtr.Zero)
			{
				text = "";
				return false;
			}

			IntPtr titlePtr = SDL3.SDL_GetWindowTitle(hwnd.whole_window);
			text = titlePtr != IntPtr.Zero ? Marshal.PtrToStringAnsi(titlePtr) : "";
			return true;
		}

		internal override bool Text(IntPtr handle, string text)
		{
			Hwnd hwnd = Hwnd.ObjectFromHandle(handle);
			if (hwnd?.whole_window == IntPtr.Zero)
				return false;

			return SDL3.SDL_SetWindowTitle(hwnd.whole_window, text ?? "");
		}

		internal override bool SetVisible(IntPtr handle, bool visible, bool activate)
		{
			Hwnd hwnd = Hwnd.ObjectFromHandle(handle);
			if (hwnd == null)
				return false;

			IntPtr sdlWindow = hwnd.whole_window;
			if (sdlWindow == IntPtr.Zero)
				return false;

			hwnd.visible = visible;

			if (visible)
			{
				// Only call SDL functions for real SDL windows
				if (handle.ToInt32() < 0x10000000)
				{
					SDL3.SDL_ShowWindow(sdlWindow);
					if (activate)
					{
						SDL3.SDL_RaiseWindow(sdlWindow);
					}
				}
				// Send WM_SHOWWINDOW like the OS would
				SendMessage(handle, Msg.WM_SHOWWINDOW, (IntPtr)1, IntPtr.Zero);
				SendMessage(handle, Msg.WM_WINDOWPOSCHANGED, IntPtr.Zero, IntPtr.Zero);
				// Trigger initial paint for the window
				Invalidate(handle, new Rectangle(0, 0, hwnd.width, hwnd.height), false);
				InvalidateNC(handle);
			}
			else
			{
				if (handle.ToInt32() < 0x10000000)
				{
					SDL3.SDL_HideWindow(sdlWindow);
				}
			}

			return true;
		}

		internal override bool IsVisible(IntPtr handle)
		{
			Hwnd hwnd = Hwnd.ObjectFromHandle(handle);
			if (hwnd == null)
				return false;

			return hwnd.visible;
		}

		internal override bool IsEnabled(IntPtr handle)
		{
			Hwnd hwnd = Hwnd.ObjectFromHandle(handle);
			if (hwnd == null)
				return false;

			return hwnd.enabled;
		}

		internal override IntPtr SetParent(IntPtr handle, IntPtr parent)
		{
			Hwnd hwnd = Hwnd.ObjectFromHandle(handle);
			if (hwnd == null)
				return IntPtr.Zero;

			IntPtr oldParent = hwnd.parent?.Handle ?? IntPtr.Zero;

			// Remove from old parent
			if (hwnd.parent != null)
			{
				hwnd.parent.children.Remove(hwnd);
			}

			// Add to new parent
			if (parent != IntPtr.Zero)
			{
				Hwnd parentHwnd = Hwnd.ObjectFromHandle(parent);
				if (parentHwnd != null)
				{
					hwnd.parent = parentHwnd;
					parentHwnd.children.Add(hwnd);
					SDL3.SDL_SetWindowParent(hwnd.whole_window, parentHwnd.whole_window);
				}
			}
			else
			{
				hwnd.parent = null;
				SDL3.SDL_SetWindowParent(hwnd.whole_window, IntPtr.Zero);
			}

			return oldParent;
		}

		internal override IntPtr GetParent(IntPtr handle, bool with_owner)
		{
			Hwnd hwnd = Hwnd.ObjectFromHandle(handle);
			if (hwnd == null)
				return IntPtr.Zero;

			if (hwnd.parent != null)
				return hwnd.parent.Handle;
			if (with_owner && hwnd.owner != null)
				return hwnd.owner.Handle;

			return IntPtr.Zero;
		}
		#endregion

		#region Window Position and Size
		internal override void SetWindowPos(IntPtr handle, int x, int y, int width, int height)
		{
			Hwnd hwnd = Hwnd.ObjectFromHandle(handle);
			if (hwnd == null)
				return;

			hwnd.x = x;
			hwnd.y = y;
			hwnd.width = width;
			hwnd.height = height;

			IntPtr sdlWindow = hwnd.whole_window;
			if (sdlWindow == IntPtr.Zero)
				return;
			
			// Only call SDL functions for real SDL windows, not virtual ones
			if (sdlWindow.ToInt32() < 0x10000000)
			{
				SDL3.SDL_SetWindowPosition(sdlWindow, x, y);
				SDL3.SDL_SetWindowSize(sdlWindow, Math.Max(1, width), Math.Max(1, height));
			}

			// Send WM_WINDOWPOSCHANGED so the framework can update bounds and trigger layout
			SendMessage(handle, Msg.WM_WINDOWPOSCHANGED, IntPtr.Zero, IntPtr.Zero);
		}

		internal override void GetWindowPos(IntPtr handle, bool is_toplevel, out int x, out int y, 
		                                   out int width, out int height, out int client_width, out int client_height)
		{
			Hwnd hwnd = Hwnd.ObjectFromHandle(handle);
			if (hwnd == null)
			{
				x = y = width = height = client_width = client_height = 0;
				return;
			}

			IntPtr sdlWindow = hwnd.whole_window;
			// Only query SDL for real SDL windows, not virtual ones
			if (sdlWindow != IntPtr.Zero && sdlWindow.ToInt32() < 0x10000000)
			{
				SDL3.SDL_GetWindowPosition(sdlWindow, out x, out y);
				SDL3.SDL_GetWindowSize(sdlWindow, out width, out height);

				hwnd.x = x;
				hwnd.y = y;
				hwnd.width = width;
				hwnd.height = height;
			}
			else
			{
				x = hwnd.x;
				y = hwnd.y;
				width = hwnd.width;
				height = hwnd.height;
			}

			// Client area is the same for SDL (no frame handling)
			client_width = width;
			client_height = height;
		}
		#endregion

		#region Focus and Activation
		internal override void Activate(IntPtr handle)
		{
			Hwnd hwnd = Hwnd.ObjectFromHandle(handle);
			if (hwnd?.whole_window == IntPtr.Zero)
				return;

			SDL3.SDL_RaiseWindow(hwnd.whole_window);
			ActiveWindow = handle;
		}

		internal override void EnableWindow(IntPtr handle, bool Enable)
		{
			Hwnd hwnd = Hwnd.ObjectFromHandle(handle);
			if (hwnd != null)
			{
				hwnd.enabled = Enable;
			}
		}

		internal override void SetModal(IntPtr handle, bool Modal)
		{
			Hwnd hwnd = Hwnd.ObjectFromHandle(handle);
			if (hwnd?.whole_window == IntPtr.Zero)
				return;

			SDL3.SDL_SetWindowModal(hwnd.whole_window, Modal);

			if (Modal)
			{
				if (!ModalWindows.Contains(handle))
					ModalWindows.Push(handle);
			}
			else
			{
				// Remove from stack if present
				Stack temp = new Stack();
				while (ModalWindows.Count > 0)
				{
					IntPtr h = (IntPtr)ModalWindows.Pop();
					if (h != handle)
						temp.Push(h);
				}
				while (temp.Count > 0)
					ModalWindows.Push(temp.Pop());
			}
		}

		internal override IntPtr GetFocus()
		{
			return FocusWindow;
		}

		internal override void SetFocus(IntPtr handle)
		{
			Hwnd hwnd = Hwnd.ObjectFromHandle(handle);
			if (hwnd?.whole_window == IntPtr.Zero)
				return;

			if (FocusWindow != handle)
			{
				IntPtr oldFocus = FocusWindow;
				FocusWindow = handle;

				if (oldFocus != IntPtr.Zero)
					SendMessage(oldFocus, Msg.WM_KILLFOCUS, handle, IntPtr.Zero);
				
				SendMessage(handle, Msg.WM_SETFOCUS, oldFocus, IntPtr.Zero);
			}

		}

		internal override IntPtr GetActive()
		{
			return ActiveWindow;
		}

		internal override IntPtr GetPreviousWindow(IntPtr handle)
		{
			return IntPtr.Zero;
		}
		#endregion

		#region Painting
		internal override void UpdateWindow(IntPtr handle)
		{
			Hwnd hwnd = Hwnd.ObjectFromHandle(handle);
			if (hwnd == null)
				return;

			// Process pending WM_PAINT immediately (like Windows UpdateWindow)
			if (hwnd.expose_pending)
			{
				// Remove any queued WM_PAINT for this handle
				lock (messageQueue)
				{
					var temp = new Queue<MSG>();
					while (messageQueue.Count > 0)
					{
						MSG queued = messageQueue.Dequeue();
						if (queued.hwnd == handle && queued.message == Msg.WM_PAINT)
							continue; // skip it
						temp.Enqueue(queued);
					}
					while (temp.Count > 0)
						messageQueue.Enqueue(temp.Dequeue());
				}

				MSG msg = new MSG();
				msg.hwnd = handle;
				msg.message = Msg.WM_PAINT;
				msg.wParam = IntPtr.Zero;
				msg.lParam = IntPtr.Zero;
				DispatchMessage(ref msg);
			}
		}

		internal override void Invalidate(IntPtr handle, Rectangle rc, bool clear)
		{
			Hwnd hwnd = Hwnd.ObjectFromHandle(handle);
			if (hwnd == null)
			{
				return;
			}

			if (rc == Rectangle.Empty)
			{
				rc = new Rectangle(0, 0, hwnd.width, hwnd.height);
			}

			lock (hwnd.expose_lock)
			{
				hwnd.AddInvalidArea(rc);
				if (!hwnd.expose_pending)
				{
					hwnd.expose_pending = true;
					PostMessage(handle, Msg.WM_PAINT, IntPtr.Zero, IntPtr.Zero);
				}
			}
		}

		internal override void InvalidateNC(IntPtr handle)
		{
			Hwnd hwnd = Hwnd.ObjectFromHandle(handle);
			if (hwnd == null)
				return;

			lock (hwnd.expose_lock)
			{
				if (!hwnd.nc_expose_pending)
				{
					hwnd.nc_expose_pending = true;
					PostMessage(handle, Msg.WM_NCPAINT, (IntPtr)1, IntPtr.Zero);
				}
			}
		}

		// Thread-local storage for bitmaps during paint operations
		[ThreadStatic]
		private static Dictionary<IntPtr, Bitmap> paintBitmaps;
		
		// Storage for child control bitmaps to composite onto parent
		private static Dictionary<IntPtr, Dictionary<IntPtr, Bitmap>> childBitmaps = new Dictionary<IntPtr, Dictionary<IntPtr, Bitmap>>();
		
		// Storage for top-level window background bitmaps
		private static Dictionary<IntPtr, Bitmap> topLevelBitmaps = new Dictionary<IntPtr, Bitmap>();
		
		internal override PaintEventArgs PaintEventStart(ref Message msg, IntPtr handle, bool client)
		{
			Hwnd hwnd = Hwnd.ObjectFromHandle(handle);
			if (hwnd == null)
			{
				return null;
			}


			Rectangle clip;
			if (client)
			{
				lock (hwnd.expose_lock)
				{
					clip = hwnd.Invalid;
					hwnd.ClearInvalidArea();
					// ClearInvalidArea sets expose_pending = false, but we want
					// to keep it true during the paint cycle so that any Invalidate
					// calls (e.g. from caret timer) just accumulate invalid area
					// without posting another WM_PAINT. We clear it in PaintEventEnd.
					hwnd.expose_pending = true;
				}
			}
			else
			{
				clip = new Rectangle(0, 0, hwnd.width, hwnd.height);
				hwnd.nc_expose_pending = false;
			}

			if (clip.IsEmpty)
				clip = new Rectangle(0, 0, hwnd.width, hwnd.height);


			// Get window surface for drawing
			IntPtr sdlWindow = hwnd.whole_window;
			IntPtr surfacePtr = IntPtr.Zero;
			
			// Only try to get surface if this is a real SDL window (not virtual)
			if (sdlWindow.ToInt32() < 0x10000000)
			{
				surfacePtr = SDL3.SDL_GetWindowSurface(sdlWindow);
			}

			Graphics g;
			Bitmap bmp;
			if (surfacePtr != IntPtr.Zero)
			{
				SDL_Surface surface = Marshal.PtrToStructure<SDL_Surface>(surfacePtr);
				
				// Top-level window: reuse existing bitmap if same size, else create new
				if (topLevelBitmaps.TryGetValue(handle, out Bitmap existingTl) && 
					existingTl.Width == surface.w && existingTl.Height == surface.h)
				{
					bmp = existingTl;
				}
				else
				{
					bmp = new Bitmap(Math.Max(1, surface.w), Math.Max(1, surface.h), System.Drawing.Imaging.PixelFormat.Format32bppArgb);
				}
				g = Graphics.FromImage(bmp);
				
				if (paintBitmaps == null)
					paintBitmaps = new Dictionary<IntPtr, Bitmap>();
				paintBitmaps[handle] = bmp;
			}
			else
			{
				// Virtual child: reuse existing bitmap to preserve content outside clip region
				IntPtr topLevelHandle = IntPtr.Zero;
				Hwnd ph = hwnd;
				while (ph.parent != null && ph.parent.whole_window.ToInt32() >= 0x10000000)
					ph = ph.parent;
				if (ph.parent != null)
					topLevelHandle = ph.parent.Handle;
				
				if (topLevelHandle != IntPtr.Zero && childBitmaps.ContainsKey(topLevelHandle) &&
					childBitmaps[topLevelHandle].TryGetValue(handle, out Bitmap existingChild) &&
					existingChild.Width == Math.Max(1, hwnd.width) && existingChild.Height == Math.Max(1, hwnd.height))
				{
					bmp = existingChild;
				}
				else
				{
					bmp = new Bitmap(Math.Max(1, hwnd.width), Math.Max(1, hwnd.height), System.Drawing.Imaging.PixelFormat.Format32bppArgb);
				}
				g = Graphics.FromImage(bmp);
				
				if (paintBitmaps == null)
					paintBitmaps = new Dictionary<IntPtr, Bitmap>();
				paintBitmaps[handle] = bmp;
			}

			g.SetClip(clip);

			return new PaintEventArgs(g, clip);
		}

		internal override void PaintEventEnd(ref Message msg, IntPtr handle, bool client, PaintEventArgs pevent)
		{
			Hwnd hwnd = Hwnd.ObjectFromHandle(handle);
			
			// Get the bitmap we stored in PaintEventStart
			Bitmap bmp = null;
			if (paintBitmaps != null && paintBitmaps.TryGetValue(handle, out bmp))
			{
				paintBitmaps.Remove(handle);
			}
			
			// Flush and dispose graphics
			if (pevent?.Graphics != null)
			{
				pevent.Graphics.Flush(System.Drawing.Drawing2D.FlushIntention.Sync);
				pevent.Graphics.Dispose();
				
				// For virtual child windows, save the bitmap for compositing
				if (bmp != null && hwnd?.whole_window != IntPtr.Zero && hwnd.whole_window.ToInt32() >= 0x10000000)
				{
					if (hwnd.width <= 0 || hwnd.height <= 0)
					{
						bmp.Dispose();
					}
					else
					{
						// Find the top-level parent
						Hwnd parentHwnd = hwnd;
						while (parentHwnd.parent != null && parentHwnd.parent.whole_window.ToInt32() >= 0x10000000)
							parentHwnd = parentHwnd.parent;
						if (parentHwnd.parent != null)
							parentHwnd = parentHwnd.parent;
						
						IntPtr topLevelHandle = parentHwnd.Handle;
						if (!childBitmaps.ContainsKey(topLevelHandle))
							childBitmaps[topLevelHandle] = new Dictionary<IntPtr, Bitmap>();
						
						// Dispose old bitmap if replacing
						if (childBitmaps[topLevelHandle].TryGetValue(handle, out Bitmap oldBmp) && oldBmp != bmp)
							oldBmp.Dispose();
						
						childBitmaps[topLevelHandle][handle] = bmp;
						
						// Recomposite the entire top-level window
						RecompositeTopLevel(parentHwnd);
					}
				}
				// Top-level window: save background and do full recomposite
				else if (bmp != null && hwnd?.whole_window != IntPtr.Zero && hwnd.whole_window.ToInt32() < 0x10000000)
				{
					// Save/replace the top-level background bitmap
					if (topLevelBitmaps.TryGetValue(handle, out Bitmap oldTlBmp) && oldTlBmp != bmp)
						oldTlBmp.Dispose();
					topLevelBitmaps[handle] = bmp;
					
					// Full recomposite (background + all children)
					RecompositeTopLevel(hwnd);
				}
			}

			if (pevent != null)
				pevent.Dispose();

			// Now clear expose_pending. If new invalid areas were accumulated
			// during the paint cycle (e.g. from caret timer), re-post WM_PAINT.
			if (hwnd != null)
			{
				lock (hwnd.expose_lock)
				{
					hwnd.expose_pending = false;
					if (!hwnd.Invalid.IsEmpty)
					{
						hwnd.expose_pending = true;
						PostMessage(handle, Msg.WM_PAINT, IntPtr.Zero, IntPtr.Zero);
					}
				}
			}
		}

		// Convert ARGB pixel to XBGR (swap R and B, keep G, ignore alpha)
		private static uint ArgbToXbgr(uint argb)
		{
			return (argb & 0xFF00FF00u) | ((argb & 0xFFu) << 16) | ((argb >> 16) & 0xFFu);
		}

		// Full recomposite: paint top-level background, then all stored child bitmaps
		// in parent-before-child order onto the SDL surface.
		private void RecompositeTopLevel(Hwnd topHwnd)
		{
			if (topHwnd?.whole_window == IntPtr.Zero || topHwnd.whole_window.ToInt32() >= 0x10000000)
				return;

			IntPtr topHandle = topHwnd.Handle;
			
			// Don't composite until the top-level window has painted its background
			if (!topLevelBitmaps.ContainsKey(topHandle))
				return;

			IntPtr surfacePtr = SDL3.SDL_GetWindowSurface(topHwnd.whole_window);
			if (surfacePtr == IntPtr.Zero)
				return;

			SDL_Surface surface = Marshal.PtrToStructure<SDL_Surface>(surfacePtr);

			unsafe
			{
				uint* dstPixels = (uint*)surface.pixels.ToPointer();
				int dstStride = surface.pitch / 4;

				// Step 1: Copy top-level background bitmap to surface (ARGB → XBGR)
				if (topLevelBitmaps.TryGetValue(topHandle, out Bitmap bgBmp))
				{
					var bgData = bgBmp.LockBits(new Rectangle(0, 0, bgBmp.Width, bgBmp.Height),
						System.Drawing.Imaging.ImageLockMode.ReadOnly,
						System.Drawing.Imaging.PixelFormat.Format32bppArgb);
					try
					{
						uint* bgSrc = (uint*)bgData.Scan0.ToPointer();
						int bgStride = bgData.Stride / 4;
						int w = Math.Min(bgBmp.Width, surface.w);
						int h = Math.Min(bgBmp.Height, surface.h);
						for (int y = 0; y < h; y++)
						{
							int srcRow = y * bgStride;
							int dstRow = y * dstStride;
							for (int x = 0; x < w; x++)
								dstPixels[dstRow + x] = ArgbToXbgr(bgSrc[srcRow + x]);
						}
					}
					finally { bgBmp.UnlockBits(bgData); }
				}

				// Step 2: Composite all child bitmaps in Z-order (ARGB → XBGR)
				if (childBitmaps.ContainsKey(topHandle))
				{
					var sortedChildren = new System.Collections.Generic.List<IntPtr>();
					CollectChildrenBreadthFirst(topHwnd, childBitmaps[topHandle], sortedChildren);

					foreach (IntPtr childHandle in sortedChildren)
					{
						if (!childBitmaps[topHandle].TryGetValue(childHandle, out Bitmap childBmp))
							continue;
						Hwnd childHwnd = Hwnd.ObjectFromHandle(childHandle);
						if (childHwnd == null || !childHwnd.visible)
							continue;

						// Calculate absolute position relative to top-level
						int cx = childHwnd.x, cy = childHwnd.y;
						Hwnd tp = childHwnd.parent;
						while (tp != null && tp.Handle != topHandle)
						{
							cx += tp.x; cy += tp.y;
							tp = tp.parent;
						}

						// Clip to surface bounds
						int srcX = Math.Max(0, -cx);
						int srcY = Math.Max(0, -cy);
						int dstX = Math.Max(0, cx);
						int dstY = Math.Max(0, cy);
						int copyW = Math.Min(childBmp.Width - srcX, surface.w - dstX);
						int copyH = Math.Min(childBmp.Height - srcY, surface.h - dstY);
						if (copyW <= 0 || copyH <= 0)
							continue;

						var childData = childBmp.LockBits(new Rectangle(0, 0, childBmp.Width, childBmp.Height),
							System.Drawing.Imaging.ImageLockMode.ReadOnly,
							System.Drawing.Imaging.PixelFormat.Format32bppArgb);
						try
						{
							uint* cSrc = (uint*)childData.Scan0.ToPointer();
							int cStride = childData.Stride / 4;
							for (int y = 0; y < copyH; y++)
							{
								int srcRow = (srcY + y) * cStride + srcX;
								int dstRow = (dstY + y) * dstStride + dstX;
								for (int x = 0; x < copyW; x++)
									dstPixels[dstRow + x] = ArgbToXbgr(cSrc[srcRow + x]);
							}
						}
						finally { childBmp.UnlockBits(childData); }
					}
				}

				// Step 3: Draw caret (blinking cursor) if visible
				if (Caret.Visible && Caret.On && Caret.Hwnd != IntPtr.Zero)
				{
					Hwnd caretHwnd = Hwnd.ObjectFromHandle(Caret.Hwnd);
					if (caretHwnd != null)
					{
						// Calculate absolute position of caret relative to top-level
						int caretAbsX = Caret.X, caretAbsY = Caret.Y;
						Hwnd tp = caretHwnd;
						while (tp != null && tp.Handle != topHandle)
						{
							caretAbsX += tp.x;
							caretAbsY += tp.y;
							tp = tp.parent;
						}
						// Only draw if this caret belongs to a child of this top-level
						if (tp != null)
						{
							int caretW = Math.Max(1, Caret.Width);
							for (int y = 0; y < Caret.Height && (caretAbsY + y) < surface.h; y++)
							{
								int row = (caretAbsY + y) * dstStride;
								for (int x = 0; x < caretW && (caretAbsX + x) < surface.w; x++)
								{
									if (caretAbsX + x >= 0 && caretAbsY + y >= 0)
										dstPixels[row + caretAbsX + x] ^= 0x00FFFFFFu;
								}
							}
						}
					}
				}
			}

			SDL3.SDL_UpdateWindowSurface(topHwnd.whole_window);
		}

		// Collect child handles in depth-first pre-order (parents before children)
		private void CollectChildrenBreadthFirst(Hwnd parent, Dictionary<IntPtr, Bitmap> bitmaps, System.Collections.Generic.List<IntPtr> result)
		{
			if (parent.children == null) return;
			foreach (Hwnd child in parent.children)
			{
				if (bitmaps.ContainsKey(child.Handle))
					result.Add(child.Handle);
				CollectChildrenBreadthFirst(child, bitmaps, result);
			}
		}

		// Helper method to create Graphics from window handle for SDL3
		// This is needed because Graphics.FromHwnd() is not implemented on non-Windows platforms
		internal static Graphics CreateGraphicsForWindow(IntPtr handle)
		{
			Hwnd hwnd = Hwnd.ObjectFromHandle(handle);
			if (hwnd == null || hwnd.whole_window == IntPtr.Zero)
				return null;

			IntPtr surfacePtr = SDL3.SDL_GetWindowSurface(hwnd.whole_window);
			if (surfacePtr != IntPtr.Zero)
			{
				SDL_Surface surface = Marshal.PtrToStructure<SDL_Surface>(surfacePtr);
				
				// Create a managed bitmap (ARGB format for GDI+)
				Bitmap bmp = new Bitmap(Math.Max(1, surface.w), Math.Max(1, surface.h),
					System.Drawing.Imaging.PixelFormat.Format32bppArgb);
				return Graphics.FromImage(bmp);
			}
			else
			{
				// Fallback: create a bitmap with window dimensions
				Bitmap bmp = new Bitmap(Math.Max(1, hwnd.width), Math.Max(1, hwnd.height));
				return Graphics.FromImage(bmp);
			}
		}
		#endregion

		#region Message Loop
		internal override IntPtr DefWndProc(ref Message msg)
		{
			return IntPtr.Zero;
		}

		internal override void HandleException(Exception e)
		{
			Console.Error.WriteLine("Exception in message loop: " + e);
		}

		internal override void DoEvents()
		{
			SDL3.SDL_PumpEvents();

			SDL_Event ev;
			while (SDL3.SDL_PollEvent(out ev))
			{
				TranslateSDLEvent(ref ev);
			}

			ProcessTimers();

			MSG msg = new MSG();
			while (PeekMessage(null, ref msg, IntPtr.Zero, 0, 0, (uint)PeekMessageFlags.PM_REMOVE))
			{
				TranslateMessage(ref msg);
				DispatchMessage(ref msg);
			}
		}

		internal override bool PeekMessage(object queue_id, ref MSG msg, IntPtr hWnd, int wFilterMin, int wFilterMax, uint flags)
		{
			// First process SDL events
			SDL3.SDL_PumpEvents();
			SDL_Event ev;
			while (SDL3.SDL_PollEvent(out ev))
			{
				TranslateSDLEvent(ref ev);
			}

			ProcessTimers();

			lock (messageQueue)
			{
				if (messageQueue.Count > 0)
				{
					msg = messageQueue.Peek();
					if ((flags & (uint)PeekMessageFlags.PM_REMOVE) != 0)
					{
						messageQueue.Dequeue();
					}
					return true;
				}
			}

			return false;
		}

		internal override void PostQuitMessage(int exitCode)
		{
			PostQuitMessage();
		}

		internal override bool GetMessage(object queue_id, ref MSG msg, IntPtr hWnd, int wFilterMin, int wFilterMax)
		{
			// Process SDL events
			SDL3.SDL_PumpEvents();
			SDL_Event ev;
			while (SDL3.SDL_PollEvent(out ev))
			{
				TranslateSDLEvent(ref ev);
			}

			ProcessTimers();

			lock (messageQueue)
			{
				if (messageQueue.Count > 0)
				{
					msg = messageQueue.Dequeue();
					if (msg.message == Msg.WM_QUIT)
						return false;
					return true;
				}
			}

			// Fire idle event
			if (Idle != null)
			{
				Idle(this, EventArgs.Empty);
			}

			// No message available — return a no-op message instead of blocking.
			// On Emscripten, blocking here would prevent browser input events
			// from being delivered by DOM event listeners.
			msg = new MSG();
			msg.message = Msg.WM_NULL;
			return true;
		}

		internal override bool TranslateMessage(ref MSG msg)
		{
			// SDL3 TEXT_INPUT events handle WM_CHAR generation for printable
			// characters.  We still need to generate WM_CHAR for control
			// characters (backspace, enter, etc.) that TEXT_INPUT doesn't cover.
			if (msg.message == Msg.WM_KEYDOWN)
			{
				Keys key = (Keys)(msg.wParam.ToInt32()) & Keys.KeyCode;
				char c = '\0';
				switch (key)
				{
					case Keys.Back: c = (char)8; break;
					case Keys.Return: c = (char)13; break;
					case Keys.Tab: c = (char)9; break;
				}
				if (c != '\0')
				{
					PostMessage(msg.hwnd, Msg.WM_CHAR, (IntPtr)c, msg.lParam);
				}
			}
			return true;
		}

		private char KeyToChar(Keys key)
		{
			Keys baseKey = key & Keys.KeyCode;
			bool shift = (modifierKeys & Keys.Shift) != 0;

			// Letters
			if (baseKey >= Keys.A && baseKey <= Keys.Z)
			{
				char c = (char)('a' + (baseKey - Keys.A));
				return shift ? char.ToUpper(c) : c;
			}

			// Numbers
			if (baseKey >= Keys.D0 && baseKey <= Keys.D9)
			{
				if (shift)
				{
					char[] shiftChars = { ')', '!', '@', '#', '$', '%', '^', '&', '*', '(' };
					return shiftChars[baseKey - Keys.D0];
				}
				return (char)('0' + (baseKey - Keys.D0));
			}

			// Special keys
			switch (baseKey)
			{
				case Keys.Space: return ' ';
				case Keys.Return: return '\r';
				case Keys.Tab: return '\t';
				default: return (char)0;
			}
		}

		internal override IntPtr DispatchMessage(ref MSG msg)
		{
			IntPtr result = IntPtr.Zero;

			if (msg.hwnd != IntPtr.Zero)
			{
				result = NativeWindow.WndProc(msg.hwnd, msg.message, msg.wParam, msg.lParam);
			}

			return result;
		}

		private void TranslateSDLEvent(ref SDL_Event ev)
		{
			switch (ev.type)
			{
				case SDL_EventType.SDL_EVENT_QUIT:
					PostQuitMessage();
					break;

				case SDL_EventType.SDL_EVENT_WINDOW_CLOSE_REQUESTED:
					{
						Hwnd hwnd = GetHwndFromWindowId(ev.window.windowID);
						if (hwnd != null)
						{
							PostMessage(hwnd.Handle, Msg.WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
						}
					}
					break;

				case SDL_EventType.SDL_EVENT_WINDOW_EXPOSED:
					{
						Hwnd hwnd = GetHwndFromWindowId(ev.window.windowID);
						if (hwnd != null)
						{
							Invalidate(hwnd.Handle, Rectangle.Empty, true);
						}
					}
					break;

				case SDL_EventType.SDL_EVENT_WINDOW_RESIZED:
					{
						Hwnd hwnd = GetHwndFromWindowId(ev.window.windowID);
						if (hwnd != null)
						{
							hwnd.width = ev.window.data1;
							hwnd.height = ev.window.data2;
							PostMessage(hwnd.Handle, Msg.WM_SIZE, IntPtr.Zero, 
								(IntPtr)((ev.window.data2 << 16) | ev.window.data1));
						}
					}
					break;

				case SDL_EventType.SDL_EVENT_WINDOW_MOVED:
					{
						Hwnd hwnd = GetHwndFromWindowId(ev.window.windowID);
						if (hwnd != null)
						{
							hwnd.x = ev.window.data1;
							hwnd.y = ev.window.data2;
							PostMessage(hwnd.Handle, Msg.WM_MOVE, IntPtr.Zero,
								(IntPtr)((ev.window.data2 << 16) | ev.window.data1));
						}
					}
					break;

				case SDL_EventType.SDL_EVENT_WINDOW_FOCUS_GAINED:
					{
						Hwnd hwnd = GetHwndFromWindowId(ev.window.windowID);
						if (hwnd != null)
						{
							IntPtr oldActive = ActiveWindow;
							ActiveWindow = hwnd.Handle;
							FocusWindow = hwnd.Handle;

							if (oldActive != IntPtr.Zero && oldActive != hwnd.Handle)
							{
								PostMessage(oldActive, Msg.WM_KILLFOCUS, hwnd.Handle, IntPtr.Zero);
								PostMessage(oldActive, Msg.WM_ACTIVATE, (IntPtr)WindowActiveFlags.WA_INACTIVE, hwnd.Handle);
							}

							PostMessage(hwnd.Handle, Msg.WM_SETFOCUS, oldActive, IntPtr.Zero);
							PostMessage(hwnd.Handle, Msg.WM_ACTIVATE, (IntPtr)WindowActiveFlags.WA_ACTIVE, oldActive);
						}
					}
					break;

				case SDL_EventType.SDL_EVENT_WINDOW_FOCUS_LOST:
					{
						Hwnd hwnd = GetHwndFromWindowId(ev.window.windowID);
						if (hwnd != null)
						{
							if (FocusWindow == hwnd.Handle)
								FocusWindow = IntPtr.Zero;
							if (ActiveWindow == hwnd.Handle)
								ActiveWindow = IntPtr.Zero;

							PostMessage(hwnd.Handle, Msg.WM_KILLFOCUS, IntPtr.Zero, IntPtr.Zero);
							PostMessage(hwnd.Handle, Msg.WM_ACTIVATE, (IntPtr)WindowActiveFlags.WA_INACTIVE, IntPtr.Zero);
						}
					}
					break;

				case SDL_EventType.SDL_EVENT_WINDOW_MINIMIZED:
					{
						Hwnd hwnd = GetHwndFromWindowId(ev.window.windowID);
						if (hwnd != null)
						{
							PostMessage(hwnd.Handle, Msg.WM_SIZE, (IntPtr)1, IntPtr.Zero);
						}
					}
					break;

				case SDL_EventType.SDL_EVENT_WINDOW_MAXIMIZED:
					{
						Hwnd hwnd = GetHwndFromWindowId(ev.window.windowID);
						if (hwnd != null)
						{
							PostMessage(hwnd.Handle, Msg.WM_SIZE, (IntPtr)2, IntPtr.Zero);
						}
					}
					break;

				case SDL_EventType.SDL_EVENT_WINDOW_RESTORED:
					{
						Hwnd hwnd = GetHwndFromWindowId(ev.window.windowID);
						if (hwnd != null)
						{
							PostMessage(hwnd.Handle, Msg.WM_SIZE, IntPtr.Zero, IntPtr.Zero);
						}
					}
					break;

				case SDL_EventType.SDL_EVENT_KEY_DOWN:
				case SDL_EventType.SDL_EVENT_KEY_UP:
					{
						// Send keyboard events to the focused window, not the SDL window
						IntPtr targetHandle = FocusWindow != IntPtr.Zero ? FocusWindow : GetHwndFromWindowId(ev.key.windowID)?.Handle ?? IntPtr.Zero;
						if (targetHandle != IntPtr.Zero)
						{
							UpdateModifierKeys();
							Keys key = KeyFromSDL(ev.key.scancode, ev.key.mod);
							Msg msgType = ev.key.down != 0 ? Msg.WM_KEYDOWN : Msg.WM_KEYUP;
							
							int lParam = 1; // repeat count
							lParam |= ((int)ev.key.scancode & 0xFF) << 16;
							if (ev.key.down == 0) lParam |= (1 << 30) | (1 << 31);
							
							PostMessage(targetHandle, msgType, (IntPtr)(int)key, (IntPtr)lParam);
						}
					}
					break;

				case SDL_EventType.SDL_EVENT_TEXT_INPUT:
					{
						IntPtr targetHandle = FocusWindow != IntPtr.Zero ? FocusWindow : GetHwndFromWindowId(ev.text.windowID)?.Handle ?? IntPtr.Zero;
						if (targetHandle != IntPtr.Zero)
						{
							string text = ev.text.text != IntPtr.Zero ? Marshal.PtrToStringAnsi(ev.text.text) : null;
							if (!string.IsNullOrEmpty(text))
							{
								foreach (char c in text)
								{
									PostMessage(targetHandle, Msg.WM_CHAR, (IntPtr)c, IntPtr.Zero);
								}
							}
						}
					}
					break;

				case SDL_EventType.SDL_EVENT_MOUSE_MOTION:
					{
						Hwnd hwnd = GetHwndFromWindowId(ev.motion.windowID);
						if (hwnd != null)
						{
							UpdateMouseState();
							int mx = (int)ev.motion.x;
							int my = (int)ev.motion.y;
							int childX, childY;
							Hwnd target = HitTestVirtualChildren(hwnd, mx, my, out childX, out childY);
							int lParam = (int)((ushort)childX | ((ushort)childY << 16));
							IntPtr wParam = MakeMouseWParam(mouseButtons, modifierKeys);
							PostMessage(target.Handle, Msg.WM_MOUSEMOVE, wParam, (IntPtr)lParam);
						}
					}
					break;

				case SDL_EventType.SDL_EVENT_MOUSE_BUTTON_DOWN:
				case SDL_EventType.SDL_EVENT_MOUSE_BUTTON_UP:
					{
						Hwnd hwnd = GetHwndFromWindowId(ev.button.windowID);
						if (hwnd != null)
						{
							UpdateMouseState();
							MouseButtons button = MouseButtonFromSDL(ev.button.button);
							bool down = ev.button.down != 0;
							int mx = (int)ev.button.x;
							int my = (int)ev.button.y;
							int childX, childY;
							Hwnd target = HitTestVirtualChildren(hwnd, mx, my, out childX, out childY);
							int lParam = (int)((ushort)childX | ((ushort)childY << 16));
							// For DOWN events, include the pressed button in wParam
							// (SDL_GetGlobalMouseState may not work on WASM)
							MouseButtons effectiveButtons = mouseButtons;
							if (down)
								effectiveButtons |= button;
							else
								effectiveButtons &= ~button;
							IntPtr wParam = MakeMouseWParam(effectiveButtons, modifierKeys);

							Msg msgType;
							// On Windows, a double-click replaces the second WM_xBUTTONDOWN
							// with WM_xBUTTONDBLCLK rather than sending both.
							bool isDblClk = down && ev.button.clicks >= 2;
							if (ev.button.button == 1) // Left
								msgType = down ? (isDblClk ? Msg.WM_LBUTTONDBLCLK : Msg.WM_LBUTTONDOWN) : Msg.WM_LBUTTONUP;
							else if (ev.button.button == 2) // Middle
								msgType = down ? (isDblClk ? Msg.WM_MBUTTONDBLCLK : Msg.WM_MBUTTONDOWN) : Msg.WM_MBUTTONUP;
							else if (ev.button.button == 3) // Right
								msgType = down ? (isDblClk ? Msg.WM_RBUTTONDBLCLK : Msg.WM_RBUTTONDOWN) : Msg.WM_RBUTTONUP;
							else // X buttons
								msgType = down ? (isDblClk ? Msg.WM_LBUTTONDBLCLK : Msg.WM_LBUTTONDOWN) : Msg.WM_LBUTTONUP;

							PostMessage(target.Handle, msgType, wParam, (IntPtr)lParam);
						}
					}
					break;

				case SDL_EventType.SDL_EVENT_MOUSE_WHEEL:
					{
						Hwnd hwnd = GetHwndFromWindowId(ev.wheel.windowID);
						if (hwnd != null)
						{
							UpdateMouseState();
							int delta = (int)(ev.wheel.y * 120);
							int mx = (int)ev.wheel.mouse_x;
							int my = (int)ev.wheel.mouse_y;
							int childX, childY;
							Hwnd target = HitTestVirtualChildren(hwnd, mx, my, out childX, out childY);
							int lParam = (int)((ushort)childX | ((ushort)childY << 16));
							IntPtr wParam = (IntPtr)((delta << 16) | ((int)mouseButtons & 0xFFFF));
							PostMessage(target.Handle, Msg.WM_MOUSEWHEEL, wParam, (IntPtr)lParam);
						}
					}
					break;

				case SDL_EventType.SDL_EVENT_WINDOW_MOUSE_ENTER:
					{
						Hwnd hwnd = GetHwndFromWindowId(ev.window.windowID);
						if (hwnd != null)
						{
							PostMessage(hwnd.Handle, Msg.WM_MOUSE_ENTER, IntPtr.Zero, IntPtr.Zero);
						}
					}
					break;

				case SDL_EventType.SDL_EVENT_WINDOW_MOUSE_LEAVE:
					{
						Hwnd hwnd = GetHwndFromWindowId(ev.window.windowID);
						if (hwnd != null)
						{
							PostMessage(hwnd.Handle, Msg.WM_MOUSELEAVE, IntPtr.Zero, IntPtr.Zero);
						}
					}
					break;
			}
		}
		#endregion

		#region Messages
		internal override IntPtr SendMessage(IntPtr hwnd, Msg message, IntPtr wParam, IntPtr lParam)
		{
			return NativeWindow.WndProc(hwnd, message, wParam, lParam);
		}

		internal override bool PostMessage(IntPtr hwnd, Msg message, IntPtr wParam, IntPtr lParam)
		{
			MSG msg = new MSG();
			msg.hwnd = hwnd;
			msg.message = message;
			msg.wParam = wParam;
			msg.lParam = lParam;
			msg.pt = new POINT((int)mousePosition.X, (int)mousePosition.Y);
			msg.time = (uint)(SDL3.SDL_GetTicks() & 0xFFFFFFFF);

			lock (messageQueue)
			{
				messageQueue.Enqueue(msg);
			}

			return true;
		}

		internal override int SendInput(IntPtr hwnd, Queue keys)
		{
			int count = 0;
			while (keys.Count > 0)
			{
				MSG msg = (MSG)keys.Dequeue();
				SendMessage(hwnd, msg.message, msg.wParam, msg.lParam);
				count++;
			}
			return count;
		}
		#endregion

		#region Cursor
		internal override void SetCursor(IntPtr hwnd, IntPtr cursor)
		{
			if (cursor != IntPtr.Zero)
			{
				SDL3.SDL_SetCursor(cursor);
				LastCursorHandle = cursor;
			}
			LastCursorWindow = hwnd;
		}

		internal override void ShowCursor(bool show)
		{
			if (show)
				SDL3.SDL_ShowCursor();
			else
				SDL3.SDL_HideCursor();
		}

		internal override void OverrideCursor(IntPtr cursor)
		{
			OverrideCursorHandle = cursor;
			if (cursor != IntPtr.Zero)
				SDL3.SDL_SetCursor(cursor);
		}

		internal override IntPtr DefineCursor(Bitmap bitmap, Bitmap mask, Color cursor_pixel, Color mask_pixel, int xHotSpot, int yHotSpot)
		{
			// Create cursor from bitmap
			if (bitmap == null)
				return IntPtr.Zero;

			int width = bitmap.Width;
			int height = bitmap.Height;

			byte[] data = new byte[(width + 7) / 8 * height];
			byte[] maskData = new byte[(width + 7) / 8 * height];

			for (int y = 0; y < height; y++)
			{
				for (int x = 0; x < width; x++)
				{
					Color pixel = bitmap.GetPixel(x, y);
					int byteIndex = (y * ((width + 7) / 8)) + (x / 8);
					byte bit = (byte)(0x80 >> (x % 8));

					if (pixel.ToArgb() == cursor_pixel.ToArgb())
						data[byteIndex] |= bit;

					if (mask != null)
					{
						Color maskPixel = mask.GetPixel(x, y);
						if (maskPixel.ToArgb() == mask_pixel.ToArgb())
							maskData[byteIndex] |= bit;
					}
					else
					{
						maskData[byteIndex] |= bit;
					}
				}
			}

			IntPtr dataPtr = Marshal.AllocHGlobal(data.Length);
			IntPtr maskPtr = Marshal.AllocHGlobal(maskData.Length);
			Marshal.Copy(data, 0, dataPtr, data.Length);
			Marshal.Copy(maskData, 0, maskPtr, maskData.Length);

			IntPtr cursor = SDL3.SDL_CreateCursor(dataPtr, maskPtr, width, height, xHotSpot, yHotSpot);

			Marshal.FreeHGlobal(dataPtr);
			Marshal.FreeHGlobal(maskPtr);

			return cursor;
		}

		internal override IntPtr DefineStdCursor(StdCursor id)
		{
			if (stdCursors.TryGetValue(id, out IntPtr cursor))
				return cursor;
			return SDL3.SDL_GetDefaultCursor();
		}

		internal override Bitmap DefineStdCursorBitmap(StdCursor id)
		{
			// Return a simple cursor bitmap
			Bitmap bmp = new Bitmap(16, 16);
			using (Graphics g = Graphics.FromImage(bmp))
			{
				g.Clear(Color.White);
				g.DrawLine(Pens.Black, 0, 0, 15, 15);
				g.DrawLine(Pens.Black, 0, 0, 0, 15);
				g.DrawLine(Pens.Black, 0, 0, 10, 0);
			}
			return bmp;
		}

		internal override void DestroyCursor(IntPtr cursor)
		{
			if (cursor != IntPtr.Zero)
				SDL3.SDL_DestroyCursor(cursor);
		}

		internal override void GetCursorInfo(IntPtr cursor, out int width, out int height, out int hotspot_x, out int hotspot_y)
		{
			// SDL3 doesn't provide cursor info, use defaults
			width = 16;
			height = 16;
			hotspot_x = 0;
			hotspot_y = 0;
		}

		internal override void GetCursorPos(IntPtr hwnd, out int x, out int y)
		{
			float fx, fy;
			if (hwnd != IntPtr.Zero)
			{
				Hwnd h = Hwnd.ObjectFromHandle(hwnd);
				if (h?.whole_window != IntPtr.Zero)
				{
					SDL3.SDL_GetMouseState(out fx, out fy);
					x = (int)fx;
					y = (int)fy;
					return;
				}
			}
			
			SDL3.SDL_GetGlobalMouseState(out fx, out fy);
			x = (int)fx;
			y = (int)fy;
		}

		internal override void SetCursorPos(IntPtr hwnd, int x, int y)
		{
			if (hwnd != IntPtr.Zero)
			{
				Hwnd h = Hwnd.ObjectFromHandle(hwnd);
				if (h?.whole_window != IntPtr.Zero)
				{
					SDL3.SDL_WarpMouseInWindow(h.whole_window, x, y);
					return;
				}
			}
			SDL3.SDL_WarpMouseGlobal(x, y);
		}
		#endregion

		#region Coordinate Conversion
		internal override void ScreenToClient(IntPtr handle, ref int x, ref int y)
		{
			Hwnd hwnd = Hwnd.ObjectFromHandle(handle);
			if (hwnd == null)
				return;

			int wx, wy;
			if (hwnd.whole_window != IntPtr.Zero)
			{
				SDL3.SDL_GetWindowPosition(hwnd.whole_window, out wx, out wy);
				x -= wx;
				y -= wy;
			}
		}

		internal override void ClientToScreen(IntPtr handle, ref int x, ref int y)
		{
			Hwnd hwnd = Hwnd.ObjectFromHandle(handle);
			if (hwnd == null)
				return;

			int wx, wy;
			if (hwnd.whole_window != IntPtr.Zero)
			{
				SDL3.SDL_GetWindowPosition(hwnd.whole_window, out wx, out wy);
				x += wx;
				y += wy;
			}
		}
		#endregion

		#region Mouse Grab
		internal override void GrabWindow(IntPtr hwnd, IntPtr ConfineToHwnd)
		{
			Hwnd h = Hwnd.ObjectFromHandle(hwnd);
			if (h?.whole_window != IntPtr.Zero)
			{
				if (h.whole_window.ToInt32() < 0x10000000)
					SDL3.SDL_SetWindowMouseGrab(h.whole_window, true);
				grabbedWindow = hwnd;
			}
		}

		internal override void GrabInfo(out IntPtr hwnd, out bool GrabConfined, out Rectangle GrabArea)
		{
			hwnd = grabbedWindow;
			GrabConfined = false;
			GrabArea = Rectangle.Empty;
		}

		internal override void UngrabWindow(IntPtr hwnd)
		{
			Hwnd h = Hwnd.ObjectFromHandle(hwnd);
			if (h?.whole_window != IntPtr.Zero && h.whole_window.ToInt32() < 0x10000000)
			{
				SDL3.SDL_SetWindowMouseGrab(h.whole_window, false);
			}
			grabbedWindow = IntPtr.Zero;
		}
		#endregion

		#region Caret
		internal override void CreateCaret(IntPtr hwnd, int width, int height)
		{
			Caret.Hwnd = hwnd;
			Caret.Width = width;
			Caret.Height = height;
			Caret.On = true;
			Caret.Visible = false;
		}

		internal override void DestroyCaret(IntPtr hwnd)
		{
			if (Caret.Hwnd == hwnd)
			{
				Caret.Timer.Stop();
				Caret.Hwnd = IntPtr.Zero;
				Caret.Visible = false;
			}
		}

		internal override void SetCaretPos(IntPtr hwnd, int x, int y)
		{
			if (Caret.Hwnd == hwnd)
			{
				Caret.X = x;
				Caret.Y = y;
			}
		}

		internal override void CaretVisible(IntPtr hwnd, bool visible)
		{
			if (Caret.Hwnd == hwnd)
			{
				Caret.Visible = visible;
				if (visible)
				{
					Caret.On = true;
					Caret.Timer.Start();
				}
				else
				{
					Caret.Timer.Stop();
				}
			}
		}
		#endregion

		#region Timer
		internal override void SendAsyncMethod(AsyncMethodData method)
		{
			MSG msg = new MSG();
			msg.hwnd = IntPtr.Zero;
			msg.message = Msg.WM_ASYNC_MESSAGE;
			GCHandle handle = GCHandle.Alloc(method);
			msg.wParam = IntPtr.Zero;
			msg.lParam = GCHandle.ToIntPtr(handle);

			lock (messageQueue)
			{
				messageQueue.Enqueue(msg);
			}
		}

		internal override void SetTimer(Timer timer)
		{
			lock (timerList)
			{
				if (!timerList.Contains(timer))
					timerList.Add(timer);
			}
		}

		internal override void KillTimer(Timer timer)
		{
			lock (timerList)
			{
				timerList.Remove(timer);
			}
		}
		#endregion

		#region Clipboard
		internal override void ClipboardClose(IntPtr handle)
		{
			// Nothing to do
		}

		internal override IntPtr ClipboardOpen(bool primary_selection)
		{
			clipboardSerial++;
			return (IntPtr)clipboardSerial;
		}

		internal override int ClipboardGetID(IntPtr handle, string format)
		{
			return format.GetHashCode();
		}

		internal override void ClipboardStore(IntPtr handle, object obj, int id, XplatUI.ObjectToClipboard converter, bool copy)
		{
			if (obj is string str)
			{
				SDL3.SDL_SetClipboardText(str);
			}
			clipboardData = obj;
		}

		internal override int[] ClipboardAvailableFormats(IntPtr handle)
		{
			List<int> formats = new List<int>();
			if (SDL3.SDL_HasClipboardText())
			{
				formats.Add((int)ClipboardFormats.CF_TEXT);
				formats.Add((int)ClipboardFormats.CF_UNICODETEXT);
			}
			return formats.ToArray();
		}

		internal override object ClipboardRetrieve(IntPtr handle, int id, XplatUI.ClipboardToObject converter)
		{
			if (id == (int)ClipboardFormats.CF_TEXT || id == (int)ClipboardFormats.CF_UNICODETEXT)
			{
				IntPtr textPtr = SDL3.SDL_GetClipboardText();
				if (textPtr != IntPtr.Zero)
				{
					string text = Marshal.PtrToStringAnsi(textPtr);
					SDL3.SDL_free(textPtr);
					return text;
				}
			}
			return null;
		}
		#endregion

		#region Scrolling
		internal override void ScrollWindow(IntPtr hwnd, Rectangle rectangle, int XAmount, int YAmount, bool with_children)
		{
			Invalidate(hwnd, rectangle, true);
		}

		internal override void ScrollWindow(IntPtr hwnd, int XAmount, int YAmount, bool with_children)
		{
			Hwnd h = Hwnd.ObjectFromHandle(hwnd);
			if (h != null)
			{
				Invalidate(hwnd, new Rectangle(0, 0, h.width, h.height), true);
			}
		}
		#endregion

		#region Misc Window Operations
		internal override bool SetZOrder(IntPtr hWnd, IntPtr AfterhWnd, bool Top, bool Bottom)
		{
			Hwnd hwnd = Hwnd.ObjectFromHandle(hWnd);
			if (hwnd?.whole_window == IntPtr.Zero)
				return false;

			if (Top)
				SDL3.SDL_RaiseWindow(hwnd.whole_window);

			return true;
		}

		internal override bool SetTopmost(IntPtr hWnd, bool Enabled)
		{
			Hwnd hwnd = Hwnd.ObjectFromHandle(hWnd);
			if (hwnd?.whole_window == IntPtr.Zero)
				return false;

			hwnd.topmost = Enabled;
			SDL3.SDL_SetWindowAlwaysOnTop(hwnd.whole_window, Enabled);
			return true;
		}

		internal override bool SetOwner(IntPtr hWnd, IntPtr hWndOwner)
		{
			Hwnd hwnd = Hwnd.ObjectFromHandle(hWnd);
			Hwnd owner = Hwnd.ObjectFromHandle(hWndOwner);
			if (hwnd != null)
			{
				hwnd.owner = owner;
				return true;
			}
			return false;
		}

		internal override bool CalculateWindowRect(ref Rectangle ClientRect, CreateParams cp, Menu menu, out Rectangle WindowRect)
		{
			WindowRect = ClientRect;
			return true;
		}

		internal override Region GetClipRegion(IntPtr hwnd)
		{
			Hwnd h = Hwnd.ObjectFromHandle(hwnd);
			return h?.user_clip;
		}

		internal override void SetClipRegion(IntPtr hwnd, Region region)
		{
			Hwnd h = Hwnd.ObjectFromHandle(hwnd);
			if (h != null)
				h.user_clip = region;
		}

		internal override void SetIcon(IntPtr handle, Icon icon)
		{
			// SDL3 window icons require surface creation - stub for now
		}

		internal override void RequestNCRecalc(IntPtr hwnd)
		{
			InvalidateNC(hwnd);
		}

		internal override void ResetMouseHover(IntPtr hwnd)
		{
			// Nothing to do
		}

		internal override void RequestAdditionalWM_NCMessages(IntPtr hwnd, bool hover, bool leave)
		{
			// Nothing to do
		}

		internal override object StartLoop(Thread thread)
		{
			return null;
		}

		internal override void EndLoop(Thread thread)
		{
		}

		internal override void RaiseIdle(EventArgs e)
		{
			if (Idle != null)
				Idle(this, e);
		}

		internal override void BeginMoveResize(IntPtr handle)
		{
			// SDL3 doesn't have window manager driven resize/move
		}

		internal override void EnableThemes()
		{
			themes_enabled = true;
		}

		internal override void GetDisplaySize(out Size size)
		{
			size = displaySize;
		}

		internal override void AudibleAlert(AlertType alert)
		{
			// No beep support in SDL3 directly
		}

		internal override bool GetFontMetrics(Graphics g, Font font, out int ascent, out int descent)
		{
			FontFamily ff = font.FontFamily;
			ascent = ff.GetCellAscent(font.Style);
			descent = ff.GetCellDescent(font.Style);
			return true;
		}

		internal override Point GetMenuOrigin(IntPtr hwnd)
		{
			return Point.Empty;
		}

		internal override void MenuToScreen(IntPtr hwnd, ref int x, ref int y)
		{
			ClientToScreen(hwnd, ref x, ref y);
		}

		internal override void ScreenToMenu(IntPtr hwnd, ref int x, ref int y)
		{
			ScreenToClient(hwnd, ref x, ref y);
		}
		#endregion

		#region Drawing Support
		internal override void DrawReversibleLine(Point start, Point end, Color backColor)
		{
			// XOR drawing not directly supported in SDL3
		}

		internal override void DrawReversibleRectangle(IntPtr handle, Rectangle rect, int line_width)
		{
			// XOR drawing not directly supported in SDL3
		}

		internal override void FillReversibleRectangle(Rectangle rectangle, Color backColor)
		{
			// XOR drawing not directly supported in SDL3
		}

		internal override void DrawReversibleFrame(Rectangle rectangle, Color backColor, FrameStyle style)
		{
			// XOR drawing not directly supported in SDL3
		}

		internal override SizeF GetAutoScaleSize(Font font)
		{
			using (Graphics g = Graphics.FromImage(new Bitmap(1, 1)))
			{
				float width = g.MeasureString("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz1234567890", font).Width / 62;
				return new SizeF(width, font.Height);
			}
		}
		#endregion

		#region System Tray
		internal override bool SystrayAdd(IntPtr hwnd, string tip, Icon icon, out ToolTip tt)
		{
			tt = null;
			return false; // Not supported
		}

		internal override bool SystrayChange(IntPtr hwnd, string tip, Icon icon, ref ToolTip tt)
		{
			return false; // Not supported
		}

		internal override void SystrayRemove(IntPtr hwnd, ref ToolTip tt)
		{
			// Not supported
		}

		internal override void SystrayBalloon(IntPtr hwnd, int timeout, string title, string text, ToolTipIcon icon)
		{
			// Not supported
		}
		#endregion

		#region Properties
		internal override int CaptionHeight
		{
			get { return 22; }
		}

		internal override Size CursorSize
		{
			get { return new Size(16, 16); }
		}

		internal override bool DragFullWindows
		{
			get { return true; }
		}

		internal override Size DragSize
		{
			get { return new Size(4, 4); }
		}

		internal override Size FrameBorderSize
		{
			get { return new Size(4, 4); }
		}

		internal override Size IconSize
		{
			get { return new Size(32, 32); }
		}

		internal override Size MaxWindowTrackSize
		{
			get { return new Size(displaySize.Width, displaySize.Height); }
		}

		internal override bool MenuAccessKeysUnderlined
		{
			get { return true; }
		}

		internal override Size MinimizedWindowSpacingSize
		{
			get { return new Size(160, 24); }
		}

		internal override Size MinimumWindowSize
		{
			get { return new Size(100, 28); }
		}

		internal override Size SmallIconSize
		{
			get { return new Size(16, 16); }
		}

		internal override int MouseButtonCount
		{
			get { return 5; }
		}

		internal override bool MouseButtonsSwapped
		{
			get { return false; }
		}

		internal override bool MouseWheelPresent
		{
			get { return true; }
		}

		internal override Keys ModifierKeys
		{
			get
			{
				UpdateModifierKeys();
				return modifierKeys;
			}
		}

		internal override MouseButtons MouseButtons
		{
			get
			{
				UpdateMouseState();
				return mouseButtons;
			}
		}

		internal override Point MousePosition
		{
			get
			{
				UpdateMouseState();
				return mousePosition;
			}
		}

		internal override Rectangle VirtualScreen
		{
			get { return new Rectangle(0, 0, displaySize.Width, displaySize.Height); }
		}

		internal override Rectangle WorkingArea
		{
			get { return workingArea; }
		}

		internal override Screen[] AllScreens
		{
			get
			{
				IntPtr displaysPtr = SDL3.SDL_GetDisplays(out int count);
				if (displaysPtr == IntPtr.Zero || count == 0)
				{
					return new Screen[] { new Screen(true, "Primary", new Rectangle(0, 0, displaySize.Width, displaySize.Height), workingArea) };
				}

				Screen[] screens = new Screen[count];
				for (int i = 0; i < count; i++)
				{
					uint displayId = (uint)Marshal.ReadInt32(displaysPtr, i * sizeof(uint));
					SDL3.SDL_GetDisplayBounds(displayId, out SDL_Rect bounds);
					SDL3.SDL_GetDisplayUsableBounds(displayId, out SDL_Rect usable);

					screens[i] = new Screen(i == 0, 
						"Display " + i,
						new Rectangle(bounds.x, bounds.y, bounds.w, bounds.h),
						new Rectangle(usable.x, usable.y, usable.w, usable.h));
				}

				return screens;
			}
		}

		internal override bool ThemesEnabled
		{
			get { return themes_enabled; }
		}

		internal override int KeyboardSpeed
		{
			get { return 30; }
		}

		internal override int KeyboardDelay
		{
			get { return 1; }
		}
		#endregion

		#endregion
	}
}
