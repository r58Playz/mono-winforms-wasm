// Stubs for XplatUIWin32 types needed by other classes when building SDL3-only
// These are public types that other classes depend on

#if SDL3_ONLY
using System;
using System.Drawing;
using System.Runtime.InteropServices;

namespace System.Windows.Forms
{
	internal class XplatUIWin32
	{
		[StructLayout(LayoutKind.Sequential)]
		internal struct RECT
		{
			public int left;
			public int top;
			public int right;
			public int bottom;

			public RECT(int left, int top, int right, int bottom)
			{
				this.left = left;
				this.top = top;
				this.right = right;
				this.bottom = bottom;
			}

			public int Width
			{
				get { return right - left; }
			}

			public int Height
			{
				get { return bottom - top; }
			}

			public Rectangle ToRectangle()
			{
				return Rectangle.FromLTRB(left, top, right, bottom);
			}

			public static RECT FromRectangle(Rectangle rect)
			{
				return new RECT(rect.Left, rect.Top, rect.Right, rect.Bottom);
			}
		}

		[StructLayout(LayoutKind.Sequential)]
		internal struct NCCALCSIZE_PARAMS
		{
			public RECT rgrc1;
			public RECT rgrc2;
			public RECT rgrc3;
			public IntPtr lppos;
		}

		[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
		internal struct TEXTMETRIC
		{
			public int tmHeight;
			public int tmAscent;
			public int tmDescent;
			public int tmInternalLeading;
			public int tmExternalLeading;
			public int tmAveCharWidth;
			public int tmMaxCharWidth;
			public int tmWeight;
			public int tmOverhang;
			public int tmDigitizedAspectX;
			public int tmDigitizedAspectY;
			public char tmFirstChar;
			public char tmLastChar;
			public char tmDefaultChar;
			public char tmBreakChar;
			public byte tmItalic;
			public byte tmUnderlined;
			public byte tmStruckOut;
			public byte tmPitchAndFamily;
			public byte tmCharSet;
		}

		internal enum ScrollBarType : int
		{
			SB_HORZ = 0,
			SB_VERT = 1,
			SB_CTL = 2,
			SB_BOTH = 3
		}

		[Flags]
		internal enum ClassStyle : uint
		{
			CS_VREDRAW = 0x0001,
			CS_HREDRAW = 0x0002,
			CS_DBLCLKS = 0x0008,
			CS_OWNDC = 0x0020,
			CS_CLASSDC = 0x0040,
			CS_PARENTDC = 0x0080,
			CS_NOCLOSE = 0x0200,
			CS_SAVEBITS = 0x0800,
			CS_BYTEALIGNCLIENT = 0x1000,
			CS_BYTEALIGNWINDOW = 0x2000,
			CS_GLOBALCLASS = 0x4000,
			CS_IME = 0x00010000,
			CS_DROPSHADOW = 0x00020000
		}

		internal enum GetSysColorIndex
		{
			COLOR_SCROLLBAR = 0,
			COLOR_BACKGROUND = 1,
			COLOR_ACTIVECAPTION = 2,
			COLOR_INACTIVECAPTION = 3,
			COLOR_MENU = 4,
			COLOR_WINDOW = 5,
			COLOR_WINDOWFRAME = 6,
			COLOR_MENUTEXT = 7,
			COLOR_WINDOWTEXT = 8,
			COLOR_CAPTIONTEXT = 9,
			COLOR_ACTIVEBORDER = 10,
			COLOR_INACTIVEBORDER = 11,
			COLOR_APPWORKSPACE = 12,
			COLOR_HIGHLIGHT = 13,
			COLOR_HIGHLIGHTTEXT = 14,
			COLOR_BTNFACE = 15,
			COLOR_BTNSHADOW = 16,
			COLOR_GRAYTEXT = 17,
			COLOR_BTNTEXT = 18,
			COLOR_INACTIVECAPTIONTEXT = 19,
			COLOR_BTNHIGHLIGHT = 20,
			COLOR_3DDKSHADOW = 21,
			COLOR_3DLIGHT = 22,
			COLOR_INFOTEXT = 23,
			COLOR_INFOBK = 24,
			COLOR_HOTLIGHT = 26,
			COLOR_GRADIENTACTIVECAPTION = 27,
			COLOR_GRADIENTINACTIVECAPTION = 28,
			COLOR_MENUHIGHLIGHT = 29,
			COLOR_MENUBAR = 30,
			COLOR_DESKTOP = 1,
			COLOR_3DFACE = 15,
			COLOR_3DSHADOW = 16,
			COLOR_3DHIGHLIGHT = 20,
			COLOR_3DHILIGHT = 20,
			COLOR_BTNHILIGHT = 20,
			COLOR_MAXVALUE = 30
		}

		// GDI stub methods for VisualStylesNative compatibility
		internal static int Win32ExcludeClipRect(IntPtr hdc, int left, int top, int right, int bottom)
		{
			return 0; // NULLREGION
		}

		internal static IntPtr Win32CreateRectRgn(int left, int top, int right, int bottom)
		{
			return IntPtr.Zero;
		}

		internal static int Win32ExtSelectClipRgn(IntPtr hdc, IntPtr hrgn, int mode)
		{
			return 0;
		}

		internal static bool Win32DeleteObject(IntPtr hObject)
		{
			return true;
		}
	}
}
#endif
