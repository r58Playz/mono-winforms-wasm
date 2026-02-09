// Accessibility stub for standalone SDL3 build
// This provides the minimal IAccessible interface to allow AccessibleObject to compile

namespace Accessibility
{
	using System;
	using System.Runtime.InteropServices;

	// Minimal stub of IAccessible interface
	[ComImport]
	[Guid("618736e0-3c3d-11cf-810c-00aa00389b71")]
	[InterfaceType(ComInterfaceType.InterfaceIsDual)]
	public interface IAccessible
	{
		object accParent { get; }
		int accChildCount { get; }
		object get_accChild(object varChild);
		string get_accName(object varChild);
		string get_accValue(object varChild);
		string get_accDescription(object varChild);
		object get_accRole(object varChild);
		object get_accState(object varChild);
		string get_accHelp(object varChild);
		int get_accHelpTopic(out string pszHelpFile, object varChild);
		string get_accKeyboardShortcut(object varChild);
		object accFocus { get; }
		object accSelection { get; }
		string get_accDefaultAction(object varChild);
		void accSelect(int flagsSelect, object varChild);
		void accLocation(out int pxLeft, out int pyTop, out int pcxWidth, out int pcyHeight, object varChild);
		object accNavigate(int navDir, object varStart);
		object accHitTest(int xLeft, int yTop);
		void accDoDefaultAction(object varChild);
		void set_accName(object varChild, string szName);
		void set_accValue(object varChild, string szValue);
	}
}

namespace System.Drawing.Design
{
	using System;
	using System.Drawing;
	
	// Stub UITypeEditor for when System.Design is not available
	public class UITypeEditor
	{
		public UITypeEditor() {}
		
		public virtual UITypeEditorEditStyle GetEditStyle(System.ComponentModel.ITypeDescriptorContext context)
		{
			return UITypeEditorEditStyle.None;
		}
		
		public virtual object EditValue(System.ComponentModel.ITypeDescriptorContext context, IServiceProvider provider, object value)
		{
			return value;
		}
		
		public virtual bool GetPaintValueSupported(System.ComponentModel.ITypeDescriptorContext context)
		{
			return false;
		}
		
		public virtual bool GetPaintValueSupported()
		{
			return false;
		}
		
		public virtual void PaintValue(PaintValueEventArgs e)
		{
		}
		
		public virtual void PaintValue(object value, Graphics graphics, Rectangle bounds)
		{
		}
		
		public virtual bool IsDropDownResizable
		{
			get { return false; }
		}
	}
	
	public enum UITypeEditorEditStyle
	{
		None = 1,
		Modal = 2,
		DropDown = 3
	}
	
	public class PaintValueEventArgs : EventArgs
	{
		public PaintValueEventArgs(System.ComponentModel.ITypeDescriptorContext context, object value, Graphics graphics, Rectangle bounds)
		{
			Context = context;
			Value = value;
			Graphics = graphics;
			Bounds = bounds;
		}
		
		public System.ComponentModel.ITypeDescriptorContext Context { get; }
		public object Value { get; }
		public Graphics Graphics { get; }
		public Rectangle Bounds { get; }
	}
}

// MonoToolsLocator stub for standalone build
internal static class MonoToolsLocator
{
	public static string Mono => null;
}
