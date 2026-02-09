// Stub implementation of SerializedFromResXHandler for .NET Core compatibility
// In .NET Core, binary serialization (BinaryFormatter) is not available by default

using System;
using System.Collections;

namespace System.Resources
{
	internal class SerializedFromResXHandler : ResXDataNodeHandler, IWritableHandler
	{
		private string dataString;
		private string mimeType;

		public SerializedFromResXHandler(string dataString, string mimeType)
		{
			this.dataString = dataString;
			this.mimeType = mimeType;
		}

		public override object GetValue()
		{
			// In .NET Core, BinaryFormatter is not available
			// Return null or throw NotSupportedException
			throw new NotSupportedException("Binary serialization from ResX is not supported in this build. Consider using JSON or XML serialization instead.");
		}

		public void WriteToResXWriter(Xml.XmlWriter writer)
		{
			// Not implemented for standalone build
			throw new NotImplementedException();
		}
	}

	internal interface IWritableHandler
	{
		void WriteToResXWriter(Xml.XmlWriter writer);
	}
}
