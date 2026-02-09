// .NET Core compatible ResXResourceSet implementation for SDL3 build
// Simplified implementation that doesn't rely on protected ResourceSet fields

using System;
using System.IO;
using System.Collections;
using System.Resources;

namespace System.Resources
{
	/// <summary>
	/// .NET Core compatible ResXResourceSet for SDL3 standalone build.
	/// This implementation works around the lack of protected Reader/Table fields in .NET Core's ResourceSet.
	/// </summary>
	public class ResXResourceSet : ResourceSet
	{
		private ResXResourceReader reader;
		private Hashtable table;

		public ResXResourceSet(Stream stream)
		{
			reader = new ResXResourceReader(stream);
			table = new Hashtable();
			ReadResources();
		}

		public ResXResourceSet(string fileName)
		{
			reader = new ResXResourceReader(fileName);
			table = new Hashtable();
			ReadResources();
		}

		public override Type GetDefaultReader()
		{
			return typeof(ResXResourceReader);
		}

		public override Type GetDefaultWriter()
		{
			return typeof(ResXResourceWriter);
		}

		private void ReadResources()
		{
			if (reader != null)
			{
				foreach (System.Collections.DictionaryEntry entry in reader)
				{
					table[entry.Key] = entry.Value;
				}
			}
		}

		public override object GetObject(string name)
		{
			return table?[name];
		}

		public override object GetObject(string name, bool ignoreCase)
		{
			if (!ignoreCase)
				return GetObject(name);

			foreach (System.Collections.DictionaryEntry entry in table)
			{
				if (string.Equals((string)entry.Key, name, StringComparison.OrdinalIgnoreCase))
					return entry.Value;
			}
			return null;
		}

		public override string GetString(string name)
		{
			return GetObject(name) as string;
		}

		public override string GetString(string name, bool ignoreCase)
		{
			return GetObject(name, ignoreCase) as string;
		}

		protected override void Dispose(bool disposing)
		{
			if (disposing && reader != null)
			{
				reader.Dispose();
				reader = null;
			}
			base.Dispose(disposing);
		}
	}
}
