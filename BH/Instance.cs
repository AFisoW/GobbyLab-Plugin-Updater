using System;
using System.Threading;

namespace BH;

internal sealed class Instance : IDisposable
{
	private readonly Mutex handle;

	internal readonly bool First;

	public Instance(string name)
	{
		handle = new Mutex(initiallyOwned: false, name, out var createdNew);
		First = createdNew;
	}

	public void Dispose()
	{
		handle.Dispose();
	}
}
